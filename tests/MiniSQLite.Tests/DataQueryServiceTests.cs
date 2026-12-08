using System;
using System.Data.SQLite;
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MiniSQLite.Models;
using MiniSQLite.Services;

namespace MiniSQLite.Tests
{
    [TestClass]
    public class DataQueryServiceTests
    {
        private string _tempDirectory;
        private string _databasePath;
        private DatabaseService _databaseService;
        private DataQueryService _dataQueryService;

        [TestInitialize]
        public void SetUp()
        {
            _tempDirectory = TestDatabaseFactory.CreateTemporaryDirectory();
            _databasePath = Path.Combine(_tempDirectory, "data.db");
            TestDatabaseFactory.CreateSampleDatabase(_databasePath);
            TestDatabaseFactory.ExecuteNonQuery(
                _databasePath,
                "CREATE TABLE no_pk (value TEXT, number INTEGER);" +
                "INSERT INTO no_pk (value, number) VALUES ('one', 1);" +
                "INSERT INTO no_pk (value, number) VALUES ('two', 2);" +
                "INSERT INTO no_pk (value, number) VALUES ('three', 3);" +
                "INSERT INTO no_pk (value, number) VALUES ('four', 4);" +
                "INSERT INTO no_pk (value, number) VALUES ('five', 5);" +
                "CREATE TABLE wr (id TEXT PRIMARY KEY, value TEXT) WITHOUT ROWID;" +
                "INSERT INTO wr (id, value) VALUES ('b', 'two');" +
                "INSERT INTO wr (id, value) VALUES ('a', 'one');" +
                "CREATE VIEW item_view AS SELECT id, name, note FROM items;" +
                "CREATE TABLE empty_table (id INTEGER, name TEXT);" +
                "CREATE TABLE blob_table (id INTEGER, data BLOB);" +
                "INSERT INTO blob_table (id, data) VALUES (1, X'01020304');" +
                "INSERT INTO blob_table (id, data) VALUES (2, X'');" +
                "INSERT INTO blob_table (id, data) VALUES (3, randomblob(1024));" +
                "CREATE TABLE special_columns (\"first name\" TEXT, \"quo\"\"te\" INTEGER, \"中文列\" TEXT);" +
                "INSERT INTO special_columns (\"first name\", \"quo\"\"te\", \"中文列\") VALUES ('hello', 42, '世界');" +
                "CREATE TABLE \"odd \"\"table\"\" 中文\" (id INTEGER, value TEXT);" +
                "INSERT INTO \"odd \"\"table\"\" 中文\" (id, value) VALUES (1, 'special');" +
                "CREATE TABLE big (id INTEGER PRIMARY KEY, value TEXT);" +
                "WITH RECURSIVE seq(x) AS (" +
                "SELECT 1 UNION ALL SELECT x + 1 FROM seq WHERE x < 1000" +
                ") INSERT INTO big (id, value) SELECT x, 'value-' || x FROM seq;");

            _databaseService = new DatabaseService();
            _dataQueryService = new DataQueryService(_databaseService);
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
        public void GetPage_FirstPage_ReturnsExpectedValuesAndFormats()
        {
            _databaseService.Open(_databasePath);

            PageResult page = _dataQueryService.GetPage(
                new DatabaseObject("items", DatabaseObjectType.Table),
                0,
                200);

            Assert.AreEqual(2L, page.TotalRows);
            Assert.AreEqual(2, page.Data.Rows.Count);
            Assert.AreEqual(4, page.Data.Columns.Count);
            Assert.AreEqual("id", page.Data.Columns[0].ColumnName);
            Assert.AreEqual("name", page.Data.Columns[1].ColumnName);
            Assert.AreEqual("note", page.Data.Columns[2].ColumnName);
            Assert.AreEqual("payload", page.Data.Columns[3].ColumnName);

            Assert.AreEqual("1", page.Data.Rows[0]["id"]);
            Assert.AreEqual("alpha", page.Data.Rows[0]["name"]);
            Assert.AreEqual(DBNull.Value, page.Data.Rows[0]["note"]);
            Assert.AreEqual("[BLOB: 4 bytes]", page.Data.Rows[0]["payload"]);

            Assert.AreEqual("2", page.Data.Rows[1]["id"]);
            Assert.AreEqual("beta", page.Data.Rows[1]["name"]);
            Assert.AreEqual("hello", page.Data.Rows[1]["note"]);
            Assert.AreEqual(DBNull.Value, page.Data.Rows[1]["payload"]);
        }

        [TestMethod]
        public void GetPage_PaginatesByOffsetAndLimit()
        {
            _databaseService.Open(_databasePath);
            var items = new DatabaseObject("items", DatabaseObjectType.Table);

            PageResult first = _dataQueryService.GetPage(items, 0, 1);
            PageResult second = _dataQueryService.GetPage(items, 1, 1);

            Assert.AreEqual(2L, first.TotalRows);
            Assert.AreEqual(1, first.Data.Rows.Count);
            Assert.AreEqual("1", first.Data.Rows[0]["id"]);

            Assert.AreEqual(2L, second.TotalRows);
            Assert.AreEqual(1, second.Data.Rows.Count);
            Assert.AreEqual("2", second.Data.Rows[0]["id"]);
        }

        [TestMethod]
        public void GetPage_EmptyTable_ReturnsColumnsAndZeroRows()
        {
            _databaseService.Open(_databasePath);

            PageResult page = _dataQueryService.GetPage(
                new DatabaseObject("empty_table", DatabaseObjectType.Table),
                0,
                200);

            Assert.AreEqual(0L, page.TotalRows);
            Assert.AreEqual(0, page.Data.Rows.Count);
            Assert.AreEqual(2, page.Data.Columns.Count);
        }

        [TestMethod]
        public void GetPage_NoPrimaryKeyTable_UsesStableRowIdPagination()
        {
            _databaseService.Open(_databasePath);
            var table = new DatabaseObject("no_pk", DatabaseObjectType.Table);

            PageResult first = _dataQueryService.GetPage(table, 0, 2);
            PageResult second = _dataQueryService.GetPage(table, 2, 2);
            PageResult third = _dataQueryService.GetPage(table, 4, 2);

            Assert.AreEqual(5L, first.TotalRows);
            Assert.AreEqual(2, first.Data.Rows.Count);
            Assert.AreEqual("one", first.Data.Rows[0]["value"]);
            Assert.AreEqual("two", first.Data.Rows[1]["value"]);

            Assert.AreEqual(2, second.Data.Rows.Count);
            Assert.AreEqual("three", second.Data.Rows[0]["value"]);
            Assert.AreEqual("four", second.Data.Rows[1]["value"]);

            Assert.AreEqual(1, third.Data.Rows.Count);
            Assert.AreEqual("five", third.Data.Rows[0]["value"]);
        }

        [TestMethod]
        public void GetPage_WithoutRowIdTable_OrdersByPrimaryKey()
        {
            _databaseService.Open(_databasePath);
            var table = new DatabaseObject("wr", DatabaseObjectType.Table);

            PageResult first = _dataQueryService.GetPage(table, 0, 1);
            PageResult second = _dataQueryService.GetPage(table, 1, 1);

            Assert.AreEqual(2L, first.TotalRows);
            Assert.AreEqual("a", first.Data.Rows[0]["id"]);
            Assert.AreEqual("b", second.Data.Rows[0]["id"]);
        }

        [TestMethod]
        public void GetPage_View_ReturnsViewRows()
        {
            _databaseService.Open(_databasePath);

            PageResult page = _dataQueryService.GetPage(
                new DatabaseObject("item_view", DatabaseObjectType.View),
                0,
                200);

            Assert.AreEqual(2L, page.TotalRows);
            Assert.AreEqual(3, page.Data.Columns.Count);
            Assert.AreEqual("1", page.Data.Rows[0]["id"]);
            Assert.AreEqual("alpha", page.Data.Rows[0]["name"]);
            Assert.AreEqual(DBNull.Value, page.Data.Rows[0]["note"]);
        }

        [TestMethod]
        public void GetPage_SpecialCharacterTableName_Works()
        {
            _databaseService.Open(_databasePath);

            PageResult page = _dataQueryService.GetPage(
                new DatabaseObject("odd \"table\" 中文", DatabaseObjectType.Table),
                0,
                200);

            Assert.AreEqual(1L, page.TotalRows);
            Assert.AreEqual("special", page.Data.Rows[0]["value"]);
        }

        [TestMethod]
        public void GetPage_SpecialCharacterColumnNames_ArePreserved()
        {
            _databaseService.Open(_databasePath);

            PageResult page = _dataQueryService.GetPage(
                new DatabaseObject("special_columns", DatabaseObjectType.Table),
                0,
                200);

            Assert.AreEqual("first name", page.Data.Columns[0].ColumnName);
            Assert.AreEqual("quo\"te", page.Data.Columns[1].ColumnName);
            Assert.AreEqual("中文列", page.Data.Columns[2].ColumnName);
            Assert.AreEqual("hello", page.Data.Rows[0]["first name"]);
            Assert.AreEqual("42", page.Data.Rows[0]["quo\"te"]);
            Assert.AreEqual("世界", page.Data.Rows[0]["中文列"]);
        }

        [TestMethod]
        public void GetPage_LargeTable_ReturnsRequestedPage()
        {
            _databaseService.Open(_databasePath);
            var table = new DatabaseObject("big", DatabaseObjectType.Table);

            PageResult first = _dataQueryService.GetPage(table, 0, 200);
            PageResult last = _dataQueryService.GetPage(table, 800, 200);
            PageResult beyondEnd = _dataQueryService.GetPage(table, 1000, 200);

            Assert.AreEqual(1000L, first.TotalRows);
            Assert.AreEqual(200, first.Data.Rows.Count);
            Assert.AreEqual("1", first.Data.Rows[0]["id"]);

            Assert.AreEqual(200, last.Data.Rows.Count);
            Assert.AreEqual("801", last.Data.Rows[0]["id"]);
            Assert.AreEqual("1000", last.Data.Rows[199]["id"]);

            Assert.AreEqual(0, beyondEnd.Data.Rows.Count);
        }

        [TestMethod]
        public void GetPage_BlobValues_AreSummarizedWithoutBinaryContent()
        {
            _databaseService.Open(_databasePath);

            PageResult page = _dataQueryService.GetPage(
                new DatabaseObject("blob_table", DatabaseObjectType.Table),
                0,
                200);

            Assert.AreEqual(3L, page.TotalRows);
            Assert.AreEqual("[BLOB: 4 bytes]", page.Data.Rows[0]["data"]);
            Assert.AreEqual("[BLOB: 0 bytes]", page.Data.Rows[1]["data"]);
            Assert.AreEqual("[BLOB: 1024 bytes]", page.Data.Rows[2]["data"]);
        }

        [TestMethod]
        public void GetPage_SearchAllColumns_MatchesKeyword()
        {
            _databaseService.Open(_databasePath);

            PageResult page = _dataQueryService.GetPage(
                new DatabaseObject("items", DatabaseObjectType.Table),
                0,
                200,
                new SearchCriteria(null, "alpha"));

            Assert.AreEqual(1L, page.TotalRows);
            Assert.AreEqual(1, page.Data.Rows.Count);
            Assert.AreEqual("1", page.Data.Rows[0]["id"]);
            Assert.AreEqual("alpha", page.Data.Rows[0]["name"]);
        }

        [TestMethod]
        public void GetPage_SearchSpecificColumn_OnlyMatchesSelectedColumn()
        {
            _databaseService.Open(_databasePath);
            var items = new DatabaseObject("items", DatabaseObjectType.Table);

            PageResult namePage = _dataQueryService.GetPage(
                items, 0, 200, new SearchCriteria("name", "hello"));
            PageResult notePage = _dataQueryService.GetPage(
                items, 0, 200, new SearchCriteria("note", "hello"));
            PageResult caseInsensitiveColumnPage = _dataQueryService.GetPage(
                items, 0, 200, new SearchCriteria("NAME", "alpha"));

            Assert.AreEqual(0L, namePage.TotalRows);
            Assert.AreEqual(0, namePage.Data.Rows.Count);

            Assert.AreEqual(1L, notePage.TotalRows);
            Assert.AreEqual("2", notePage.Data.Rows[0]["id"]);

            Assert.AreEqual(1L, caseInsensitiveColumnPage.TotalRows);
            Assert.AreEqual("1", caseInsensitiveColumnPage.Data.Rows[0]["id"]);
        }

        [TestMethod]
        public void GetPage_SearchIsCaseInsensitiveForAscii()
        {
            _databaseService.Open(_databasePath);

            PageResult page = _dataQueryService.GetPage(
                new DatabaseObject("items", DatabaseObjectType.Table),
                0,
                200,
                new SearchCriteria(null, "ALPHA"));

            Assert.AreEqual(1L, page.TotalRows);
            Assert.AreEqual("alpha", page.Data.Rows[0]["name"]);
        }

        [TestMethod]
        public void GetPage_SearchEmptyKeyword_ReturnsAllRows()
        {
            _databaseService.Open(_databasePath);

            PageResult page = _dataQueryService.GetPage(
                new DatabaseObject("items", DatabaseObjectType.Table),
                0,
                200,
                new SearchCriteria(null, string.Empty));

            Assert.AreEqual(2L, page.TotalRows);
            Assert.AreEqual(2, page.Data.Rows.Count);
        }

        [TestMethod]
        public void GetPage_SearchNoResults_ReturnsEmptyPage()
        {
            _databaseService.Open(_databasePath);

            PageResult page = _dataQueryService.GetPage(
                new DatabaseObject("items", DatabaseObjectType.Table),
                0,
                200,
                new SearchCriteria(null, "does-not-exist"));

            Assert.AreEqual(0L, page.TotalRows);
            Assert.AreEqual(0, page.Data.Rows.Count);
            Assert.AreEqual(4, page.Data.Columns.Count);
        }

        [TestMethod]
        public void GetPage_SearchInvalidColumn_ThrowsArgumentException()
        {
            _databaseService.Open(_databasePath);

            Assert.Throws<ArgumentException>(() =>
            {
                _dataQueryService.GetPage(
                    new DatabaseObject("items", DatabaseObjectType.Table),
                    0,
                    200,
                    new SearchCriteria("missing", "alpha"));
            });
        }

        [TestMethod]
        public void GetPage_SearchEscapesLikeWildcardsAndSpecialCharacters()
        {
            TestDatabaseFactory.ExecuteNonQuery(
                _databasePath,
                "CREATE TABLE search_specials (id INTEGER PRIMARY KEY, value TEXT);" +
                "INSERT INTO search_specials (value) VALUES ('100%');" +
                "INSERT INTO search_specials (value) VALUES ('a_b');" +
                "INSERT INTO search_specials (value) VALUES ('back\\slash');" +
                "INSERT INTO search_specials (value) VALUES ('O''Brien');" +
                "INSERT INTO search_specials (value) VALUES ('plain');");

            _databaseService.Open(_databasePath);
            var table = new DatabaseObject("search_specials", DatabaseObjectType.Table);

            Assert.AreEqual(1L, SearchCount(table, "100%"));
            Assert.AreEqual(1L, SearchCount(table, "a_b"));
            Assert.AreEqual(1L, SearchCount(table, "back\\slash"));
            Assert.AreEqual(1L, SearchCount(table, "O'Brien"));
            Assert.AreEqual(1L, SearchCount(table, "%"));
            Assert.AreEqual(1L, SearchCount(table, "_"));
            Assert.AreEqual(1L, SearchCount(table, "\\"));
        }

        [TestMethod]
        public void GetPage_SearchPagination_ReturnsFilteredTotalAndStablePages()
        {
            TestDatabaseFactory.ExecuteNonQuery(
                _databasePath,
                "CREATE TABLE search_page (id INTEGER PRIMARY KEY, value TEXT);" +
                "INSERT INTO search_page (value) VALUES ('match-1');" +
                "INSERT INTO search_page (value) VALUES ('other-1');" +
                "INSERT INTO search_page (value) VALUES ('match-2');" +
                "INSERT INTO search_page (value) VALUES ('match-3');" +
                "INSERT INTO search_page (value) VALUES ('other-2');" +
                "INSERT INTO search_page (value) VALUES ('match-4');" +
                "INSERT INTO search_page (value) VALUES ('match-5');");

            _databaseService.Open(_databasePath);
            var table = new DatabaseObject("search_page", DatabaseObjectType.Table);
            var criteria = new SearchCriteria(null, "match");

            PageResult first = _dataQueryService.GetPage(table, 0, 2, criteria);
            PageResult second = _dataQueryService.GetPage(table, 2, 2, criteria);
            PageResult third = _dataQueryService.GetPage(table, 4, 2, criteria);

            Assert.AreEqual(5L, first.TotalRows);
            Assert.AreEqual(2, first.Data.Rows.Count);
            Assert.AreEqual("match-1", first.Data.Rows[0]["value"]);
            Assert.AreEqual("match-2", first.Data.Rows[1]["value"]);

            Assert.AreEqual(2, second.Data.Rows.Count);
            Assert.AreEqual("match-3", second.Data.Rows[0]["value"]);
            Assert.AreEqual("match-4", second.Data.Rows[1]["value"]);

            Assert.AreEqual(1, third.Data.Rows.Count);
            Assert.AreEqual("match-5", third.Data.Rows[0]["value"]);
        }

        [TestMethod]
        public void GetPage_SearchSpecialCharacterColumnNames_Works()
        {
            _databaseService.Open(_databasePath);
            var table = new DatabaseObject("special_columns", DatabaseObjectType.Table);

            Assert.AreEqual(1L, SearchCount(table, "世界"));
            Assert.AreEqual(1L, SearchColumnCount(table, "first name", "hello"));
            Assert.AreEqual(1L, SearchColumnCount(table, "中文列", "世界"));
            Assert.AreEqual(1L, SearchColumnCount(table, "quo\"te", "42"));
        }

        [TestMethod]
        public void GetPage_SearchView_Works()
        {
            _databaseService.Open(_databasePath);

            PageResult page = _dataQueryService.GetPage(
                new DatabaseObject("item_view", DatabaseObjectType.View),
                0,
                200,
                new SearchCriteria(null, "alpha"));

            Assert.AreEqual(1L, page.TotalRows);
            Assert.AreEqual("1", page.Data.Rows[0]["id"]);
            Assert.AreEqual("alpha", page.Data.Rows[0]["name"]);
        }

        [TestMethod]
        public void GetPage_SearchWithoutRowIdTable_Works()
        {
            _databaseService.Open(_databasePath);

            PageResult page = _dataQueryService.GetPage(
                new DatabaseObject("wr", DatabaseObjectType.Table),
                0,
                200,
                new SearchCriteria("id", "a"));

            Assert.AreEqual(1L, page.TotalRows);
            Assert.AreEqual("a", page.Data.Rows[0]["id"]);
        }

        [TestMethod]
        public void GetPage_SearchSkipsBlobValues()
        {
            TestDatabaseFactory.ExecuteNonQuery(
                _databasePath,
                "CREATE TABLE blob_search (id INTEGER PRIMARY KEY, data BLOB);" +
                "INSERT INTO blob_search (data) VALUES (X'616C706861');");

            _databaseService.Open(_databasePath);
            var table = new DatabaseObject("blob_search", DatabaseObjectType.Table);

            Assert.AreEqual(0L, SearchCount(table, "alpha"));
            Assert.AreEqual(0L, SearchColumnCount(table, "data", "alpha"));
        }

        [TestMethod]
        public void GetPage_SearchKeywordWithUtf8Bom_StripsBom()
        {
            _databaseService.Open(_databasePath);

            PageResult page = _dataQueryService.GetPage(
                new DatabaseObject("items", DatabaseObjectType.Table),
                0,
                200,
                new SearchCriteria(null, "\uFEFFalpha"));

            Assert.AreEqual(1L, page.TotalRows);
            Assert.AreEqual("alpha", page.Data.Rows[0]["name"]);
        }

        [TestMethod]
        public void GetPage_SearchNumericValue_Matches()
        {
            _databaseService.Open(_databasePath);

            PageResult page = _dataQueryService.GetPage(
                new DatabaseObject("items", DatabaseObjectType.Table),
                0,
                200,
                new SearchCriteria("id", "2"));

            Assert.AreEqual(1L, page.TotalRows);
            Assert.AreEqual("2", page.Data.Rows[0]["id"]);
        }

        [TestMethod]
        public void GetPage_SearchNullCriteria_ReturnsAllRows()
        {
            _databaseService.Open(_databasePath);

            PageResult page = _dataQueryService.GetPage(
                new DatabaseObject("items", DatabaseObjectType.Table),
                0,
                200,
                null);

            Assert.AreEqual(2L, page.TotalRows);
            Assert.AreEqual(2, page.Data.Rows.Count);
        }

        [TestMethod]
        public void GetPage_RepeatedCalls_ReuseConnectionAndDisposeTables()
        {
            _databaseService.Open(_databasePath);
            SQLiteConnection connection = _databaseService.Connection;
            var big = new DatabaseObject("big", DatabaseObjectType.Table);

            for (int i = 0; i < 25; i++)
            {
                PageResult page = _dataQueryService.GetPage(big, 0, 100);
                try
                {
                    Assert.AreEqual(100, page.Data.Rows.Count);
                    Assert.AreEqual(1000L, page.TotalRows);
                }
                finally
                {
                    page.Data.Dispose();
                }
            }

            Assert.AreSame(connection, _databaseService.Connection);
            Assert.AreEqual(System.Data.ConnectionState.Open, connection.State);

            PageResult finalPage = _dataQueryService.GetPage(big, 0, 10);
            try
            {
                Assert.AreEqual(10, finalPage.Data.Rows.Count);
            }
            finally
            {
                finalPage.Data.Dispose();
            }
        }

        [TestMethod]
        public void GetPage_FailedSearch_LeavesConnectionUsable()
        {
            _databaseService.Open(_databasePath);
            var items = new DatabaseObject("items", DatabaseObjectType.Table);

            Assert.Throws<ArgumentException>(() =>
            {
                _dataQueryService.GetPage(items, 0, 100, new SearchCriteria("missing_column", "x"));
            });

            PageResult page = _dataQueryService.GetPage(items, 0, 100);
            try
            {
                Assert.AreEqual(2L, page.TotalRows);
                Assert.AreEqual(2, page.Data.Rows.Count);
            }
            finally
            {
                page.Data.Dispose();
            }
        }

        private long SearchCount(DatabaseObject table, string keyword)
        {
            return _dataQueryService.GetPage(
                table, 0, 200, new SearchCriteria(null, keyword)).TotalRows;
        }

        private long SearchColumnCount(DatabaseObject table, string columnName, string keyword)
        {
            return _dataQueryService.GetPage(
                table, 0, 200, new SearchCriteria(columnName, keyword)).TotalRows;
        }

        [TestMethod]
        public void GetPage_InvalidArguments_Throw()
        {
            var table = new DatabaseObject("items", DatabaseObjectType.Table);

            Assert.Throws<ArgumentNullException>(() =>
            {
                _dataQueryService.GetPage(null, 0, 100);
            });
            Assert.Throws<ArgumentOutOfRangeException>(() =>
            {
                _dataQueryService.GetPage(table, -1, 100);
            });
            Assert.Throws<ArgumentOutOfRangeException>(() =>
            {
                _dataQueryService.GetPage(table, 0, 0);
            });
        }

        [TestMethod]
        public void GetPage_WithoutOpenConnection_ThrowsInvalidOperation()
        {
            Assert.Throws<InvalidOperationException>(() =>
            {
                _dataQueryService.GetPage(
                    new DatabaseObject("items", DatabaseObjectType.Table),
                    0,
                    100);
            });
        }

        [TestMethod]
        public void Constructor_NullDatabaseService_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() =>
            {
                new DataQueryService(null);
            });
        }
    }
}
