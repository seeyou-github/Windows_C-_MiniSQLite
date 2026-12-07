using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MiniSQLite.Models;

namespace MiniSQLite.Tests
{
    [TestClass]
    public class SearchCriteriaTests
    {
        [TestMethod]
        public void Constructor_ValidValues_StoresProperties()
        {
            var criteria = new SearchCriteria("name", "alpha");

            Assert.AreEqual("name", criteria.ColumnName);
            Assert.AreEqual("alpha", criteria.Keyword);
            Assert.IsTrue(criteria.HasKeyword);
        }

        [TestMethod]
        public void Constructor_EmptyColumnName_UsesNull()
        {
            var criteria = new SearchCriteria(string.Empty, "alpha");

            Assert.IsNull(criteria.ColumnName);
            Assert.IsTrue(criteria.HasKeyword);
        }

        [TestMethod]
        public void Constructor_KeywordWithUtf8Bom_StripsBom()
        {
            var criteria = new SearchCriteria(null, "\uFEFFalpha");

            Assert.AreEqual("alpha", criteria.Keyword);
            Assert.IsTrue(criteria.HasKeyword);
        }

        [TestMethod]
        public void Constructor_BomOnlyKeyword_HasNoKeyword()
        {
            var criteria = new SearchCriteria(null, "\uFEFF");

            Assert.AreEqual(string.Empty, criteria.Keyword);
            Assert.IsFalse(criteria.HasKeyword);
        }

        [TestMethod]
        public void Constructor_EmptyKeyword_HasNoKeyword()
        {
            var criteria = new SearchCriteria(null, string.Empty);

            Assert.IsFalse(criteria.HasKeyword);
        }

        [TestMethod]
        public void Constructor_NullKeyword_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() =>
            {
                new SearchCriteria(null, null);
            });
        }
    }
}
