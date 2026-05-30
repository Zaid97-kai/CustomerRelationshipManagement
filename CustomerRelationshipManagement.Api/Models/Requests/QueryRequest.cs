namespace CustomerRelationshipManagement.Api.Models.Requests
{
    /// <summary>
    /// Запрос на получение данных с фильтрацией и пагинацией
    /// </summary>
    public class QueryRequest
    {
        /// <summary>Номер страницы (начиная с 1)</summary>
        public int Page { get; set; } = 1;

        /// <summary>Размер страницы</summary>
        public int PageSize { get; set; } = 20;

        /// <summary>Фильтры (поле = значение)</summary>
        public Dictionary<string, object> Filters { get; set; } = new();

        /// <summary>Сортировка (поле ASC/DESC)</summary>
        public string OrderBy { get; set; }

        /// <summary>Какие поля выбрать</summary>
        public List<string> SelectFields { get; set; }

        /// <summary>Поиск по тексту (поиск по всем строковым полям)</summary>
        public string SearchTerm { get; set; }
    }
}
