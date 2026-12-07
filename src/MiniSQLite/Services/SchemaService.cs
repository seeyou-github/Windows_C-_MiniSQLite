using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SQLite;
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
            SQLiteConnection connection = _databaseService.Connection;
            if (connection == null || connection.State != ConnectionState.Open)
            {
                throw new InvalidOperationException("No database is currently open.");
            }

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

        private static bool IsSystemObject(string name)
        {
            return name.StartsWith("sqlite_", StringComparison.OrdinalIgnoreCase);
        }
    }
}
