using System;
using System.IO;

namespace MiniSQLite.Helpers
{
    public static class FileHelper
    {
        public const string DatabaseFileFilter =
            "SQLite databases (*.db;*.sqlite;*.sqlite3;*.db3)|*.db;*.sqlite;*.sqlite3;*.db3|All files (*.*)|*.*";

        public static string NormalizeDatabasePath(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("A database file path is required.", nameof(path));
            }

            return Path.GetFullPath(path.Trim());
        }
    }
}
