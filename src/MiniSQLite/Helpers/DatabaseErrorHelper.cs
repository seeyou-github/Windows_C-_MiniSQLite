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

            SQLiteException sqliteException = exception as SQLiteException;
            if (sqliteException != null)
            {
                string message = sqliteException.Message ?? string.Empty;
                if (message.IndexOf("encrypted", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return "The database is encrypted or requires a password. Password-protected databases are not supported.";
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
