using System.Globalization;

namespace ClinicManagementSystem.Models.ViewModels
{
    public class PaginationViewModel
    {
        public int PageNumber { get; set; }
        public int PageSize { get; set; }
        public long TotalCount { get; set; }
        public int TotalPages { get; set; }
        public int FirstItemNumber { get; set; }
        public int LastItemNumber { get; set; }
        public string Action { get; set; } = "Index";
        public string ItemLabel { get; set; } = "records";
        public IReadOnlyList<int> PageSizes { get; set; } = PaginationDefaults.PageSizes;
        public Dictionary<string, string> RouteValues { get; set; } = new();
        public Dictionary<string, string> FilterValues { get; set; } = new();

        public bool HasPreviousPage => PageNumber > 1;
        public bool HasNextPage => PageNumber < TotalPages;

        public static PaginationViewModel From<T>(
            PagedResult<T> result,
            string action,
            IDictionary<string, string?>? filters = null,
            string itemLabel = "records")
        {
            var filterValues = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (filters != null)
            {
                foreach (var pair in filters)
                {
                    if (!string.IsNullOrWhiteSpace(pair.Value))
                    {
                        filterValues[pair.Key] = pair.Value.Trim();
                    }
                }
            }

            var routeValues = new Dictionary<string, string>(filterValues, StringComparer.OrdinalIgnoreCase)
            {
                ["pageSize"] = result.PageSize.ToString(CultureInfo.InvariantCulture)
            };

            return new PaginationViewModel
            {
                PageNumber = result.PageNumber,
                PageSize = result.PageSize,
                TotalCount = result.TotalCount,
                TotalPages = result.TotalPages,
                FirstItemNumber = result.FirstItemNumber,
                LastItemNumber = result.LastItemNumber,
                Action = action,
                ItemLabel = itemLabel,
                RouteValues = routeValues,
                FilterValues = filterValues
            };
        }
    }
}
