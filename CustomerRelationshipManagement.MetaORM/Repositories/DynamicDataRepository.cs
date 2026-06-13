using CustomerRelationshipManagement.Core.Interfaces;
using CustomerRelationshipManagement.MetaORM.Builders;
using Dapper;
using System.Data;

namespace CustomerRelationshipManagement.MetaORM.Repositories
{
    /// <summary>
    /// Репозиторий для динамической работы с данными
    /// </summary>
    public class DynamicDataRepository : IDynamicRepository
    {
        private readonly IDbConnection _connection;
        private readonly IEntityMetadataRepository _metadataRepo;
        private readonly SqlQueryBuilder _queryBuilder;

        public DynamicDataRepository(
            IDbConnection connection,
            IEntityMetadataRepository metadataRepo,
            string defaultSchema = "dbo")
        {
            _connection = connection;
            _metadataRepo = metadataRepo;
            _queryBuilder = new SqlQueryBuilder(defaultSchema);
        }

        public async Task<object> GetByIdAsync(string entityName, Guid id)
        {
            var entity = await _metadataRepo.GetByNameAsync(entityName);

            var (sql, parameters) = _queryBuilder.BuildSelect(
                entity.TableName,
                filters: new Dictionary<string, object> { { "Id", id } },
                enableSoftDelete: entity.EnableSoftDelete
            );

            return await _connection.QueryFirstOrDefaultAsync<dynamic>(sql, parameters);
        }

        public async Task<IEnumerable<object>> GetAllAsync(string entityName,
            Dictionary<string, object> filters = null,
            string orderBy = null,
            int? limit = null,
            int? offset = null)
        {
            var entity = await _metadataRepo.GetByNameAsync(entityName);

            var (sql, parameters) = _queryBuilder.BuildSelect(
                entity.TableName,
                filters: filters,
                orderBy: orderBy,
                limit: limit,
                offset: offset,
                enableSoftDelete: entity.EnableSoftDelete
            );

            var results = await _connection.QueryAsync(sql, parameters);
            return results.Cast<object>();
        }

        public async Task<Guid> InsertAsync(string entityName, Dictionary<string, object> data)
        {
            var entity = await _metadataRepo.GetByNameAsync(entityName);

            if (!data.ContainsKey("Id"))
                data["Id"] = Guid.NewGuid();

            var (sql, parameters) = _queryBuilder.BuildInsert(
                entity.TableName, data,
                enableSoftDelete: entity.EnableSoftDelete,
                enableAudit: entity.EnableAudit);

            return await _connection.ExecuteScalarAsync<Guid>(sql, parameters);
        }

        public async Task<int> UpdateAsync(string entityName, Guid id, Dictionary<string, object> data)
        {
            var entity = await _metadataRepo.GetByNameAsync(entityName);

            var (sql, parameters) = _queryBuilder.BuildUpdate(entity.TableName, id, data);

            return await _connection.ExecuteAsync(sql, parameters);
        }

        public async Task<int> DeleteAsync(string entityName, Guid id, bool softDelete = true)
        {
            var entity = await _metadataRepo.GetByNameAsync(entityName);

            var (sql, parameters) = _queryBuilder.BuildDelete(entity.TableName, id, softDelete && entity.EnableSoftDelete);

            return await _connection.ExecuteAsync(sql, parameters);
        }

        public async Task<dynamic> QueryFirstOrDefaultAsync(string sql, object parameters = null)
        {
            return await _connection.QueryFirstOrDefaultAsync<dynamic>(sql, parameters);
        }

        public async Task<IEnumerable<dynamic>> QueryAsync(string sql, object parameters = null)
        {
            return await _connection.QueryAsync(sql, parameters);
        }

        public async Task<int> ExecuteAsync(string sql, object parameters = null)
        {
            return await _connection.ExecuteAsync(sql, parameters);
        }

        /// <summary>
        /// Получить количество записей по фильтру
        /// </summary>
        public async Task<int> CountAsync(string entityName, Dictionary<string, object> filters = null)
        {
            var entity = await _metadataRepo.GetByNameAsync(entityName);

            var schema = _queryBuilder.GetSchema();
            var conditions = new List<string>();
            var parameters = new Dictionary<string, object>();

            if (filters != null && filters.Any())
            {
                foreach (var filter in filters)
                {
                    var paramName = $"@p{parameters.Count}";
                    conditions.Add($"[{filter.Key}] = {paramName}");
                    parameters[paramName] = filter.Value;
                }
            }

            if (entity.EnableSoftDelete)
            {
                conditions.Add("[IsDeleted] = 0");
            }

            var whereClause = conditions.Any() ? "WHERE " + string.Join(" AND ", conditions) : "";
            var sql = $"SELECT COUNT(1) FROM [{schema}].[{entity.TableName}] {whereClause}";

            return await _connection.ExecuteScalarAsync<int>(sql, parameters);
        }

        /// <summary>
        /// Проверить существование записи
        /// </summary>
        public async Task<bool> ExistsAsync(string entityName, Guid id)
        {
            var count = await CountAsync(entityName, new Dictionary<string, object> { { "Id", id } });
            return count > 0;
        }

        /// <summary>
        /// Получить записи с пагинацией
        /// </summary>
        public async Task<PagedResult<object>> GetPagedAsync(string entityName,
            int page = 1,
            int pageSize = 20,
            Dictionary<string, object> filters = null,
            string orderBy = null)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 20;

            var offset = (page - 1) * pageSize;

            var totalCount = await CountAsync(entityName, filters);

            var items = await GetAllAsync(entityName, filters, orderBy, pageSize, offset);

            return new PagedResult<object>
            {
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount,
                Items = items.ToList()
            };
        }
    }
}
