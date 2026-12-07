using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MiniSQLite.Models;
using MiniSQLite.Services;

namespace MiniSQLite.Tests
{
    [TestClass]
    public class SchemaServiceTests
    {
        private string _tempDirectory;
        private string _databasePath;
        private DatabaseService _databaseService;
        private SchemaService _schemaService;

        [TestInitialize]
        public void SetUp()
        {
            _tempDirectory = TestDatabaseFactory.CreateTemporaryDirectory();
            _databasePath = Path.Combine(_tempDirectory, "schema.db");
            TestDatabaseFactory.CreateSampleDatabase(_databasePath);
            _databaseService = new DatabaseService();
            _schemaService = new SchemaService(_databaseService);
        }

        [TestCleanup]
        public void CleanUp()
        {
            if (_databaseService != null)
            {
                _databaseService.Dispose();
            }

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
        public void GetDatabaseObjects_ReturnsTablesAndViews()
        {
            TestDatabaseFactory.ExecuteNonQuery(
                _databasePath,
                "CREATE TABLE auto (id INTEGER PRIMARY KEY AUTOINCREMENT, value TEXT);" +
                "CREATE VIEW item_names AS SELECT id, name FROM items;");

            _databaseService.Open(_databasePath);

            IList<DatabaseObject> objects = _schemaService.GetDatabaseObjects();

            Assert.IsTrue(Contains(objects, "items", DatabaseObjectType.Table));
            Assert.IsTrue(Contains(objects, "auto", DatabaseObjectType.Table));
            Assert.IsTrue(Contains(objects, "item_names", DatabaseObjectType.View));
            Assert.IsFalse(Contains(objects, "sqlite_sequence", DatabaseObjectType.Table));

            foreach (DatabaseObject databaseObject in objects)
            {
                Assert.IsFalse(
                    databaseObject.Name.StartsWith("sqlite_", StringComparison.OrdinalIgnoreCase),
                    "System object should not be listed: " + databaseObject.Name);
            }
        }

        [TestMethod]
        public void GetDatabaseObjects_EmptyDatabase_ReturnsEmptyList()
        {
            string emptyPath = Path.Combine(_tempDirectory, "empty.db");
            TestDatabaseFactory.CreateEmptyDatabase(emptyPath);

            using (var service = new DatabaseService())
            {
                service.Open(emptyPath);
                var schemaService = new SchemaService(service);

                IList<DatabaseObject> objects = schemaService.GetDatabaseObjects();

                Assert.AreEqual(0, objects.Count);
            }
        }

        [TestMethod]
        public void GetDatabaseObjects_WithoutOpenConnection_ThrowsInvalidOperation()
        {
            Assert.Throws<InvalidOperationException>(() => _schemaService.GetDatabaseObjects());
        }

        [TestMethod]
        public void GetDatabaseObjects_SortsTablesThenViewsByName()
        {
            TestDatabaseFactory.ExecuteNonQuery(
                _databasePath,
                "CREATE TABLE zeta (id INTEGER);" +
                "CREATE TABLE Alpha (id INTEGER);" +
                "CREATE VIEW a_view AS SELECT 1 AS x;");

            _databaseService.Open(_databasePath);

            IList<DatabaseObject> objects = _schemaService.GetDatabaseObjects();

            Assert.AreEqual(4, objects.Count);
            Assert.AreEqual("Alpha", objects[0].Name);
            Assert.AreEqual(DatabaseObjectType.Table, objects[0].ObjectType);
            Assert.AreEqual("items", objects[1].Name);
            Assert.AreEqual("zeta", objects[2].Name);
            Assert.AreEqual("a_view", objects[3].Name);
            Assert.AreEqual(DatabaseObjectType.View, objects[3].ObjectType);
        }

        [TestMethod]
        public void GetDatabaseObjects_HandlesSpecialCharacterNames()
        {
            const string tableName = "odd \"table\" 中文";
            const string viewName = "view with space";
            TestDatabaseFactory.ExecuteNonQuery(
                _databasePath,
                "CREATE TABLE \"odd \"\"table\"\" 中文\" (id INTEGER);" +
                "CREATE VIEW \"view with space\" AS SELECT 1 AS x;");

            _databaseService.Open(_databasePath);

            IList<DatabaseObject> objects = _schemaService.GetDatabaseObjects();

            Assert.IsTrue(Contains(objects, tableName, DatabaseObjectType.Table));
            Assert.IsTrue(Contains(objects, viewName, DatabaseObjectType.View));
        }

        [TestMethod]
        public void GetDatabaseObjects_SeesObjectsAddedAfterOpen()
        {
            _databaseService.Open(_databasePath);
            Assert.IsFalse(Contains(_schemaService.GetDatabaseObjects(), "added_later", DatabaseObjectType.Table));

            TestDatabaseFactory.ExecuteNonQuery(_databasePath, "CREATE TABLE added_later (id INTEGER);");

            IList<DatabaseObject> objects = _schemaService.GetDatabaseObjects();

            Assert.IsTrue(Contains(objects, "added_later", DatabaseObjectType.Table));
        }

        [TestMethod]
        public void GetColumns_Table_ReturnsNameTypeNullDefaultAndPrimaryKey()
        {
            TestDatabaseFactory.ExecuteNonQuery(
                _databasePath,
                "CREATE TABLE structure_test (" +
                "id INTEGER PRIMARY KEY AUTOINCREMENT, " +
                "name TEXT NOT NULL DEFAULT 'unknown', " +
                "score REAL DEFAULT 0.5, " +
                "note TEXT);");

            _databaseService.Open(_databasePath);

            IList<ColumnInfo> columns = _schemaService.GetColumns(
                new DatabaseObject("structure_test", DatabaseObjectType.Table));

            Assert.AreEqual(4, columns.Count);

            Assert.AreEqual("id", columns[0].Name);
            Assert.AreEqual("INTEGER", columns[0].DataType);
            Assert.IsFalse(columns[0].IsNotNull);
            Assert.IsNull(columns[0].DefaultValue);
            Assert.AreEqual(1, columns[0].PrimaryKeyOrder);
            Assert.IsTrue(columns[0].IsPrimaryKey);

            Assert.AreEqual("name", columns[1].Name);
            Assert.AreEqual("TEXT", columns[1].DataType);
            Assert.IsTrue(columns[1].IsNotNull);
            Assert.AreEqual("'unknown'", columns[1].DefaultValue);
            Assert.IsFalse(columns[1].IsPrimaryKey);

            Assert.AreEqual("score", columns[2].Name);
            Assert.AreEqual("REAL", columns[2].DataType);
            Assert.IsFalse(columns[2].IsNotNull);
            Assert.AreEqual("0.5", columns[2].DefaultValue);

            Assert.AreEqual("note", columns[3].Name);
            Assert.AreEqual("TEXT", columns[3].DataType);
            Assert.IsFalse(columns[3].IsNotNull);
            Assert.IsNull(columns[3].DefaultValue);
        }

        [TestMethod]
        public void GetColumns_CompositePrimaryKey_PreservesColumnOrder()
        {
            TestDatabaseFactory.ExecuteNonQuery(
                _databasePath,
                "CREATE TABLE composite (" +
                "a INTEGER NOT NULL, " +
                "b TEXT NOT NULL, " +
                "c TEXT, " +
                "PRIMARY KEY (a, b));");

            _databaseService.Open(_databasePath);

            IList<ColumnInfo> columns = _schemaService.GetColumns(
                new DatabaseObject("composite", DatabaseObjectType.Table));

            Assert.AreEqual(3, columns.Count);
            Assert.AreEqual(1, columns[0].PrimaryKeyOrder);
            Assert.AreEqual(2, columns[1].PrimaryKeyOrder);
            Assert.AreEqual(0, columns[2].PrimaryKeyOrder);
            Assert.IsTrue(columns[0].IsPrimaryKey);
            Assert.IsTrue(columns[1].IsPrimaryKey);
            Assert.IsFalse(columns[2].IsPrimaryKey);
            Assert.IsTrue(columns[0].IsNotNull);
            Assert.IsTrue(columns[1].IsNotNull);
        }

        [TestMethod]
        public void GetColumns_WithoutRowIdTable_ReturnsPrimaryKeyColumns()
        {
            TestDatabaseFactory.ExecuteNonQuery(
                _databasePath,
                "CREATE TABLE wr (id TEXT PRIMARY KEY, value TEXT) WITHOUT ROWID;");

            _databaseService.Open(_databasePath);

            IList<ColumnInfo> columns = _schemaService.GetColumns(
                new DatabaseObject("wr", DatabaseObjectType.Table));

            Assert.AreEqual(2, columns.Count);
            Assert.AreEqual("id", columns[0].Name);
            Assert.IsTrue(columns[0].IsPrimaryKey);
            Assert.AreEqual("value", columns[1].Name);
            Assert.IsFalse(columns[1].IsPrimaryKey);
        }

        [TestMethod]
        public void GetColumns_View_ReturnsViewColumns()
        {
            TestDatabaseFactory.ExecuteNonQuery(
                _databasePath,
                "CREATE VIEW item_summary AS SELECT id, name, note AS description FROM items;");

            _databaseService.Open(_databasePath);

            IList<ColumnInfo> columns = _schemaService.GetColumns(
                new DatabaseObject("item_summary", DatabaseObjectType.View));

            Assert.AreEqual(3, columns.Count);
            Assert.AreEqual("id", columns[0].Name);
            Assert.AreEqual("INTEGER", columns[0].DataType);
            Assert.AreEqual("name", columns[1].Name);
            Assert.AreEqual("TEXT", columns[1].DataType);
            Assert.AreEqual("description", columns[2].Name);
            Assert.AreEqual("TEXT", columns[2].DataType);
            Assert.IsFalse(columns[0].IsPrimaryKey);
            Assert.IsFalse(columns[1].IsPrimaryKey);
            Assert.IsFalse(columns[2].IsPrimaryKey);
        }

        [TestMethod]
        public void GetColumns_EmptyTable_ReturnsColumns()
        {
            TestDatabaseFactory.ExecuteNonQuery(
                _databasePath,
                "CREATE TABLE empty_structure (id INTEGER, name TEXT);");

            _databaseService.Open(_databasePath);

            IList<ColumnInfo> columns = _schemaService.GetColumns(
                new DatabaseObject("empty_structure", DatabaseObjectType.Table));

            Assert.AreEqual(2, columns.Count);
            Assert.AreEqual("id", columns[0].Name);
            Assert.AreEqual("name", columns[1].Name);
        }

        [TestMethod]
        public void GetColumns_HandlesSpecialCharacterNames()
        {
            const string tableName = "odd \"table\" 中文";
            TestDatabaseFactory.ExecuteNonQuery(
                _databasePath,
                "CREATE TABLE \"odd \"\"table\"\" 中文\" (" +
                "\"first name\" TEXT NOT NULL DEFAULT 'hello world', " +
                "\"quo\"\"te\" INTEGER PRIMARY KEY);");

            _databaseService.Open(_databasePath);

            IList<ColumnInfo> columns = _schemaService.GetColumns(
                new DatabaseObject(tableName, DatabaseObjectType.Table));

            Assert.AreEqual(2, columns.Count);
            Assert.AreEqual("first name", columns[0].Name);
            Assert.AreEqual("TEXT", columns[0].DataType);
            Assert.IsTrue(columns[0].IsNotNull);
            Assert.AreEqual("'hello world'", columns[0].DefaultValue);
            Assert.AreEqual("quo\"te", columns[1].Name);
            Assert.AreEqual("INTEGER", columns[1].DataType);
            Assert.IsTrue(columns[1].IsPrimaryKey);
        }

        [TestMethod]
        public void GetColumns_NullDatabaseObject_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() =>
            {
                _schemaService.GetColumns(null);
            });
        }

        [TestMethod]
        public void GetColumns_WithoutOpenConnection_ThrowsInvalidOperation()
        {
            Assert.Throws<InvalidOperationException>(() =>
            {
                _schemaService.GetColumns(new DatabaseObject("items", DatabaseObjectType.Table));
            });
        }

        [TestMethod]
        public void Constructor_NullDatabaseService_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() =>
            {
                new SchemaService(null);
            });
        }

        private static bool Contains(IList<DatabaseObject> objects, string name, DatabaseObjectType objectType)
        {
            foreach (DatabaseObject databaseObject in objects)
            {
                if (databaseObject.ObjectType == objectType &&
                    string.Equals(databaseObject.Name, name, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
