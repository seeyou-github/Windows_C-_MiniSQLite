using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MiniSQLite.Helpers;

namespace MiniSQLite.Tests
{
    [TestClass]
    public class IdentifierHelperTests
    {
        [TestMethod]
        public void QuoteIdentifier_SimpleName_ReturnsQuotedName()
        {
            Assert.AreEqual("\"users\"", IdentifierHelper.QuoteIdentifier("users"));
        }

        [TestMethod]
        public void QuoteIdentifier_EmbeddedQuote_DoublesQuote()
        {
            Assert.AreEqual("\"quo\"\"te\"", IdentifierHelper.QuoteIdentifier("quo\"te"));
        }

        [TestMethod]
        public void QuoteIdentifier_SpacesAndChinese_ReturnsQuotedName()
        {
            Assert.AreEqual("\"表 名\"", IdentifierHelper.QuoteIdentifier("表 名"));
        }

        [TestMethod]
        public void QuoteIdentifier_NullOrEmpty_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() =>
            {
                IdentifierHelper.QuoteIdentifier(null);
            });
            Assert.Throws<ArgumentException>(() =>
            {
                IdentifierHelper.QuoteIdentifier(string.Empty);
            });
        }

        [TestMethod]
        public void QuoteIdentifier_NullCharacter_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() =>
            {
                IdentifierHelper.QuoteIdentifier("bad\0name");
            });
        }
    }
}
