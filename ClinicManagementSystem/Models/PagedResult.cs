namespace ClinicManagementSystem.Models
{
    public static class PaginationDefaults
    {
        public const int DefaultPageSize = 10;
        public static readonly int[] PageSizes = { 10, 25, 50 };
    }

    public class PagedResult<T>
    {
        public List<T> Items { get; set; } = new();
        public int PageNumber { get; set; } = 1;
        public int PageSize { get; set; } = PaginationDefaults.DefaultPageSize;
        public long TotalCount { get; set; }
        public int TotalPages { get; set; }

        public bool HasPreviousPage => PageNumber > 1;
        public bool HasNextPage => PageNumber < TotalPages;

        public int FirstItemNumber => TotalCount == 0
            ? 0
            : (int)Math.Min((long)(PageNumber - 1) * PageSize + 1, TotalCount);

        public int LastItemNumber => TotalCount == 0
            ? 0
            : (int)Math.Min((long)PageNumber * PageSize, TotalCount);

        public PagedResult<TOut> Map<TOut>(List<TOut> items)
        {
            return new PagedResult<TOut>
            {
                Items = items,
                PageNumber = PageNumber,
                PageSize = PageSize,
                TotalCount = TotalCount,
                TotalPages = TotalPages
            };
        }
    }
}
