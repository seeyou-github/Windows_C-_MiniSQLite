using System;
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MiniSQLite.Services;

namespace MiniSQLite.Tests
{
    [TestClass]
    public class StartupDiagnosticsTests
    {
        [TestMethod]
        public void VerifyRuntime_X64TestProcess_Succeeds()
        {
            Assert.IsTrue(Environment.Is64BitProcess);
            Assert.IsTrue(Environment.Is64BitOperatingSystem);

            StartupDiagnostics.VerifyRuntime();
        }

        [TestMethod]
        public void NativeDependencyPath_PointsToX64InteropLibrary()
        {
            string path = StartupDiagnostics.NativeDependencyPath;

            Assert.IsTrue(File.Exists(path), path);
            StringAssert.EndsWith(path, Path.Combine("x64", "SQLite.Interop.dll"));
        }

        [TestMethod]
        public void GetSqliteVersion_ReturnsSqlite3Version()
        {
            string version = StartupDiagnostics.GetSqliteVersion();

            Assert.IsFalse(string.IsNullOrWhiteSpace(version));
            StringAssert.StartsWith(version, "3.");
        }
    }
}
