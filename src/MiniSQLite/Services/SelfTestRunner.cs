using System;
using System.Data.SQLite;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;
using MiniSQLite.Forms;

namespace MiniSQLite.Services
{
    internal static class SelfTestRunner
    {
        private const string LogFileName = "self-test.log";

        public static int Run()
        {
            var log = new StringBuilder();
            string logPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, LogFileName);

            try
            {
                log.AppendLine("MiniSQLite self-test");
                log.AppendLine("Version: " + typeof(SelfTestRunner).Assembly.GetName().Version);
                log.AppendLine("OS: " + Environment.OSVersion);
                log.AppendLine("Runtime: " + Environment.Version);
                log.AppendLine("64-bit OS: " + Environment.Is64BitOperatingSystem);
                log.AppendLine("64-bit process: " + Environment.Is64BitProcess);
                log.AppendLine("Native library: " + StartupDiagnostics.NativeDependencyPath);

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);

                log.AppendLine("SQLite: " + StartupDiagnostics.GetSqliteVersion());

                using (var form = new MainForm())
                {
                    if (form.Controls.Count == 0)
                    {
                        throw new InvalidOperationException("The main window did not initialize correctly.");
                    }
                }

                log.AppendLine("Main window: initialized");

                RunDatabaseRoundTrip(log);

                log.AppendLine("Self-test passed.");
                WriteLog(logPath, log);
                return 0;
            }
            catch (Exception exception)
            {
                log.AppendLine("Self-test failed: " + exception);
                WriteLog(logPath, log);
                return 1;
            }
        }

        private static void RunDatabaseRoundTrip(StringBuilder log)
        {
            string directory = Path.Combine(
                Path.GetTempPath(),
                "MiniSQLite.SelfTest",
                Guid.NewGuid().ToString("N"));
            string databasePath = Path.Combine(directory, "self-test.db");

            Directory.CreateDirectory(directory);
            try
            {
                using (var connection = new SQLiteConnection(
                    "Data Source=" + databasePath + ";Version=3;Pooling=False;"))
                {
                    connection.Open();
                    using (SQLiteCommand command = connection.CreateCommand())
                    {
                        command.CommandText =
                            "CREATE TABLE sample (id INTEGER PRIMARY KEY, name TEXT);" +
                            "INSERT INTO sample (name) VALUES ('alpha');" +
                            "INSERT INTO sample (name) VALUES ('beta');";
                        command.ExecuteNonQuery();
                    }
                }

                SQLiteConnection.ClearAllPools();
                log.AppendLine("Temporary database: created");

                using (var service = new DatabaseService())
                {
                    service.Open(databasePath);

                    long rowCount;
                    bool writeRejected = false;
                    using (var lease = service.AcquireConnection())
                    {
                        using (SQLiteCommand command = lease.Connection.CreateCommand())
                        {
                            command.CommandText = "SELECT count(*) FROM sample;";
                            rowCount = Convert.ToInt64(
                                command.ExecuteScalar(),
                                CultureInfo.InvariantCulture);
                        }

                        if (rowCount != 2)
                        {
                            throw new InvalidOperationException(
                                "Unexpected row count in the temporary database: " +
                                rowCount.ToString(CultureInfo.InvariantCulture));
                        }

                        try
                        {
                            using (SQLiteCommand command = lease.Connection.CreateCommand())
                            {
                                command.CommandText = "INSERT INTO sample (name) VALUES ('blocked');";
                                command.ExecuteNonQuery();
                            }
                        }
                        catch (SQLiteException exception)
                        {
                            writeRejected = exception.ResultCode == SQLiteErrorCode.ReadOnly;
                        }
                    }

                    if (!writeRejected)
                    {
                        throw new InvalidOperationException("The read-only safety check failed.");
                    }
                }

                log.AppendLine("Read-only database access: verified");
            }
            finally
            {
                SQLiteConnection.ClearAllPools();
                TryDeleteDirectory(directory);
            }
        }

        private static void WriteLog(string path, StringBuilder log)
        {
            try
            {
                File.WriteAllText(path, log.ToString());
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }

        private static void TryDeleteDirectory(string path)
        {
            try
            {
                if (Directory.Exists(path))
                {
                    Directory.Delete(path, true);
                }
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
    }
}
