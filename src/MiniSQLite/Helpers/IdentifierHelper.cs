using System;

namespace MiniSQLite.Helpers
{
    public static class IdentifierHelper
    {
        public static string QuoteIdentifier(string identifier)
        {
            if (string.IsNullOrEmpty(identifier))
            {
                throw new ArgumentException("An identifier is required.", nameof(identifier));
            }

            if (identifier.IndexOf('\0') >= 0)
            {
                throw new ArgumentException("An identifier cannot contain a null character.", nameof(identifier));
            }

            return "\"" + identifier.Replace("\"", "\"\"") + "\"";
        }
    }
}
