using CustomerRelationshipManagement.Api.Models.Requests;
using CustomerRelationshipManagement.Api.Models.Responses;
using CustomerRelationshipManagement.CodeGenerator.Compilers;
using CustomerRelationshipManagement.Core.Entities;
using CustomerRelationshipManagement.Core.Enums;
using CustomerRelationshipManagement.Core.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace CustomerRelationshipManagement.Api.Controllers
{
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

        /// <summary>Создать новую сущность</summary>
        [HttpPost]
        public async Task<ActionResult<EntityResponse>> CreateEntity([FromBody] CreateEntityRequest request)
        {
            _logger.LogInformation("Creating entity: {EntityName}", request.Name);

            var entity = MapToEntity(request);
            var created = await _metaRepo.CreateAsync(entity);
            await _migrator.CreateTableAsync(created);
            await _codeGenerator.GenerateClassAsync(created);

            return CreatedAtAction(nameof(GetEntity), new { name = created.Name }, MapToResponse(created));
        }

        /// <summary>Получить все сущности</summary>
        [HttpGet]
        public async Task<ActionResult<IEnumerable<EntityResponse>>> GetAllEntities([FromQuery] bool includeSystem = false)
        {
            var entities = await _metaRepo.GetAllAsync(includeSystem);
            return Ok(entities.Select(MapToResponse));
        }

        /// <summary>Получить сущность по имени</summary>
        [HttpGet("{name}")]
        public async Task<ActionResult<EntityResponse>> GetEntity(string name)
        {
            var entity = await _metaRepo.GetByNameAsync(name);
            return Ok(MapToResponse(entity));
        }

        /// <summary>Обновить мета-данные и схему сущности (ALTER TABLE)</summary>
        [HttpPut("{name}")]
        public async Task<ActionResult<EntityResponse>> UpdateEntity(string name, [FromBody] UpdateEntityRequest request)
        {
            var entity = await _metaRepo.GetByNameAsync(name);
            var oldEntity = entity.Clone();

            entity.DisplayName = request.DisplayName ?? entity.DisplayName;
            entity.Description = request.Description ?? entity.Description;
            entity.EnableSoftDelete = request.EnableSoftDelete;
            entity.EnableAudit = request.EnableAudit;

            if (request.Fields != null)
                UpdateFields(entity, request.Fields);

            var updated = await _metaRepo.UpdateAsync(entity);

            // Migrate DB schema
            var migrationResult = await _migrator.MigrateAsync(oldEntity, updated);
            if (!migrationResult.Success)
            {
                _logger.LogError("Schema migration failed for {EntityName}: {Errors}",
                    name, string.Join(", ", migrationResult.Errors));
                return BadRequest(new { Message = "Schema migration failed", Errors = migrationResult.Errors });
            }

            await _codeGenerator.UpdateClassAsync(updated);

            return Ok(MapToResponse(updated));
        }

        /// <summary>Удалить сущность и её таблицу</summary>
        [HttpDelete("{name}")]
        public async Task<IActionResult> DeleteEntity(string name)
        {
            var entity = await _metaRepo.GetByNameAsync(name);

            await _migrator.DropTableAsync(entity.TableName);
            await _metaRepo.DeleteAsync(entity.Id);
            _codeGenerator.RemoveClass(entity.Id);

            _logger.LogInformation("Entity deleted: {EntityName}", name);
            return NoContent();
        }

        /// <summary>Добавить поле к сущности</summary>
        [HttpPost("{name}/fields")]
        public async Task<ActionResult<FieldResponse>> AddField(string name, [FromBody] CreateFieldRequest request)
        {
            var entity = await _metaRepo.GetByNameAsync(name);

            var field = new MetaField
            {
                Id = Guid.NewGuid(),
                EntityId = entity.Id,
                Name = request.Name,
                ColumnName = string.IsNullOrEmpty(request.ColumnName)
                    ? ToSnakeCase(request.Name)
                    : request.ColumnName,
                Type = request.Type,
                IsNullable = request.IsNullable,
                MaxLength = request.Type == FieldType.String ? request.MaxLength : null,
                DefaultValue = request.DefaultValue,
                Precision = request.Precision,
                Scale = request.Scale,
                IsUnique = request.IsUnique,
                IsIndexed = request.IsIndexed,
                DisplayName = request.DisplayName ?? request.Name,
                DisplayOrder = request.DisplayOrder,
                ValidationRegex = request.ValidationRegex,
                AllowedValues = request.AllowedValues
            };

            await _metaRepo.AddFieldAsync(entity.Id, field);

            // Add column to actual DB table
            var addColumnSql = $"ALTER TABLE [dbo].[{entity.TableName}] ADD [{field.ColumnName}] {GetSqlType(field)} {(field.IsNullable ? "NULL" : "NOT NULL")}";
            // Re-fetch entity, regenerate class
            var updatedEntity = await _metaRepo.GetByNameAsync(name);
            await _codeGenerator.UpdateClassAsync(updatedEntity);

            return Ok(new FieldResponse
            {
                Id = field.Id,
                Name = field.Name,
                ColumnName = field.ColumnName,
                Type = field.Type,
                IsNullable = field.IsNullable,
                MaxLength = field.MaxLength,
                DefaultValue = field.DefaultValue,
                IsUnique = field.IsUnique,
                IsIndexed = field.IsIndexed,
                DisplayName = field.DisplayName,
                DisplayOrder = field.DisplayOrder
            });
        }

        /// <summary>Удалить поле сущности</summary>
        [HttpDelete("{name}/fields/{fieldId}")]
        public async Task<IActionResult> RemoveField(string name, Guid fieldId)
        {
            var entity = await _metaRepo.GetByNameAsync(name);
            var field = entity.Fields.FirstOrDefault(f => f.Id == fieldId);

            if (field == null)
                return NotFound($"Field {fieldId} not found on entity {name}");

            if (field.IsPrimaryKey)
                return BadRequest("Cannot remove primary key field");

            await _metaRepo.RemoveFieldAsync(fieldId);

            // Drop column from table
            var updatedEntity = await _metaRepo.GetByNameAsync(name);
            await _codeGenerator.UpdateClassAsync(updatedEntity);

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
                    ColumnName = string.IsNullOrEmpty(f.ColumnName) ? ToSnakeCase(f.Name) : f.ColumnName,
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

            if (!entity.Fields.Any(f => f.IsPrimaryKey))
            {
                entity.Fields.Insert(0, new MetaField
                {
                    Name = "Id",
                    ColumnName = "Id",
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
                var existing = entity.Fields.FirstOrDefault(f => f.Id == fieldReq.Id);
                if (existing == null) continue;

                if (!string.IsNullOrEmpty(fieldReq.Name)) existing.Name = fieldReq.Name;
                if (!string.IsNullOrEmpty(fieldReq.ColumnName)) existing.ColumnName = fieldReq.ColumnName;
                if (fieldReq.Type.HasValue) existing.Type = fieldReq.Type.Value;
                if (fieldReq.IsNullable.HasValue) existing.IsNullable = fieldReq.IsNullable.Value;
                if (fieldReq.MaxLength.HasValue) existing.MaxLength = fieldReq.MaxLength;
                if (fieldReq.DefaultValue != null) existing.DefaultValue = fieldReq.DefaultValue;
                if (fieldReq.IsUnique.HasValue) existing.IsUnique = fieldReq.IsUnique.Value;
                if (fieldReq.IsIndexed.HasValue) existing.IsIndexed = fieldReq.IsIndexed.Value;
                if (!string.IsNullOrEmpty(fieldReq.DisplayName)) existing.DisplayName = fieldReq.DisplayName;
                if (fieldReq.DisplayOrder.HasValue) existing.DisplayOrder = fieldReq.DisplayOrder.Value;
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

        private static string ToSnakeCase(string name)
        {
            if (string.IsNullOrEmpty(name)) return name;
            var result = new System.Text.StringBuilder();
            for (int i = 0; i < name.Length; i++)
            {
                if (char.IsUpper(name[i]) && i > 0)
                    result.Append('_');
                result.Append(char.ToLower(name[i]));
            }
            return result.ToString();
        }

        private static string GetSqlType(MetaField field)
        {
            return field.Type switch
            {
                FieldType.String => field.MaxLength.HasValue ? $"NVARCHAR({field.MaxLength})" : "NVARCHAR(MAX)",
                FieldType.Int => "INT",
                FieldType.Long => "BIGINT",
                FieldType.Decimal => $"DECIMAL({field.Precision ?? 18}, {field.Scale ?? 2})",
                FieldType.Bool => "BIT",
                FieldType.DateTime => "DATETIME2",
                FieldType.Date => "DATE",
                FieldType.Time => "TIME",
                FieldType.Guid => "UNIQUEIDENTIFIER",
                FieldType.Json => "NVARCHAR(MAX)",
                FieldType.Money => "DECIMAL(19,4)",
                _ => "NVARCHAR(MAX)"
            };
        }
    }
}
