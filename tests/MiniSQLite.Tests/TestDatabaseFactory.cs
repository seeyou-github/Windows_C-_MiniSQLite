using System;
using System.Data.SQLite;
using System.IO;

namespace MiniSQLite.Tests
{
    internal static class TestDatabaseFactory
    {
        public static void CreateSampleDatabase(string path)
        {
            ExecuteNonQuery(
                path,
                "CREATE TABLE items (" +
                "id INTEGER PRIMARY KEY, " +
                "name TEXT NOT NULL, " +
                "note TEXT, " +
                "payload BLOB);" +
                "INSERT INTO items (id, name, note, payload) VALUES (1, 'alpha', NULL, X'01020304');" +
                "INSERT INTO items (id, name, note, payload) VALUES (2, 'beta', 'hello', NULL);");
        }

        public static void CreateEmptyDatabase(string path)
        {
            ExecuteNonQuery(path, "PRAGMA user_version = 0;");
        }

        public static void ExecuteNonQuery(string path, string sql)
        {
            var builder = new SQLiteConnectionStringBuilder
            {
                DataSource = path,
                Version = 3,
                FailIfMissing = false,
                Pooling = false
            };

            using (var connection = new SQLiteConnection(builder.ConnectionString))
            {
                connection.Open();
                using (SQLiteCommand command = connection.CreateCommand())
                {
                    command.CommandText = sql;
                    command.ExecuteNonQuery();
                }
            }

            SQLiteConnection.ClearAllPools();
        }

        public static string CreateTemporaryDirectory()
        {
            string path = Path.Combine(
                Path.GetTempPath(),
                "MiniSQLite.Tests",
                Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(path);
            return path;
        }
    }
}
