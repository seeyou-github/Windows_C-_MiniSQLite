using System;
using System.Globalization;
using System.IO;

namespace MiniSQLite.Helpers
{
    /// <summary>
    /// Opt-in shutdown tracing. Enable by setting the environment variable
    /// MINSQLITE_DIAG=1 before launching; the log is written to
    /// %TEMP%\MiniSQLite-shutdown.log. Nothing is written unless enabled.
    /// </summary>
    internal static class ShutdownTrace
    {
        private static readonly object SyncRoot = new object();

        private static readonly bool Enabled =
            string.Equals(
                Environment.GetEnvironmentVariable("MINSQLITE_DIAG"),
                "1",
                StringComparison.Ordinal);

        private static readonly string LogPath = Path.Combine(
            Path.GetTempPath(),
            "MiniSQLite-shutdown.log");

        public static void Write(string message)
        {
            if (!Enabled)
            {
                return;
            }

            try
            {
                lock (SyncRoot)
                {
                    File.AppendAllText(
                        LogPath,
                        DateTime.Now.ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture) +
                        " " + message + Environment.NewLine);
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
