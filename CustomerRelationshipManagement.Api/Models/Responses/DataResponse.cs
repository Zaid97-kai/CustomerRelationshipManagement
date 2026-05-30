using CustomerRelationshipManagement.Core.Interfaces;

namespace CustomerRelationshipManagement.Api.Models.Responses
{
    /// <summary>
    /// Ответ с данными и пагинацией
    /// </summary>
    public class DataResponse<T>
    {
        public IEnumerable<T> Items { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalCount { get; set; }
        public int TotalPages { get; set; }
        public bool HasNext { get; set; }
        public bool HasPrev { get; set; }

        public static DataResponse<T> FromPagedResult(PagedResult<T> result, int page, int pageSize)
        {
            return new DataResponse<T>
            {
                Items = result.Items,
                Page = page,
                PageSize = pageSize,
                TotalCount = result.TotalCount,
                TotalPages = result.TotalPages,
                HasNext = result.HasNext,
                HasPrev = result.HasPrev
            };
        }
    }

    /// <summary>
    /// Ответ после вставки данных
    /// </summary>
    public class InsertResponse
    {
        public Guid Id { get; set; }
        public string Message { get; set; }
        public Dictionary<string, object> Data { get; set; }
    }

    /// <summary>
    /// Ответ после обновления
    /// </summary>
    public class UpdateResponse
    {
        public int RowsAffected { get; set; }
        public string Message { get; set; }
    }
}
