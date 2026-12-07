using System;
using System.Data;

namespace MiniSQLite.Models
{
    public sealed class PageResult
    {
        public PageResult(DataTable data, long totalRows)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            if (totalRows < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(totalRows));
            }

            Data = data;
            TotalRows = totalRows;
        }

        public DataTable Data { get; private set; }

        public long TotalRows { get; private set; }
    }
}
