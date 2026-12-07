using System;
using System.Data;
using System.Data.SQLite;
using System.IO;
using MiniSQLite.Helpers;

namespace MiniSQLite.Services
{
    public sealed class DatabaseService : IDisposable
    {
        private readonly object _syncRoot = new object();
        private SQLiteConnection _connection;

        public bool IsOpen
        {
            get
            {
                lock (_syncRoot)
                {
                    return _connection != null && _connection.State == ConnectionState.Open;
                }
            }
        }

        public string DatabasePath { get; private set; }

        public SQLiteConnection Connection
        {
            get
            {
                lock (_syncRoot)
                {
                    return _connection;
                }
            }
        }

        public void Open(string filePath)
        {
            string fullPath = FileHelper.NormalizeDatabasePath(filePath);

            lock (_syncRoot)
            {
                CloseCore();
                EnsureFileExists(fullPath);

                SQLiteConnection connection = null;
                try
                {
                    var builder = new SQLiteConnectionStringBuilder
                    {
                        DataSource = fullPath,
                        Version = 3,
                        ReadOnly = true,
                        FailIfMissing = true,
                        Pooling = false,
                        DefaultTimeout = 10
                    };

                    connection = new SQLiteConnection(builder.ConnectionString);
                    connection.Open();
                    ConfigureReadOnlyConnection(connection);
                    ValidateDatabase(connection);

                    _connection = connection;
                    DatabasePath = fullPath;
                }
                catch
                {
                    if (connection != null)
                    {
                        connection.Dispose();
                    }

                    _connection = null;
                    DatabasePath = null;
                    throw;
                }
            }
        }

        public void Reload()
        {
            lock (_syncRoot)
            {
                string path = DatabasePath;
                if (string.IsNullOrEmpty(path))
                {
                    throw new InvalidOperationException("No database is currently open.");
                }

                CloseCore();
                Open(path);
            }
        }

        public void Close()
        {
            lock (_syncRoot)
            {
                CloseCore();
            }
        }

        public void Dispose()
        {
            Close();
        }

        private static void ConfigureReadOnlyConnection(SQLiteConnection connection)
        {
            using (SQLiteCommand command = connection.CreateCommand())
            {
                command.CommandText = "PRAGMA query_only = ON;";
                command.ExecuteNonQuery();
            }
        }

        private static void ValidateDatabase(SQLiteConnection connection)
        {
            using (SQLiteCommand command = connection.CreateCommand())
            {
                command.CommandText = "SELECT count(*) FROM sqlite_master;";
                command.ExecuteScalar();
            }
        }

        private static void EnsureFileExists(string fullPath)
        {
            if (Directory.Exists(fullPath))
            {
                throw new FileNotFoundException("The selected path is a directory, not a database file.", fullPath);
            }

            if (File.Exists(fullPath))
            {
                return;
            }

            // File.Exists returns false for missing files and for files that
            // cannot be accessed. GetAttributes provides a more precise error.
            FileAttributes attributes = File.GetAttributes(fullPath);
            if ((attributes & FileAttributes.Directory) != 0)
            {
                throw new FileNotFoundException("The selected path is a directory, not a database file.", fullPath);
            }

            throw new FileNotFoundException("The selected database file does not exist.", fullPath);
        }

        private void CloseCore()
        {
            SQLiteConnection connection = _connection;
            _connection = null;
            DatabasePath = null;

            if (connection != null)
            {
                connection.Dispose();
            }

            SQLiteConnection.ClearAllPools();
        }
    }
}
