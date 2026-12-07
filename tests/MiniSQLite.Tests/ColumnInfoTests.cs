using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MiniSQLite.Models;

namespace MiniSQLite.Tests
{
    [TestClass]
    public class ColumnInfoTests
    {
        [TestMethod]
        public void Constructor_ValidValues_StoresProperties()
        {
            var column = new ColumnInfo("name", "TEXT", true, "'unknown'", 2);

            Assert.AreEqual("name", column.Name);
            Assert.AreEqual("TEXT", column.DataType);
            Assert.IsTrue(column.IsNotNull);
            Assert.AreEqual("'unknown'", column.DefaultValue);
            Assert.AreEqual(2, column.PrimaryKeyOrder);
            Assert.IsTrue(column.IsPrimaryKey);
        }

        [TestMethod]
        public void Constructor_NullDataType_UsesEmptyString()
        {
            var column = new ColumnInfo("name", null, false, null, 0);

            Assert.AreEqual(string.Empty, column.DataType);
            Assert.IsNull(column.DefaultValue);
            Assert.IsFalse(column.IsPrimaryKey);
        }

        [TestMethod]
        public void Constructor_NullName_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() =>
            {
                new ColumnInfo(null, "TEXT", false, null, 0);
            });
        }

        [TestMethod]
        public void Constructor_NegativePrimaryKeyOrder_ThrowsArgumentOutOfRangeException()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
            {
                new ColumnInfo("id", "INTEGER", false, null, -1);
            });
        }
    }
}
