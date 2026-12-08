using System;
using System.Data.SQLite;
using System.IO;

namespace MiniSQLite.Helpers
{
    public static class DatabaseErrorHelper
    {
        public static string GetFriendlyMessage(Exception exception)
        {
            if (exception == null)
            {
                return "An unknown error occurred.";
            }

            if (exception is NativeDependencyException)
            {
                return exception.Message;
            }

            var typeInitialization = exception as TypeInitializationException;
            if (typeInitialization != null && typeInitialization.InnerException != null)
            {
                return GetFriendlyMessage(typeInitialization.InnerException);
            }

            if (exception is DllNotFoundException)
            {
                return "The SQLite native library could not be loaded. Make sure the x64 folder and SQLite.Interop.dll are present next to MiniSQLite.exe.";
            }

            if (exception is BadImageFormatException)
            {
                return "The SQLite native library has the wrong architecture. MiniSQLite requires 64-bit Windows and the x64 SQLite.Interop.dll.";
            }

            if (exception is FileLoadException)
            {
                return "The SQLite native library could not be loaded. It may be blocked by Windows security. If the ZIP file was downloaded, unblock it before extracting.";
            }

            if (exception is PlatformNotSupportedException)
            {
                return exception.Message;
            }

            if (exception is FileNotFoundException || exception is DirectoryNotFoundException)
            {
                return "The selected database file does not exist.";
            }

            if (exception is UnauthorizedAccessException)
            {
                return "You do not have permission to read the selected database file.";
            }

            if (exception is PathTooLongException)
            {
                return "The database file path is too long.";
            }

            if (exception is IOException)
            {
                return "The database file could not be read. It may have been moved, deleted, or is being used by another program.";
            }

            if (exception is ObjectDisposedException)
            {
                return "The database connection was closed. Reopen the database and try again.";
            }

            SQLiteException sqliteException = exception as SQLiteException;
            if (sqliteException != null)
            {
                string message = sqliteException.Message ?? string.Empty;
                if (message.IndexOf("encrypted", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return "The database is encrypted or requires a password. Password-protected databases are not supported.";
                }

                if (message.IndexOf("no such table", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    message.IndexOf("no such view", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    message.IndexOf("no such column", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return "The selected table, view, or column no longer exists. Refresh the database object list and try again.";
                }

                switch (sqliteException.ResultCode)
                {
                    case SQLiteErrorCode.NotADb:
                        return "The selected file is not a valid SQLite database, or it is encrypted/password-protected. Password-protected databases are not supported.";
                    case SQLiteErrorCode.Corrupt:
                        return "The database file appears to be corrupted and cannot be opened.";
                    case SQLiteErrorCode.Busy:
                    case SQLiteErrorCode.Locked:
                        return "The database is currently in use by another program. Close the other program and try again.";
                    case SQLiteErrorCode.CantOpen:
                        return "The database file could not be opened. It may be missing, locked, or inaccessible.";
                    case SQLiteErrorCode.Perm:
                        return "You do not have permission to read the selected database file.";
                    case SQLiteErrorCode.Auth:
                        return "The database is encrypted or requires a password. Password-protected databases are not supported.";
                    case SQLiteErrorCode.IoErr:
                        return "A disk I/O error occurred while reading the database file.";
                    case SQLiteErrorCode.ReadOnly:
                        return "The database is read-only and cannot be modified.";
                    case SQLiteErrorCode.Interrupt:
                        return "The database query took too long and was cancelled.";
                    case SQLiteErrorCode.NoMem:
                        return "There is not enough memory to complete the database operation.";
                    case SQLiteErrorCode.TooBig:
                        return "The database value is too large to display.";
                    default:
                        return "The database operation failed: " + sqliteException.Message;
                }
            }

            if (exception is ArgumentException || exception is InvalidOperationException)
            {
                return exception.Message;
            }

            return "The database operation failed: " + exception.Message;
        }
    }
}
