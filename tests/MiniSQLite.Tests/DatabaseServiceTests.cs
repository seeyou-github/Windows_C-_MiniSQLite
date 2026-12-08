using System;
using System.Data.SQLite;
using System.IO;
using System.Security.Cryptography;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MiniSQLite.Services;

namespace MiniSQLite.Tests
{
    [TestClass]
    public class DatabaseServiceTests
    {
        private string _tempDirectory;
        private string _databasePath;

        [TestInitialize]
        public void SetUp()
        {
            _tempDirectory = TestDatabaseFactory.CreateTemporaryDirectory();
            _databasePath = Path.Combine(_tempDirectory, "sample.db");
            TestDatabaseFactory.CreateSampleDatabase(_databasePath);
        }

        [TestCleanup]
        public void CleanUp()
        {
            SQLiteConnection.ClearAllPools();
            try
            {
                if (Directory.Exists(_tempDirectory))
                {
                    Directory.Delete(_tempDirectory, true);
                }
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }

        [TestMethod]
        public void Open_ValidDatabase_OpensReadOnlyConnection()
        {
            using (var service = new DatabaseService())
            {
                service.Open(_databasePath);

                Assert.IsTrue(service.IsOpen);
                Assert.AreEqual(Path.GetFullPath(_databasePath), service.DatabasePath);
                Assert.AreEqual(System.Data.ConnectionState.Open, service.Connection.State);
                Assert.AreEqual(1L, ExecuteScalar(service, "PRAGMA query_only;"));
                Assert.AreEqual(2L, ExecuteScalar(service, "SELECT count(*) FROM items;"));
            }
        }

        [TestMethod]
        public void Open_MissingFile_ThrowsFileNotFound()
        {
            string missingPath = Path.Combine(_tempDirectory, "missing.db");
            using (var service = new DatabaseService())
            {
                Assert.Throws<FileNotFoundException>(() => service.Open(missingPath));

                Assert.IsFalse(service.IsOpen);
                Assert.IsNull(service.DatabasePath);
                Assert.IsFalse(File.Exists(missingPath));
            }
        }

        [TestMethod]
        public void Open_NonSqliteFile_Throws()
        {
            string textPath = Path.Combine(_tempDirectory, "not-a-database.db");
            File.WriteAllText(textPath, "This is not a SQLite database.");

            using (var service = new DatabaseService())
            {
                Assert.Throws<SQLiteException>(() => service.Open(textPath));

                Assert.IsFalse(service.IsOpen);
                Assert.IsNull(service.DatabasePath);
            }
        }

        [TestMethod]
        public void Open_EmptyPath_ThrowsArgumentException()
        {
            using (var service = new DatabaseService())
            {
                Assert.Throws<ArgumentException>(() => service.Open(" "));
            }
        }

        [TestMethod]
        public void Close_ReleasesConnectionAndFile()
        {
            using (var service = new DatabaseService())
            {
                service.Open(_databasePath);
                Assert.IsTrue(service.IsOpen);

                service.Close();

                Assert.IsFalse(service.IsOpen);
                Assert.IsNull(service.DatabasePath);
                Assert.IsNull(service.Connection);
                File.Delete(_databasePath);
                Assert.IsFalse(File.Exists(_databasePath));
            }
        }

        [TestMethod]
        public void Open_SecondDatabase_ClosesFirstConnection()
        {
            string secondPath = Path.Combine(_tempDirectory, "second.db");
            TestDatabaseFactory.CreateSampleDatabase(secondPath);

            using (var service = new DatabaseService())
            {
                service.Open(_databasePath);
                SQLiteConnection firstConnection = service.Connection;

                service.Open(secondPath);

                Assert.AreEqual(Path.GetFullPath(secondPath), service.DatabasePath);
                Assert.AreNotSame(firstConnection, service.Connection);
                File.Delete(_databasePath);
                Assert.IsFalse(File.Exists(_databasePath));
            }
        }

        [TestMethod]
        public void Reload_ReopensSameDatabase()
        {
            using (var service = new DatabaseService())
            {
                service.Open(_databasePath);
                SQLiteConnection firstConnection = service.Connection;

                service.Reload();

                Assert.IsTrue(service.IsOpen);
                Assert.AreEqual(Path.GetFullPath(_databasePath), service.DatabasePath);
                Assert.AreNotSame(firstConnection, service.Connection);
                Assert.AreEqual(2L, ExecuteScalar(service, "SELECT count(*) FROM items;"));
            }
        }

        [TestMethod]
        public void ReadOnly_WriteStatementsFailAndFileIsUnchanged()
        {
            string hashBefore = ComputeSha256(_databasePath);
            string[] statements =
            {
                "INSERT INTO items (name) VALUES ('hacked');",
                "UPDATE items SET name = 'hacked' WHERE id = 1;",
                "DELETE FROM items WHERE id = 1;",
                "CREATE TABLE hacked (id INTEGER);",
                "DROP TABLE items;",
                "ALTER TABLE items ADD COLUMN hacked TEXT;"
            };

            using (var service = new DatabaseService())
            {
                service.Open(_databasePath);

                foreach (string statement in statements)
                {
                    SQLiteException exception = ExecuteWriteAndExpectFailure(service, statement);
                    Assert.AreEqual(SQLiteErrorCode.ReadOnly, exception.ResultCode, statement);
                }

                Assert.AreEqual(2L, ExecuteScalar(service, "SELECT count(*) FROM items;"));
            }

            Assert.AreEqual(hashBefore, ComputeSha256(_databasePath));
        }

        [TestMethod]
        public void ReadOnly_ConnectionRejectsWritesWhenQueryOnlyIsDisabled()
        {
            using (var service = new DatabaseService())
            {
                service.Open(_databasePath);
                ExecuteNonQuery(service, "PRAGMA query_only = OFF;");

                SQLiteException exception = ExecuteWriteAndExpectFailure(
                    service,
                    "INSERT INTO items (name) VALUES ('hacked');");

                Assert.AreEqual(SQLiteErrorCode.ReadOnly, exception.ResultCode);
            }
        }

        [TestMethod]
        public void Open_ReadOnlyConnection_DoesNotCreateMissingFile()
        {
            string missingPath = Path.Combine(_tempDirectory, "should-not-exist.db");

            using (var service = new DatabaseService())
            {
                Assert.Throws<FileNotFoundException>(() => service.Open(missingPath));
            }

            Assert.IsFalse(File.Exists(missingPath));
        }

        [TestMethod]
        public void Open_ConnectionString_UsesReadOnlySettings()
        {
            using (var service = new DatabaseService())
            {
                service.Open(_databasePath);

                var builder = new SQLiteConnectionStringBuilder(service.Connection.ConnectionString);
                Assert.IsTrue(builder.ReadOnly);
                Assert.IsTrue(builder.FailIfMissing);
                Assert.IsFalse(builder.Pooling);
                Assert.AreEqual(10, builder.DefaultTimeout);
                Assert.AreEqual(3000, builder.BusyTimeout);
            }
        }

        [TestMethod]
        public void Open_FailedSecondOpen_KeepsPreviousDatabaseOpen()
        {
            string invalidPath = Path.Combine(_tempDirectory, "invalid.db");
            File.WriteAllText(invalidPath, "This is not a SQLite database.");

            using (var service = new DatabaseService())
            {
                service.Open(_databasePath);
                SQLiteConnection originalConnection = service.Connection;

                Assert.Throws<SQLiteException>(() => service.Open(invalidPath));

                Assert.IsTrue(service.IsOpen);
                Assert.AreEqual(Path.GetFullPath(_databasePath), service.DatabasePath);
                Assert.AreSame(originalConnection, service.Connection);
                Assert.AreEqual(2L, ExecuteScalar(service, "SELECT count(*) FROM items;"));
            }
        }

        [TestMethod]
        public void Open_MissingSecondDatabase_KeepsPreviousDatabaseOpen()
        {
            string missingPath = Path.Combine(_tempDirectory, "missing.db");

            using (var service = new DatabaseService())
            {
                service.Open(_databasePath);
                SQLiteConnection originalConnection = service.Connection;

                Assert.Throws<FileNotFoundException>(() => service.Open(missingPath));

                Assert.IsTrue(service.IsOpen);
                Assert.AreEqual(Path.GetFullPath(_databasePath), service.DatabasePath);
                Assert.AreSame(originalConnection, service.Connection);
                Assert.AreEqual(2L, ExecuteScalar(service, "SELECT count(*) FROM items;"));
            }
        }

        [TestMethod]
        public void Dispose_ClosesConnection()
        {
            var service = new DatabaseService();
            service.Open(_databasePath);
            Assert.AreEqual(System.Data.ConnectionState.Open, service.Connection.State);

            service.Dispose();

            Assert.IsFalse(service.IsOpen);
            Assert.IsNull(service.DatabasePath);
            Assert.IsNull(service.Connection);
            File.Delete(_databasePath);
            Assert.IsFalse(File.Exists(_databasePath));
        }

        private static object ExecuteScalar(DatabaseService service, string sql)
        {
            using (SQLiteCommand command = service.Connection.CreateCommand())
            {
                command.CommandText = sql;
                return command.ExecuteScalar();
            }
        }

        private static void ExecuteNonQuery(DatabaseService service, string sql)
        {
            using (SQLiteCommand command = service.Connection.CreateCommand())
            {
                command.CommandText = sql;
                command.ExecuteNonQuery();
            }
        }

        private static SQLiteException ExecuteWriteAndExpectFailure(DatabaseService service, string sql)
        {
            using (SQLiteCommand command = service.Connection.CreateCommand())
            {
                command.CommandText = sql;
                return Assert.Throws<SQLiteException>(() =>
                {
                    command.ExecuteNonQuery();
                });
            }
        }

        private static string ComputeSha256(string path)
        {
            using (var algorithm = SHA256.Create())
            using (var stream = File.OpenRead(path))
            {
                byte[] hash = algorithm.ComputeHash(stream);
                return BitConverter.ToString(hash).Replace("-", string.Empty);
            }
        }
    }
}
