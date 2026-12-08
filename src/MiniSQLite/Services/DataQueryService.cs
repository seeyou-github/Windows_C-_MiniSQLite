using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SQLite;
using System.Globalization;
using MiniSQLite.Helpers;
using MiniSQLite.Models;

namespace MiniSQLite.Services
{
    public sealed class DataQueryService
    {
        private const int MaxCachedRowCounts = 64;
        private const int MaxFallbackOrderColumns = 8;

        private readonly DatabaseService _databaseService;
        private readonly object _cacheLock = new object();
        private readonly Dictionary<string, QueryMetadata> _metadataCache =
            new Dictionary<string, QueryMetadata>(StringComparer.Ordinal);
        private readonly Dictionary<string, long> _rowCountCache =
            new Dictionary<string, long>(StringComparer.Ordinal);

        public DataQueryService(DatabaseService databaseService)
        {
            if (databaseService == null)
            {
                throw new ArgumentNullException(nameof(databaseService));
            }

            _databaseService = databaseService;
        }

        public void InvalidateCache()
        {
            lock (_cacheLock)
            {
                _metadataCache.Clear();
                _rowCountCache.Clear();
            }
        }

        public PageResult GetPage(DatabaseObject databaseObject, long offset, int limit)
        {
            return GetPage(databaseObject, offset, limit, null);
        }

        public PageResult GetPage(
            DatabaseObject databaseObject,
            long offset,
            int limit,
            SearchCriteria search)
        {
            if (databaseObject == null)
            {
                throw new ArgumentNullException(nameof(databaseObject));
            }

            if (offset < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(offset));
            }

            if (limit <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(limit));
            }

            using (var lease = _databaseService.AcquireConnection())
            {
                SQLiteConnection connection = lease.Connection;
                QueryMetadata metadata = GetMetadata(connection, databaseObject);
                SearchFilter filter = BuildSearchFilter(metadata.Columns, search);

                string sql =
                    "SELECT " + metadata.SelectList +
                    " FROM " + IdentifierHelper.QuoteIdentifier(databaseObject.Name) +
                    filter.WhereSql +
                    metadata.OrderBy +
                    " LIMIT @limit OFFSET @offset;";

                var table = new DataTable { Locale = CultureInfo.CurrentCulture };
                try
                {
                    var usedColumnNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                    using (SQLiteCommand command = connection.CreateCommand())
                    {
                        command.CommandText = sql;
                        command.Parameters.AddWithValue("@limit", limit);
                        command.Parameters.AddWithValue("@offset", offset);
                        if (filter.IsActive)
                        {
                            command.Parameters.AddWithValue("@pattern", filter.Pattern);
                        }

                        using (SQLiteDataReader reader = command.ExecuteReader())
                        {
                            for (int i = 0; i < reader.FieldCount; i++)
                            {
                                string columnName = GetUniqueColumnName(reader.GetName(i), i, usedColumnNames);
                                table.Columns.Add(columnName, typeof(string));
                            }

                            while (reader.Read())
                            {
                                object[] values = new object[reader.FieldCount];
                                for (int i = 0; i < reader.FieldCount; i++)
                                {
                                    values[i] = FormatValue(reader, i);
                                }

                                table.Rows.Add(values);
                            }
                        }
                    }

                    long totalRows = GetCachedRowCount(connection, databaseObject.Name, filter);
                    return new PageResult(table, totalRows);
                }
                catch
                {
                    table.Dispose();
                    throw;
                }
            }
        }

        private QueryMetadata GetMetadata(
            SQLiteConnection connection,
            DatabaseObject databaseObject)
        {
            string key = databaseObject.ObjectType + "\u001F" + databaseObject.Name;
            lock (_cacheLock)
            {
                QueryMetadata cached;
                if (_metadataCache.TryGetValue(key, out cached))
                {
                    return cached;
                }
            }

            List<ColumnDefinition> columns = ReadColumns(connection, databaseObject.Name);
            if (columns.Count == 0)
            {
                throw new InvalidOperationException("The selected object has no columns.");
            }

            var metadata = new QueryMetadata(
                columns,
                BuildSelectList(columns),
                BuildOrderBy(connection, databaseObject, columns));

            lock (_cacheLock)
            {
                _metadataCache[key] = metadata;
            }

            return metadata;
        }

        private long GetCachedRowCount(
            SQLiteConnection connection,
            string objectName,
            SearchFilter filter)
        {
            string key = objectName + "\u001F" + filter.WhereSql + "\u001F" + (filter.Pattern ?? string.Empty);
            lock (_cacheLock)
            {
                long cached;
                if (_rowCountCache.TryGetValue(key, out cached))
                {
                    return cached;
                }
            }

            long count = GetRowCount(connection, objectName, filter);
            lock (_cacheLock)
            {
                if (_rowCountCache.Count >= MaxCachedRowCounts)
                {
                    _rowCountCache.Clear();
                }

                _rowCountCache[key] = count;
            }

            return count;
        }

        private static List<ColumnDefinition> ReadColumns(SQLiteConnection connection, string objectName)
        {
            var columns = new List<ColumnDefinition>();

            using (SQLiteCommand command = connection.CreateCommand())
            {
                command.CommandText = "PRAGMA table_info(" + IdentifierHelper.QuoteIdentifier(objectName) + ");";
                using (SQLiteDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        string name = reader.GetString(1);
                        string dataType = Convert.ToString(reader.GetValue(2), CultureInfo.InvariantCulture);
                        int primaryKeyOrder = Convert.ToInt32(reader.GetValue(5), CultureInfo.InvariantCulture);
                        columns.Add(new ColumnDefinition(name, dataType, primaryKeyOrder));
                    }
                }
            }

            return columns;
        }

        private static SearchFilter BuildSearchFilter(
            IList<ColumnDefinition> columns,
            SearchCriteria search)
        {
            if (search == null || !search.HasKeyword)
            {
                return SearchFilter.Empty;
            }

            string pattern = "%" + EscapeLikePattern(search.Keyword) + "%";

            if (!string.IsNullOrEmpty(search.ColumnName))
            {
                ColumnDefinition column = FindColumn(columns, search.ColumnName);
                if (column == null)
                {
                    throw new ArgumentException(
                        "The search column does not exist in the selected object.",
                        nameof(search));
                }

                return new SearchFilter(" WHERE " + BuildLikeCondition(column), pattern);
            }

            var conditions = new List<string>();
            foreach (ColumnDefinition column in columns)
            {
                conditions.Add(BuildLikeCondition(column));
            }

            return new SearchFilter(" WHERE (" + string.Join(" OR ", conditions) + ")", pattern);
        }

        private static string BuildLikeCondition(ColumnDefinition column)
        {
            string quotedName = IdentifierHelper.QuoteIdentifier(column.Name);

            // TEXT columns can use LIKE directly, which gives SQLite a chance to
            // use an index. Other affinities still need the BLOB guard and CAST.
            if (IsTextAffinity(column.DataType))
            {
                return quotedName + " LIKE @pattern ESCAPE '\\'";
            }

            return "(CASE WHEN typeof(" + quotedName + ") = 'blob' THEN 0 " +
                   "ELSE CAST(" + quotedName + " AS TEXT) LIKE @pattern ESCAPE '\\' END)";
        }

        private static bool IsTextAffinity(string dataType)
        {
            if (string.IsNullOrEmpty(dataType))
            {
                return false;
            }

            return dataType.IndexOf("CHAR", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   dataType.IndexOf("TEXT", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   dataType.IndexOf("CLOB", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static ColumnDefinition FindColumn(IList<ColumnDefinition> columns, string name)
        {
            foreach (ColumnDefinition column in columns)
            {
                if (string.Equals(column.Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    return column;
                }
            }

            return null;
        }

        private static string EscapeLikePattern(string value)
        {
            return value
                .Replace("\\", "\\\\")
                .Replace("%", "\\%")
                .Replace("_", "\\_");
        }

        private static string BuildSelectList(IList<ColumnDefinition> columns)
        {
            var parts = new List<string>();

            foreach (ColumnDefinition column in columns)
            {
                string quotedName = IdentifierHelper.QuoteIdentifier(column.Name);
                parts.Add(
                    "CASE WHEN typeof(" + quotedName + ") = 'blob' " +
                    "THEN '[BLOB: ' || length(" + quotedName + ") || ' bytes]' " +
                    "ELSE " + quotedName + " END AS " + quotedName);
            }

            return string.Join(", ", parts);
        }

        private static string BuildOrderBy(
            SQLiteConnection connection,
            DatabaseObject databaseObject,
            IList<ColumnDefinition> columns)
        {
            if (databaseObject.ObjectType == DatabaseObjectType.View)
            {
                return BuildOrderByAllColumns(columns);
            }

            if (IsWithoutRowId(connection, databaseObject.Name))
            {
                List<string> primaryKeyColumns = GetPrimaryKeyColumns(columns);
                if (primaryKeyColumns.Count > 0)
                {
                    return " ORDER BY " + JoinQuotedIdentifiers(primaryKeyColumns);
                }

                return BuildOrderByAllColumns(columns);
            }

            string rowIdName = ChooseRowIdName(columns);
            if (rowIdName != null)
            {
                return " ORDER BY " + IdentifierHelper.QuoteIdentifier(rowIdName);
            }

            return BuildOrderByAllColumns(columns);
        }

        private static bool IsWithoutRowId(SQLiteConnection connection, string tableName)
        {
            using (SQLiteCommand command = connection.CreateCommand())
            {
                command.CommandText = "SELECT sql FROM sqlite_master WHERE type = 'table' AND name = @name;";
                command.Parameters.AddWithValue("@name", tableName);

                string sql = command.ExecuteScalar() as string;
                return sql != null &&
                       sql.IndexOf("WITHOUT ROWID", StringComparison.OrdinalIgnoreCase) >= 0;
            }
        }

        private static List<string> GetPrimaryKeyColumns(IList<ColumnDefinition> columns)
        {
            var primaryKeyColumns = new List<ColumnDefinition>();

            foreach (ColumnDefinition column in columns)
            {
                if (column.PrimaryKeyOrder > 0)
                {
                    primaryKeyColumns.Add(column);
                }
            }

            primaryKeyColumns.Sort(
                (left, right) => left.PrimaryKeyOrder.CompareTo(right.PrimaryKeyOrder));

            var names = new List<string>();
            foreach (ColumnDefinition column in primaryKeyColumns)
            {
                names.Add(column.Name);
            }

            return names;
        }

        private static string ChooseRowIdName(IList<ColumnDefinition> columns)
        {
            if (!ContainsColumn(columns, "rowid"))
            {
                return "rowid";
            }

            if (!ContainsColumn(columns, "_rowid_"))
            {
                return "_rowid_";
            }

            if (!ContainsColumn(columns, "oid"))
            {
                return "oid";
            }

            return null;
        }

        private static bool ContainsColumn(IList<ColumnDefinition> columns, string name)
        {
            foreach (ColumnDefinition column in columns)
            {
                if (string.Equals(column.Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private static string BuildOrderByAllColumns(IList<ColumnDefinition> columns)
        {
            if (columns.Count == 0)
            {
                return string.Empty;
            }

            var names = new List<string>();
            int count = Math.Min(columns.Count, MaxFallbackOrderColumns);
            for (int i = 0; i < count; i++)
            {
                names.Add(columns[i].Name);
            }

            return " ORDER BY " + JoinQuotedIdentifiers(names);
        }

        private static string JoinQuotedIdentifiers(IList<string> names)
        {
            var quotedNames = new List<string>();
            foreach (string name in names)
            {
                quotedNames.Add(IdentifierHelper.QuoteIdentifier(name));
            }

            return string.Join(", ", quotedNames);
        }

        private static long GetRowCount(
            SQLiteConnection connection,
            string objectName,
            SearchFilter filter)
        {
            using (SQLiteCommand command = connection.CreateCommand())
            {
                command.CommandText =
                    "SELECT COUNT(*) FROM " + IdentifierHelper.QuoteIdentifier(objectName) +
                    filter.WhereSql + ";";

                if (filter.IsActive)
                {
                    command.Parameters.AddWithValue("@pattern", filter.Pattern);
                }

                object result = command.ExecuteScalar();
                return Convert.ToInt64(result, CultureInfo.InvariantCulture);
            }
        }

        private static object FormatValue(SQLiteDataReader reader, int index)
        {
            if (reader.IsDBNull(index))
            {
                return DBNull.Value;
            }

            object value = reader.GetValue(index);
            if (value is byte[])
            {
                return "[BLOB: " +
                       ((byte[])value).LongLength.ToString(CultureInfo.InvariantCulture) +
                       " bytes]";
            }

            if (value is DateTime)
            {
                return ((DateTime)value).ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
            }

            return Convert.ToString(value, CultureInfo.CurrentCulture);
        }

        private static string GetUniqueColumnName(string name, int index, HashSet<string> usedNames)
        {
            string baseName = string.IsNullOrEmpty(name)
                ? "Column" + (index + 1).ToString(CultureInfo.InvariantCulture)
                : name;

            string candidate = baseName;
            int suffix = 2;

            while (usedNames.Contains(candidate))
            {
                candidate = baseName + "_" + suffix.ToString(CultureInfo.InvariantCulture);
                suffix++;
            }

            usedNames.Add(candidate);
            return candidate;
        }

        private sealed class SearchFilter
        {
            public static readonly SearchFilter Empty = new SearchFilter(string.Empty, null);

            public SearchFilter(string whereSql, string pattern)
            {
                WhereSql = whereSql;
                Pattern = pattern;
            }

            public string WhereSql { get; private set; }

            public string Pattern { get; private set; }

            public bool IsActive
            {
                get { return Pattern != null; }
            }
        }

        private sealed class ColumnDefinition
        {
            public ColumnDefinition(string name, string dataType, int primaryKeyOrder)
            {
                Name = name;
                DataType = dataType ?? string.Empty;
                PrimaryKeyOrder = primaryKeyOrder;
            }

            public string Name { get; private set; }

            public string DataType { get; private set; }

            public int PrimaryKeyOrder { get; private set; }
        }

        private sealed class QueryMetadata
        {
            public QueryMetadata(
                IList<ColumnDefinition> columns,
                string selectList,
                string orderBy)
            {
                Columns = columns;
                SelectList = selectList;
                OrderBy = orderBy;
            }

            public IList<ColumnDefinition> Columns { get; private set; }

            public string SelectList { get; private set; }

            public string OrderBy { get; private set; }
        }
    }
}
