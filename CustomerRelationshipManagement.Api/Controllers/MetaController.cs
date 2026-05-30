using CustomerRelationshipManagement.Api.Models.Requests;
using CustomerRelationshipManagement.Api.Models.Responses;
using CustomerRelationshipManagement.CodeGenerator.Compilers;
using CustomerRelationshipManagement.Core.Entities;
using CustomerRelationshipManagement.Core.Enums;
using CustomerRelationshipManagement.Core.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace CustomerRelationshipManagement.Api.Controllers
{
    /// <summary>
    /// Управление мета-сущностями (создание, редактирование структуры)
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    [Produces("application/json")]
    public class MetaController : ControllerBase
    {
        private readonly IEntityMetadataRepository _metaRepo;
        private readonly ISchemaMigrator _migrator;
        private readonly RuntimeClassGenerator _codeGenerator;
        private readonly ILogger<MetaController> _logger;

        public MetaController(
            IEntityMetadataRepository metaRepo,
            ISchemaMigrator migrator,
            RuntimeClassGenerator codeGenerator,
            ILogger<MetaController> logger)
        {
            _metaRepo = metaRepo;
            _migrator = migrator;
            _codeGenerator = codeGenerator;
            _logger = logger;
        }

        /// <summary>
        /// Создать новую сущность
        /// </summary>
        [HttpPost]
        public async Task<ActionResult<EntityResponse>> CreateEntity([FromBody] CreateEntityRequest request)
        {
            _logger.LogInformation("Creating entity: {EntityName}", request.Name);

            var entity = MapToEntity(request);

            // Создаем мета-данные
            var created = await _metaRepo.CreateAsync(entity);

            // Создаем таблицу в БД
            await _migrator.CreateTableAsync(created);

            // Генерируем C# класс
            var generatedClass = await _codeGenerator.GenerateClassAsync(created);

            return Ok(MapToResponse(created));
        }

        /// <summary>
        /// Получить все сущности
        /// </summary>
        [HttpGet]
        public async Task<ActionResult<IEnumerable<EntityResponse>>> GetAllEntities([FromQuery] bool includeSystem = false)
        {
            var entities = await _metaRepo.GetAllAsync(includeSystem);
            return Ok(entities.Select(MapToResponse));
        }

        /// <summary>
        /// Получить сущность по имени
        /// </summary>
        [HttpGet("{name}")]
        public async Task<ActionResult<EntityResponse>> GetEntity(string name)
        {
            var entity = await _metaRepo.GetByNameAsync(name);
            return Ok(MapToResponse(entity));
        }

        /// <summary>
        /// Обновить сущность
        /// </summary>
        [HttpPut("{name}")]
        public async Task<ActionResult<EntityResponse>> UpdateEntity(string name, [FromBody] UpdateEntityRequest request)
        {
            var entity = await _metaRepo.GetByNameAsync(name);

            // Обновляем мета-данные
            entity.DisplayName = request.DisplayName ?? entity.DisplayName;
            entity.Description = request.Description ?? entity.Description;
            entity.EnableSoftDelete = request.EnableSoftDelete;
            entity.EnableAudit = request.EnableAudit;

            // Обновляем поля
            if (request.Fields != null)
            {
                UpdateFields(entity, request.Fields);
            }

            var updated = await _metaRepo.UpdateAsync(entity);

            // Обновляем C# класс
            await _codeGenerator.UpdateClassAsync(updated);

            return Ok(MapToResponse(updated));
        }

        /// <summary>
        /// Удалить сущность
        /// </summary>
        [HttpDelete("{name}")]
        public async Task<IActionResult> DeleteEntity(string name)
        {
            var entity = await _metaRepo.GetByNameAsync(name);

            // Удаляем таблицу
            await _migrator.DropTableAsync(entity.TableName);

            // Удаляем мета-данные
            await _metaRepo.DeleteAsync(entity.Id);

            // Удаляем сгенерированный класс из кеша
            _codeGenerator.RemoveClass(entity.Id);

            _logger.LogInformation("Entity deleted: {EntityName}", name);

            return NoContent();
        }

        private MetaEntity MapToEntity(CreateEntityRequest request)
        {
            var entity = new MetaEntity
            {
                Name = request.Name,
                TableName = request.TableName,
                DisplayName = request.DisplayName ?? request.Name,
                Description = request.Description,
                EnableSoftDelete = request.EnableSoftDelete,
                EnableAudit = request.EnableAudit,
                Fields = request.Fields.Select((f, index) => new MetaField
                {
                    Name = f.Name,
                    ColumnName = f.ColumnName,
                    Type = f.Type,
                    IsPrimaryKey = f.IsPrimaryKey,
                    IsForeignKey = f.IsForeignKey,
                    ReferenceEntityName = f.ReferenceEntityName,
                    IsNullable = f.IsNullable,
                    MaxLength = f.Type == FieldType.String ? f.MaxLength : null,
                    DefaultValue = f.DefaultValue,
                    Precision = f.Precision,
                    Scale = f.Scale,
                    IsUnique = f.IsUnique,
                    IsIndexed = f.IsIndexed,
                    DisplayName = f.DisplayName ?? f.Name,
                    DisplayOrder = f.DisplayOrder != 0 ? f.DisplayOrder : index,
                    ValidationRegex = f.ValidationRegex,
                    AllowedValues = f.AllowedValues
                }).ToList()
            };

            // Добавляем Id поле если нет PrimaryKey
            if (!entity.Fields.Any(f => f.IsPrimaryKey))
            {
                entity.Fields.Insert(0, new MetaField
                {
                    Name = "Id",
                    ColumnName = "id",
                    Type = FieldType.Guid,
                    IsPrimaryKey = true,
                    IsNullable = false,
                    DisplayName = "ID",
                    DisplayOrder = -1
                });
            }

            return entity;
        }

        private void UpdateFields(MetaEntity entity, List<UpdateFieldRequest> fieldRequests)
        {
            foreach (var fieldReq in fieldRequests)
            {
                var existingField = entity.Fields.FirstOrDefault(f => f.Id == fieldReq.Id);
                if (existingField != null)
                {
                    if (!string.IsNullOrEmpty(fieldReq.Name))
                        existingField.Name = fieldReq.Name;
                    if (!string.IsNullOrEmpty(fieldReq.ColumnName))
                        existingField.ColumnName = fieldReq.ColumnName;
                    if (fieldReq.Type.HasValue)
                        existingField.Type = fieldReq.Type.Value;
                    if (fieldReq.IsNullable.HasValue)
                        existingField.IsNullable = fieldReq.IsNullable.Value;
                    if (fieldReq.MaxLength.HasValue)
                        existingField.MaxLength = fieldReq.MaxLength;
                    if (fieldReq.DefaultValue != null)
                        existingField.DefaultValue = fieldReq.DefaultValue;
                    if (fieldReq.IsUnique.HasValue)
                        existingField.IsUnique = fieldReq.IsUnique.Value;
                    if (fieldReq.IsIndexed.HasValue)
                        existingField.IsIndexed = fieldReq.IsIndexed.Value;
                    if (!string.IsNullOrEmpty(fieldReq.DisplayName))
                        existingField.DisplayName = fieldReq.DisplayName;
                    if (fieldReq.DisplayOrder.HasValue)
                        existingField.DisplayOrder = fieldReq.DisplayOrder.Value;
                }
            }
        }

        private EntityResponse MapToResponse(MetaEntity entity)
        {
            return new EntityResponse
            {
                Id = entity.Id,
                Name = entity.Name,
                TableName = entity.TableName,
                DisplayName = entity.DisplayName,
                Description = entity.Description,
                SchemaVersion = entity.SchemaVersion,
                EnableSoftDelete = entity.EnableSoftDelete,
                EnableAudit = entity.EnableAudit,
                CreatedAt = entity.CreatedAt,
                UpdatedAt = entity.UpdatedAt,
                Fields = entity.Fields.Select(f => new FieldResponse
                {
                    Id = f.Id,
                    Name = f.Name,
                    ColumnName = f.ColumnName,
                    Type = f.Type,
                    IsPrimaryKey = f.IsPrimaryKey,
                    IsForeignKey = f.IsForeignKey,
                    ReferenceEntityName = f.ReferenceEntityName,
                    IsNullable = f.IsNullable,
                    MaxLength = f.MaxLength,
                    DefaultValue = f.DefaultValue,
                    IsUnique = f.IsUnique,
                    IsIndexed = f.IsIndexed,
                    DisplayName = f.DisplayName,
                    DisplayOrder = f.DisplayOrder
                }).ToList(),
                Indexes = entity.Indexes.Select(i => new IndexResponse
                {
                    Id = i.Id,
                    Name = i.Name,
                    Fields = i.FieldNames,
                    Type = i.Type.ToString()
                }).ToList()
            };
        }
    }
}
