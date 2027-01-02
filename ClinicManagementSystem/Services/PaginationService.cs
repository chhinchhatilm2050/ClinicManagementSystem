using ClinicManagementSystem.Models;
using MongoDB.Driver;

namespace ClinicManagementSystem.Services
{
    public static class PaginationService
    {
        public static int NormalizePage(int? page)
        {
            return page is > 0 ? page.Value : 1;
        }

        public static int NormalizePageSize(int? pageSize)
        {
            return pageSize is > 0 && PaginationDefaults.PageSizes.Contains(pageSize.Value)
                ? pageSize.Value
                : PaginationDefaults.DefaultPageSize;
        }

        public static async Task<PagedResult<T>> GetPagedAsync<T>(
            IMongoCollection<T> collection,
            FilterDefinition<T> filter,
            SortDefinition<T> sort,
            int? page,
            int? pageSize)
        {
            var normalizedPageSize = NormalizePageSize(pageSize);
            var totalCount = await collection.CountDocumentsAsync(filter);
            var totalPages = totalCount == 0
                ? 0
                : (int)Math.Ceiling(totalCount / (double)normalizedPageSize);
            var normalizedPage = NormalizePage(page);

            if (totalPages == 0)
            {
                normalizedPage = 1;
            }
            else if (normalizedPage > totalPages)
            {
                normalizedPage = totalPages;
            }

            var items = await collection
                .Find(filter)
                .Sort(sort)
                .Skip((normalizedPage - 1) * normalizedPageSize)
                .Limit(normalizedPageSize)
                .ToListAsync();

            return new PagedResult<T>
            {
                Items = items,
                PageNumber = normalizedPage,
                PageSize = normalizedPageSize,
                TotalCount = totalCount,
                TotalPages = totalPages
            };
        }
    }
}
