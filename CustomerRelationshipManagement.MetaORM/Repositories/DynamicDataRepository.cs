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
            SqlQueryBuilder queryBuilder)
        {
            _connection = connection;
            _metadataRepo = metadataRepo;
            _queryBuilder = queryBuilder;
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
            Dictionary<string, object> filters = null!,
            string orderBy = null!,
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

            var mapped = MapToColumnNames(entity.Fields!, data);

            if (!mapped.ContainsKey("Id"))
                mapped["Id"] = Guid.NewGuid();

            var (sql, parameters) = _queryBuilder.BuildInsert(
                entity.TableName, mapped,
                enableSoftDelete: entity.EnableSoftDelete,
                enableAudit: entity.EnableAudit);

            return await _connection.ExecuteScalarAsync<Guid>(sql, parameters);
        }

        public async Task<int> UpdateAsync(string entityName, Guid id, Dictionary<string, object> data)
        {
            var entity = await _metadataRepo.GetByNameAsync(entityName);

            var mapped = MapToColumnNames(entity.Fields!, data);

            var (sql, parameters) = _queryBuilder.BuildUpdate(entity, id, mapped);

            return await _connection.ExecuteAsync(sql, parameters);
        }

        /// <summary>
        /// Translates a payload keyed by field names (e.g. "FirstName") to a payload keyed by
        /// the actual database column names (e.g. "first_name"). Keys that already match a column
        /// name, or that have no matching field, are passed through unchanged.
        /// String values for Guid/Reference fields are parsed to System.Guid so that PostgreSQL
        /// receives the correct uuid type rather than text.
        /// </summary>
        private static Dictionary<string, object> MapToColumnNames(
            IEnumerable<Core.Entities.MetaField> fields,
            Dictionary<string, object> data)
        {
            var fieldList = fields.ToList();

            // Build lookup: fieldName or columnName (case-insensitive) → (columnName, fieldType)
            var nameToMeta = fieldList.ToDictionary(
                f => f.Name,
                f => (f.ColumnName, f.Type),
                StringComparer.OrdinalIgnoreCase);

            var columnToMeta = fieldList.ToDictionary(
                f => f.ColumnName,
                f => (f.ColumnName, f.Type),
                StringComparer.OrdinalIgnoreCase);

            var result = new Dictionary<string, object>(data.Count, StringComparer.OrdinalIgnoreCase);
            foreach (var (key, value) in data)
            {
                string columnName;
                Core.Enums.FieldType? fieldType = null;

                if (nameToMeta.TryGetValue(key, out var meta))
                {
                    columnName = meta.ColumnName;
                    fieldType = meta.Type;
                }
                else if (columnToMeta.TryGetValue(key, out var colMeta))
                {
                    columnName = colMeta.ColumnName;
                    fieldType = colMeta.Type;
                }
                else
                {
                    columnName = key;
                }

                result[columnName] = CoerceValue(value, fieldType);
            }
            return result;
        }

        private static object CoerceValue(object value, Core.Enums.FieldType? fieldType)
        {
            if (value is string str && (fieldType == Core.Enums.FieldType.Guid || fieldType == Core.Enums.FieldType.Reference))
            {
                if (Guid.TryParse(str, out var guid))
                    return guid;
            }
            return value;
        }

        public async Task<int> DeleteAsync(string entityName, Guid id, bool softDelete = true)
        {
            var entity = await _metadataRepo.GetByNameAsync(entityName);

            var (sql, parameters) = _queryBuilder.BuildDelete(entity.TableName, id, softDelete && entity.EnableSoftDelete);

            return await _connection.ExecuteAsync(sql, parameters);
        }

        public async Task<dynamic> QueryFirstOrDefaultAsync(string sql, object parameters = null!)
        {
            return await _connection.QueryFirstOrDefaultAsync<dynamic>(sql, parameters);
        }

        public async Task<IEnumerable<dynamic>> QueryAsync(string sql, object parameters = null!)
        {
            return await _connection.QueryAsync(sql, parameters);
        }

        public async Task<int> ExecuteAsync(string sql, object parameters = null!)
        {
            return await _connection.ExecuteAsync(sql, parameters);
        }

        /// <summary>
        /// Получить количество записей по фильтру
        /// </summary>
        public async Task<int> CountAsync(string entityName, Dictionary<string, object> filters = null!)
        {
            var entity = await _metadataRepo.GetByNameAsync(entityName);
            var (sql, parameters) = _queryBuilder.BuildSelect(
                entity.TableName,
                columns: new List<string>(),   // triggers COUNT(*) via the overload below
                filters: filters,
                enableSoftDelete: entity.EnableSoftDelete);

            // Replace SELECT * with COUNT(1) — splice from the first FROM keyword
            sql = "SELECT COUNT(1)" + sql[sql.IndexOf(" FROM ")..];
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
            Dictionary<string, object> filters = null!,
            string orderBy = null!)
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
                Items = [.. items]
            };
        }
    }
}
