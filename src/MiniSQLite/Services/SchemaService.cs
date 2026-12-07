using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SQLite;
using System.Globalization;
using MiniSQLite.Helpers;
using MiniSQLite.Models;

namespace MiniSQLite.Services
{
    public sealed class SchemaService
    {
        private const string ObjectQuery =
            "SELECT name, type FROM sqlite_master " +
            "WHERE type IN ('table', 'view') " +
            "ORDER BY type, name COLLATE NOCASE;";

        private readonly DatabaseService _databaseService;

        public SchemaService(DatabaseService databaseService)
        {
            if (databaseService == null)
            {
                throw new ArgumentNullException(nameof(databaseService));
            }

            _databaseService = databaseService;
        }

        public IList<DatabaseObject> GetDatabaseObjects()
        {
            SQLiteConnection connection = GetOpenConnection();
            var objects = new List<DatabaseObject>();

            using (SQLiteCommand command = connection.CreateCommand())
            {
                command.CommandText = ObjectQuery;
                using (SQLiteDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        string name = reader.GetString(0);
                        if (IsSystemObject(name))
                        {
                            continue;
                        }

                        string type = reader.GetString(1);
                        DatabaseObjectType objectType =
                            string.Equals(type, "view", StringComparison.OrdinalIgnoreCase)
                                ? DatabaseObjectType.View
                                : DatabaseObjectType.Table;

                        objects.Add(new DatabaseObject(name, objectType));
                    }
                }
            }

            return objects;
        }

        public IList<ColumnInfo> GetColumns(DatabaseObject databaseObject)
        {
            if (databaseObject == null)
            {
                throw new ArgumentNullException(nameof(databaseObject));
            }

            SQLiteConnection connection = GetOpenConnection();
            var columns = new List<ColumnInfo>();

            using (SQLiteCommand command = connection.CreateCommand())
            {
                command.CommandText =
                    "PRAGMA table_info(" + IdentifierHelper.QuoteIdentifier(databaseObject.Name) + ");";

                using (SQLiteDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        string name = reader.GetString(1);
                        string dataType = Convert.ToString(reader.GetValue(2), CultureInfo.InvariantCulture);
                        bool isNotNull =
                            Convert.ToInt32(reader.GetValue(3), CultureInfo.InvariantCulture) != 0;
                        string defaultValue = reader.IsDBNull(4)
                            ? null
                            : Convert.ToString(reader.GetValue(4), CultureInfo.InvariantCulture);
                        int primaryKeyOrder =
                            Convert.ToInt32(reader.GetValue(5), CultureInfo.InvariantCulture);

                        columns.Add(
                            new ColumnInfo(name, dataType, isNotNull, defaultValue, primaryKeyOrder));
                    }
                }
            }

            return columns;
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

        private static bool IsSystemObject(string name)
        {
            return name.StartsWith("sqlite_", StringComparison.OrdinalIgnoreCase);
        }
    }
}
