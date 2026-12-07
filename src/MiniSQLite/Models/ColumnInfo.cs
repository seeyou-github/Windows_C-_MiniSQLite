using System;

namespace MiniSQLite.Models
{
    public sealed class ColumnInfo
    {
        public ColumnInfo(
            string name,
            string dataType,
            bool isNotNull,
            string defaultValue,
            int primaryKeyOrder)
        {
            if (name == null)
            {
                throw new ArgumentNullException(nameof(name));
            }

            if (primaryKeyOrder < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(primaryKeyOrder));
            }

            Name = name;
            DataType = dataType ?? string.Empty;
            IsNotNull = isNotNull;
            DefaultValue = defaultValue;
            PrimaryKeyOrder = primaryKeyOrder;
        }

        public string Name { get; private set; }

        public string DataType { get; private set; }

        public bool IsNotNull { get; private set; }

        public string DefaultValue { get; private set; }

        public int PrimaryKeyOrder { get; private set; }

        public bool IsPrimaryKey
        {
            get { return PrimaryKeyOrder > 0; }
        }
    }
}
