using System.Text.Json;
using CustomerRelationshipManagement.Api.Models.Requests;
using CustomerRelationshipManagement.Api.Models.Responses;
using CustomerRelationshipManagement.Core.Enums;
using CustomerRelationshipManagement.Core.Interfaces;
using CustomerRelationshipManagement.MetaORM.Builders;
using Dapper;
using Microsoft.AspNetCore.Mvc;
using System.Data;

namespace CustomerRelationshipManagement.Api.Controllers
{
    [ApiController]
    [Route("api/data/{entityName}")]
    [Produces("application/json")]
    public class DataController : ControllerBase
    {
        private readonly IDynamicRepository _dataRepo;
        private readonly IEntityMetadataRepository _metaRepo;
        private readonly IDbConnection _connection;
        private readonly IDbDialect _d;
        private readonly ILogger<DataController> _logger;

        public DataController(
            IDynamicRepository dataRepo,
            IEntityMetadataRepository metaRepo,
            IDbConnection connection,
            IDbDialect dialect,
            ILogger<DataController> logger)
        {
            _dataRepo = dataRepo;
            _metaRepo = metaRepo;
            _connection = connection;
            _d = dialect;
            _logger = logger;
        }

        /// <summary>Получить список записей с пагинацией и поиском</summary>
        [HttpGet]
        public async Task<ActionResult<DataResponse<object>>> GetAll(
            string entityName,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            [FromQuery] string? orderBy = null,
            [FromQuery] string? search = null)
        {
            var entity = await _metaRepo.GetByNameAsync(entityName);
            var filters = new Dictionary<string, object>();

            if (!string.IsNullOrEmpty(search))
            {
                var stringFields = entity.Fields.Where(f => f.Type == FieldType.String).ToList();
                if (stringFields.Any())
                {
                    var conditions = stringFields.Select(f => $"{_d.Q(f.ColumnName)} LIKE @search").ToList();
                    var softDeleteClause = entity.EnableSoftDelete ? $" AND {_d.Q("IsDeleted")} = {_d.BoolLiteral(false)}" : "";
                    var whereClause = $" WHERE ({string.Join(" OR ", conditions)}){softDeleteClause}";
                    var countSql = $"SELECT COUNT(1) FROM {_d.T(entity.TableName)}{whereClause}";
                    var dataSql = $"SELECT * FROM {_d.T(entity.TableName)}{whereClause}"
                                  + _d.BuildPaginationSuffix(pageSize, (page - 1) * pageSize, null);

                    var param = new { search = $"%{search}%" };
                    var totalCount = await _connection.ExecuteScalarAsync<int>(countSql, param);
                    var items = (await _connection.QueryAsync(dataSql, param)).Cast<object>().ToList();

                    var pagedResult = new PagedResult<object>
                    {
                        Page = page,
                        PageSize = pageSize,
                        TotalCount = totalCount,
                        Items = items
                    };
                    return Ok(DataResponse<object>.FromPagedResult(pagedResult, page, pageSize));
                }
            }

            var result = await _dataRepo.GetPagedAsync(entityName, page, pageSize, filters.Count > 0 ? filters : null, orderBy);
            return Ok(DataResponse<object>.FromPagedResult(result, page, pageSize));
        }

        /// <summary>Расширенный запрос с фильтрами в теле запроса</summary>
        [HttpPost("query")]
        public async Task<ActionResult<DataResponse<object>>> Query(string entityName, [FromBody] QueryRequest request)
        {
            var pagedResult = await _dataRepo.GetPagedAsync(
                entityName,
                request.Page,
                request.PageSize,
                request.Filters?.Count > 0 ? request.Filters : null,
                request.OrderBy);

            return Ok(DataResponse<object>.FromPagedResult(pagedResult, request.Page, request.PageSize));
        }

        /// <summary>Получить запись по ID</summary>
        [HttpGet("{id:guid}")]
        public async Task<ActionResult<object>> GetById(string entityName, Guid id)
        {
            var data = await _dataRepo.GetByIdAsync(entityName, id);
            if (data == null)
                return NotFound(new { Message = $"Record {id} not found in {entityName}" });
            return Ok(data);
        }

        /// <summary>Создать новую запись</summary>
        [HttpPost]
        public async Task<ActionResult<InsertResponse>> Create(string entityName, [FromBody] Dictionary<string, object> data)
        {
            _logger.LogInformation("Creating record in {EntityName}", entityName);
            var id = await _dataRepo.InsertAsync(entityName, UnwrapJsonElements(data));

            return CreatedAtAction(nameof(GetById), new { entityName, id }, new InsertResponse
            {
                Id = id,
                Message = "Record created",
                Data = data
            });
        }

        /// <summary>Обновить запись</summary>
        [HttpPut("{id:guid}")]
        public async Task<ActionResult<UpdateResponse>> Update(string entityName, Guid id, [FromBody] Dictionary<string, object> data)
        {
            var rowsAffected = await _dataRepo.UpdateAsync(entityName, id, UnwrapJsonElements(data));
            if (rowsAffected == 0)
                return NotFound(new { Message = $"Record {id} not found in {entityName}" });

            return Ok(new UpdateResponse { RowsAffected = rowsAffected, Message = "Record updated" });
        }

        /// <summary>Удалить запись (мягкое по умолчанию)</summary>
        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> Delete(string entityName, Guid id, [FromQuery] bool hardDelete = false)
        {
            var rowsAffected = await _dataRepo.DeleteAsync(entityName, id, !hardDelete);
            if (rowsAffected == 0)
                return NotFound(new { Message = $"Record {id} not found in {entityName}" });

            var message = hardDelete ? "Record permanently deleted" : "Record soft-deleted";
            return Ok(new { Message = message, Id = id });
        }

        /// <summary>Количество записей</summary>
        [HttpGet("count")]
        public async Task<ActionResult<object>> GetCount(string entityName)
        {
            var count = await _dataRepo.CountAsync(entityName);
            return Ok(new { Count = count });
        }

        /// <summary>Проверить существование записи</summary>
        [HttpGet("{id:guid}/exists")]
        public async Task<ActionResult<object>> Exists(string entityName, Guid id)
        {
            var exists = await _dataRepo.ExistsAsync(entityName, id);
            return Ok(new { Exists = exists });
        }

        /// <summary>Выполнить произвольный SQL (только SELECT)</summary>
        /// <summary>
        /// ASP.NET Core deserialises JSON body as Dictionary&lt;string, object&gt; where every value
        /// is a JsonElement. Dapper cannot bind JsonElement to SQL parameters, so we unwrap
        /// each element to its native .NET type before passing the dictionary to the repository.
        /// </summary>
        private static Dictionary<string, object> UnwrapJsonElements(Dictionary<string, object> data)
        {
            var result = new Dictionary<string, object>(data.Count, StringComparer.OrdinalIgnoreCase);
            foreach (var (key, value) in data)
                result[key] = value is JsonElement el ? UnwrapElement(el) : value;
            return result;
        }

        private static object UnwrapElement(JsonElement el) => el.ValueKind switch
        {
            JsonValueKind.Null      => null,
            JsonValueKind.True      => true,
            JsonValueKind.False     => false,
            JsonValueKind.String    => el.GetString(),
            JsonValueKind.Number    => el.TryGetInt64(out var l) ? (object)l
                                     : el.TryGetDecimal(out var d) ? d
                                     : el.GetDouble(),
            JsonValueKind.Array     => el.GetRawText(),   // store arrays as JSON string
            JsonValueKind.Object    => el.GetRawText(),   // store objects as JSON string
            _                       => el.GetRawText(),
        };

        [HttpPost("raw-query")]
        public async Task<ActionResult<IEnumerable<object>>> RawQuery(string entityName, [FromBody] string sql)
        {
            if (string.IsNullOrWhiteSpace(sql))
                return BadRequest(new { Message = "SQL cannot be empty" });

            var trimmed = sql.TrimStart();
            if (!trimmed.StartsWith("SELECT", StringComparison.OrdinalIgnoreCase))
                return BadRequest(new { Message = "Only SELECT queries are allowed" });

            var results = await _dataRepo.QueryAsync(sql);
            return Ok(results);
        }
    }
}
