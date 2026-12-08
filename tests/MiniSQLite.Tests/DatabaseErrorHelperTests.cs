using System;
using System.Data.SQLite;
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MiniSQLite.Helpers;

namespace MiniSQLite.Tests
{
    [TestClass]
    public class DatabaseErrorHelperTests
    {
        [TestMethod]
        public void GetFriendlyMessage_Null_ReturnsUnknownMessage()
        {
            StringAssert.Contains(
                DatabaseErrorHelper.GetFriendlyMessage(null),
                "unknown error");
        }

        [TestMethod]
        public void GetFriendlyMessage_NativeDependencyException_ReturnsMessage()
        {
            const string message = "The SQLite native library was not found.";
            var exception = new NativeDependencyException(message);

            Assert.AreEqual(message, DatabaseErrorHelper.GetFriendlyMessage(exception));
        }

        [TestMethod]
        public void GetFriendlyMessage_DllNotFound_ReturnsNativeLibraryMessage()
        {
            StringAssert.Contains(
                DatabaseErrorHelper.GetFriendlyMessage(new DllNotFoundException("missing")),
                "SQLite native library could not be loaded");
        }

        [TestMethod]
        public void GetFriendlyMessage_BadImageFormat_ReturnsArchitectureMessage()
        {
            StringAssert.Contains(
                DatabaseErrorHelper.GetFriendlyMessage(new BadImageFormatException("wrong")),
                "wrong architecture");
        }

        [TestMethod]
        public void GetFriendlyMessage_FileLoad_ReturnsSecurityMessage()
        {
            StringAssert.Contains(
                DatabaseErrorHelper.GetFriendlyMessage(new FileLoadException("blocked")),
                "Windows security");
        }

        [TestMethod]
        public void GetFriendlyMessage_TypeInitialization_UnwrapsInnerException()
        {
            var exception = new TypeInitializationException(
                "MiniSQLite",
                new DllNotFoundException("missing"));

            StringAssert.Contains(
                DatabaseErrorHelper.GetFriendlyMessage(exception),
                "SQLite native library could not be loaded");
        }

        [TestMethod]
        public void GetFriendlyMessage_FileNotFound_ReturnsMissingFileMessage()
        {
            StringAssert.Contains(
                DatabaseErrorHelper.GetFriendlyMessage(new FileNotFoundException("missing")),
                "does not exist");
        }

        [TestMethod]
        public void GetFriendlyMessage_UnauthorizedAccess_ReturnsPermissionMessage()
        {
            StringAssert.Contains(
                DatabaseErrorHelper.GetFriendlyMessage(new UnauthorizedAccessException("denied")),
                "permission");
        }

        [TestMethod]
        public void GetFriendlyMessage_PathTooLong_ReturnsPathMessage()
        {
            StringAssert.Contains(
                DatabaseErrorHelper.GetFriendlyMessage(new PathTooLongException("long")),
                "too long");
        }

        [TestMethod]
        public void GetFriendlyMessage_IoException_ReturnsReadMessage()
        {
            StringAssert.Contains(
                DatabaseErrorHelper.GetFriendlyMessage(new IOException("io")),
                "could not be read");
        }

        [TestMethod]
        public void GetFriendlyMessage_ObjectDisposed_ReturnsClosedConnectionMessage()
        {
            StringAssert.Contains(
                DatabaseErrorHelper.GetFriendlyMessage(new ObjectDisposedException("connection")),
                "connection was closed");
        }

        [DataTestMethod]
        [DataRow((int)SQLiteErrorCode.NotADb, "not a valid SQLite database")]
        [DataRow((int)SQLiteErrorCode.Corrupt, "appears to be corrupted")]
        [DataRow((int)SQLiteErrorCode.Busy, "currently in use")]
        [DataRow((int)SQLiteErrorCode.Locked, "currently in use")]
        [DataRow((int)SQLiteErrorCode.CantOpen, "could not be opened")]
        [DataRow((int)SQLiteErrorCode.Perm, "do not have permission")]
        [DataRow((int)SQLiteErrorCode.Auth, "encrypted or requires a password")]
        [DataRow((int)SQLiteErrorCode.IoErr, "disk I/O error")]
        [DataRow((int)SQLiteErrorCode.ReadOnly, "read-only and cannot be modified")]
        [DataRow((int)SQLiteErrorCode.Interrupt, "took too long")]
        [DataRow((int)SQLiteErrorCode.NoMem, "not enough memory")]
        [DataRow((int)SQLiteErrorCode.TooBig, "too large to display")]
        public void GetFriendlyMessage_SqliteErrorCode_ReturnsFriendlyMessage(
            int errorCode,
            string expectedText)
        {
            var exception = new SQLiteException((SQLiteErrorCode)errorCode, "test");

            StringAssert.Contains(
                DatabaseErrorHelper.GetFriendlyMessage(exception),
                expectedText);
        }

        [TestMethod]
        public void GetFriendlyMessage_EncryptedMessage_ReturnsEncryptedMessage()
        {
            var exception = new SQLiteException("file is encrypted or is not a database");

            StringAssert.Contains(
                DatabaseErrorHelper.GetFriendlyMessage(exception),
                "encrypted or requires a password");
        }

        [TestMethod]
        public void GetFriendlyMessage_MissingSchemaObject_ReturnsRefreshMessage()
        {
            var exception = new SQLiteException("no such table: items");

            StringAssert.Contains(
                DatabaseErrorHelper.GetFriendlyMessage(exception),
                "no longer exists");
        }

        [TestMethod]
        public void GetFriendlyMessage_InvalidOperation_ReturnsMessage()
        {
            const string message = "No database is currently open.";
            var exception = new InvalidOperationException(message);

            Assert.AreEqual(message, DatabaseErrorHelper.GetFriendlyMessage(exception));
        }

        [TestMethod]
        public void GetFriendlyMessage_GenericException_ReturnsOperationPrefix()
        {
            StringAssert.Contains(
                DatabaseErrorHelper.GetFriendlyMessage(new Exception("boom")),
                "boom");
        }
    }
}
