namespace CustomerRelationshipManagement.Core.Interfaces
{
    /// <summary>
    /// Репозиторий для динамической работы с данными (CRUD операции)
    /// </summary>
    public interface IDynamicRepository
    {
        /// <summary>Получить запись по ID</summary>
        /// <param name="entityName">Имя сущности</param>
        /// <param name="id">ID записи</param>
        Task<object> GetByIdAsync(string entityName, Guid id);

        /// <summary>Получить все записи с фильтрацией</summary>
        /// <param name="entityName">Имя сущности</param>
        /// <param name="filters">Словарь фильтров (поле -> значение)</param>
        /// <param name="orderBy">Сортировка (например, "CreatedAt DESC")</param>
        /// <param name="limit">Лимит записей</param>
        /// <param name="offset">Смещение (для пагинации)</param>
        Task<IEnumerable<object>> GetAllAsync(string entityName,
            Dictionary<string, object> filters = null,
            string orderBy = null,
            int? limit = null,
            int? offset = null);

        /// <summary>Вставить новую запись</summary>
        /// <param name="entityName">Имя сущности</param>
        /// <param name="data">Данные для вставки (поле -> значение)</param>
        /// <returns>ID созданной записи</returns>
        Task<Guid> InsertAsync(string entityName, Dictionary<string, object> data);

        /// <summary>Обновить запись</summary>
        /// <param name="entityName">Имя сущности</param>
        /// <param name="id">ID записи</param>
        /// <param name="data">Данные для обновления (поле -> значение)</param>
        /// <returns>Количество затронутых записей</returns>
        Task<int> UpdateAsync(string entityName, Guid id, Dictionary<string, object> data);

        /// <summary>Удалить запись</summary>
        /// <param name="entityName">Имя сущности</param>
        /// <param name="id">ID записи</param>
        /// <param name="softDelete">Мягкое удаление (если включено в сущности)</param>
        /// <returns>Количество затронутых записей</returns>
        Task<int> DeleteAsync(string entityName, Guid id, bool softDelete = true);

        /// <summary>Выполнить произвольный SQL запрос</summary>
        /// <param name="sql">SQL запрос</param>
        /// <param name="parameters">Параметры запроса</param>
        Task<IEnumerable<object>> QueryAsync(string sql, object parameters = null);

        /// <summary>Выполнить произвольный SQL запрос и вернуть первую запись</summary>
        Task<object> QueryFirstOrDefaultAsync(string sql, object parameters = null);

        /// <summary>Выполнить команду (INSERT/UPDATE/DELETE)</summary>
        Task<int> ExecuteAsync(string sql, object parameters = null);

        /// <summary>Получить количество записей по фильтру</summary>
        /// <param name="entityName">Имя сущности</param>
        /// <param name="filters">Фильтры</param>
        Task<int> CountAsync(string entityName, Dictionary<string, object> filters = null);

        /// <summary>Проверить существование записи</summary>
        Task<bool> ExistsAsync(string entityName, Guid id);

        /// <summary>Получить записи с пагинацией</summary>
        Task<PagedResult<object>> GetPagedAsync(string entityName,
            int page = 1,
            int pageSize = 20,
            Dictionary<string, object> filters = null,
            string orderBy = null);
    }

    /// <summary>
    /// Результат пагинации
    /// </summary>
    public class PagedResult<T>
    {
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalCount { get; set; }
        public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
        public List<T> Items { get; set; } = new();
        public bool HasNext => Page < TotalPages;
        public bool HasPrev => Page > 1;
    }
}
