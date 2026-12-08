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
        private readonly DatabaseService _databaseService;

        public DataQueryService(DatabaseService databaseService)
        {
            if (databaseService == null)
            {
                throw new ArgumentNullException(nameof(databaseService));
            }

            _databaseService = databaseService;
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

            SQLiteConnection connection = GetOpenConnection();
            List<ColumnDefinition> columns = ReadColumns(connection, databaseObject.Name);
            if (columns.Count == 0)
            {
                throw new InvalidOperationException("The selected object has no columns.");
            }

            SearchFilter filter = BuildSearchFilter(columns, search);

            string sql =
                "SELECT " + BuildSelectList(columns) +
                " FROM " + IdentifierHelper.QuoteIdentifier(databaseObject.Name) +
                filter.WhereSql +
                BuildOrderBy(connection, databaseObject, columns) +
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

                long totalRows = GetRowCount(connection, databaseObject.Name, filter);
                return new PageResult(table, totalRows);
            }
            catch
            {
                table.Dispose();
                throw;
            }
        }

        private SQLiteConnection GetOpenConnection()
        {
            SQLiteConnection connection = _databaseService.Connection;
            if (connection == null || connection.State != ConnectionState.Open)
            {
                throw new InvalidOperationException("No database is currently open.");
            }

            return connection;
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
                        int primaryKeyOrder = Convert.ToInt32(reader.GetValue(5), CultureInfo.InvariantCulture);
                        columns.Add(new ColumnDefinition(name, primaryKeyOrder));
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

                return new SearchFilter(" WHERE " + BuildLikeCondition(column.Name), pattern);
            }

            var conditions = new List<string>();
            foreach (ColumnDefinition column in columns)
            {
                conditions.Add(BuildLikeCondition(column.Name));
            }

            return new SearchFilter(" WHERE (" + string.Join(" OR ", conditions) + ")", pattern);
        }

        private static string BuildLikeCondition(string columnName)
        {
            string quotedName = IdentifierHelper.QuoteIdentifier(columnName);
            return "(CASE WHEN typeof(" + quotedName + ") = 'blob' THEN 0 " +
                   "ELSE CAST(" + quotedName + " AS TEXT) LIKE @pattern ESCAPE '\\' END)";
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
            foreach (ColumnDefinition column in columns)
            {
                names.Add(column.Name);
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
            public ColumnDefinition(string name, int primaryKeyOrder)
            {
                Name = name;
                PrimaryKeyOrder = primaryKeyOrder;
            }

            public string Name { get; private set; }

            public int PrimaryKeyOrder { get; private set; }
        }
    }
}
