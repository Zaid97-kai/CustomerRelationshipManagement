using CustomerRelationshipManagement.Api.Models.Responses;
using CustomerRelationshipManagement.Core.Enums;
using CustomerRelationshipManagement.Core.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace CustomerRelationshipManagement.Api.Controllers
{
    /// <summary>
    /// CRUD операции с данными
    /// </summary>
    [ApiController]
    [Route("api/data/{entityName}")]
    [Produces("application/json")]
    public class DataController : ControllerBase
    {
        private readonly IDynamicRepository _dataRepo;
        private readonly IEntityMetadataRepository _metaRepo;
        private readonly ILogger<DataController> _logger;

        public DataController(
            IDynamicRepository dataRepo,
            IEntityMetadataRepository metaRepo,
            ILogger<DataController> logger)
        {
            _dataRepo = dataRepo;
            _metaRepo = metaRepo;
            _logger = logger;
        }

        /// <summary>
        /// Получить список записей с пагинацией
        /// </summary>
        [HttpGet]
        public async Task<ActionResult<DataResponse<object>>> GetAll(
            string entityName,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            [FromQuery] string orderBy = null,
            [FromQuery] string search = null)
        {
            var entity = await _metaRepo.GetByNameAsync(entityName);

            var filters = new Dictionary<string, object>();

            // Поиск по тексту
            if (!string.IsNullOrEmpty(search))
            {
                var stringFields = entity.Fields.Where(f => f.Type == FieldType.String).ToList();
                foreach (var field in stringFields)
                {
                    filters[$"{field.ColumnName} LIKE"] = $"%{search}%";
                }
            }

            var pagedResult = await _dataRepo.GetPagedAsync(entityName, page, pageSize, filters, orderBy);

            return Ok(DataResponse<object>.FromPagedResult(pagedResult, page, pageSize));
        }

        /// <summary>
        /// Получить запись по ID
        /// </summary>
        [HttpGet("{id}")]
        public async Task<ActionResult<object>> GetById(string entityName, Guid id)
        {
            var data = await _dataRepo.GetByIdAsync(entityName, id);

            if (data == null)
                return NotFound($"Запись с ID {id} не найдена");

            return Ok(data);
        }

        /// <summary>
        /// Создать новую запись
        /// </summary>
        [HttpPost]
        public async Task<ActionResult<InsertResponse>> Create(string entityName, [FromBody] Dictionary<string, object> data)
        {
            _logger.LogInformation("Creating record in {EntityName}", entityName);

            var id = await _dataRepo.InsertAsync(entityName, data);

            var response = new InsertResponse
            {
                Id = id,
                Message = "Запись успешно создана",
                Data = data
            };

            return CreatedAtAction(nameof(GetById), new { entityName, id }, response);
        }

        /// <summary>
        /// Обновить запись
        /// </summary>
        [HttpPut("{id}")]
        public async Task<ActionResult<UpdateResponse>> Update(
            string entityName,
            Guid id,
            [FromBody] Dictionary<string, object> data)
        {
            var rowsAffected = await _dataRepo.UpdateAsync(entityName, id, data);

            if (rowsAffected == 0)
                return NotFound($"Запись с ID {id} не найдена");

            return Ok(new UpdateResponse
            {
                RowsAffected = rowsAffected,
                Message = "Запись успешно обновлена"
            });
        }

        /// <summary>
        /// Удалить запись (мягкое удаление)
        /// </summary>
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(string entityName, Guid id, [FromQuery] bool hardDelete = false)
        {
            var rowsAffected = await _dataRepo.DeleteAsync(entityName, id, !hardDelete);

            if (rowsAffected == 0)
                return NotFound($"Запись с ID {id} не найдена");

            var message = hardDelete ? "Запись полностью удалена" : "Запись перемещена в корзину";

            return Ok(new { Message = message, Id = id });
        }

        /// <summary>
        /// Получить количество записей
        /// </summary>
        [HttpGet("count")]
        public async Task<ActionResult<int>> GetCount(string entityName)
        {
            var count = await _dataRepo.CountAsync(entityName);
            return Ok(new { Count = count });
        }

        /// <summary>
        /// Проверить существование записи
        /// </summary>
        [HttpGet("{id}/exists")]
        public async Task<ActionResult<bool>> Exists(string entityName, Guid id)
        {
            var exists = await _dataRepo.ExistsAsync(entityName, id);
            return Ok(new { Exists = exists });
        }
    }
}
