using System;

namespace MiniSQLite.Models
{
    public sealed class SearchCriteria
    {
        public SearchCriteria(string columnName, string keyword)
        {
            if (keyword == null)
            {
                throw new ArgumentNullException(nameof(keyword));
            }

            ColumnName = string.IsNullOrEmpty(columnName) ? null : columnName;
            Keyword = StripUtf8Bom(keyword);
        }

        public string ColumnName { get; private set; }

        public string Keyword { get; private set; }

        public bool HasKeyword
        {
            get { return !string.IsNullOrEmpty(Keyword); }
        }

        private static string StripUtf8Bom(string value)
        {
            if (value.Length > 0 && value[0] == '\uFEFF')
            {
                return value.Substring(1);
            }

            return value;
        }
    }
}
