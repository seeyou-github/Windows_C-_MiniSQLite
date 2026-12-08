using System;

namespace MiniSQLite.Helpers
{
    public sealed class NativeDependencyException : Exception
    {
        public NativeDependencyException(string message)
            : base(message)
        {
        }

        public NativeDependencyException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
