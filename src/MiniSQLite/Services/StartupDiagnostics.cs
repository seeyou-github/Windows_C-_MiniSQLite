using System;
using System.Data.SQLite;
using System.Globalization;
using System.IO;
using MiniSQLite.Helpers;

namespace MiniSQLite.Services
{
    public static class StartupDiagnostics
    {
        private const string NativeFolderName = "x64";
        private const string NativeFileName = "SQLite.Interop.dll";

        public static string NativeDependencyPath
        {
            get
            {
                string baseDirectory = AppDomain.CurrentDomain.BaseDirectory;
                string x64Path = Path.Combine(baseDirectory, NativeFolderName, NativeFileName);
                if (File.Exists(x64Path))
                {
                    return x64Path;
                }

                string directPath = Path.Combine(baseDirectory, NativeFileName);
                return File.Exists(directPath) ? directPath : x64Path;
            }
        }

        public static void VerifyRuntime()
        {
            if (!Environment.Is64BitOperatingSystem || !Environment.Is64BitProcess)
            {
                throw new NativeDependencyException(
                    "MiniSQLite requires 64-bit Windows. Use the x64 release package.");
            }

            if (!File.Exists(NativeDependencyPath))
            {
                throw new NativeDependencyException(
                    "The SQLite native library was not found. Extract the complete MiniSQLite package and keep the x64 folder next to MiniSQLite.exe.");
            }
        }

        public static string GetSqliteVersion()
        {
            VerifyRuntime();

            using (var connection = new SQLiteConnection("Data Source=:memory:;Version=3;Pooling=False;"))
            {
                connection.Open();
                using (SQLiteCommand command = connection.CreateCommand())
                {
                    command.CommandText = "SELECT sqlite_version();";
                    return Convert.ToString(command.ExecuteScalar(), CultureInfo.InvariantCulture);
                }
            }
        }
    }
}
