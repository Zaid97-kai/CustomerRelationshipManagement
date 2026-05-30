using CustomerRelationshipManagement.Api.Models.Requests;
using CustomerRelationshipManagement.Api.Models.Responses;
using CustomerRelationshipManagement.Core.Interfaces;
using CustomerRelationshipManagement.Core.ValueObjects;
using CustomerRelationshipManagement.MetaORM.Migrators;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace CustomerRelationshipManagement.Api.Controllers
{
    /// <summary>
    /// Управление схемой БД и миграциями
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    [Produces("application/json")]
    public class SchemaController : ControllerBase
    {
        private readonly ISchemaMigrator _migrator;
        private readonly IEntityMetadataRepository _metaRepo;
        private readonly ILogger<SchemaController> _logger;

        public SchemaController(
            ISchemaMigrator migrator,
            IEntityMetadataRepository metaRepo,
            ILogger<SchemaController> logger)
        {
            _migrator = migrator;
            _metaRepo = metaRepo;
            _logger = logger;
        }

        /// <summary>
        /// Применить миграцию для сущности
        /// </summary>
        [HttpPost("migrate")]
        public async Task<ActionResult<MigrationResponse>> Migrate([FromBody] MigrationRequest request)
        {
            var stopwatch = Stopwatch.StartNew();

            _logger.LogInformation("Starting migration for {EntityName}", request.EntityName);

            var entity = await _metaRepo.GetByNameAsync(request.EntityName);
            var oldEntity = await _metaRepo.GetByTableNameAsync(entity.TableName);

            // Валидация миграции
            var validation = await _migrator.ValidateMigrationAsync(oldEntity, entity);

            if (!validation.IsValid && !request.Force)
            {
                return BadRequest(new
                {
                    Message = "Миграция содержит критические изменения",
                    Warnings = validation.Warnings,
                    Errors = validation.Errors
                });
            }

            // Dry run
            if (request.DryRun)
            {
                return Ok(new MigrationResponse
                {
                    Success = true,
                    Message = "Dry run completed",
                    Warnings = validation.Warnings,
                    Duration = stopwatch.Elapsed
                });
            }

            // Выполняем миграцию
            var result = await _migrator.MigrateAsync(oldEntity, entity);

            stopwatch.Stop();

            var response = MigrationResponse.FromResult(result, stopwatch.Elapsed);
            response.Warnings = validation.Warnings;
            response.Message = result.Success ? "Миграция успешно выполнена" : "Ошибка при выполнении миграции";

            if (result.Success)
            {
                _logger.LogInformation("Migration completed for {EntityName} in {Duration}ms",
                    request.EntityName, stopwatch.ElapsedMilliseconds);
            }
            else
            {
                _logger.LogError("Migration failed for {EntityName}: {Errors}",
                    request.EntityName, string.Join(", ", result.Errors));
            }

            return Ok(response);
        }

        /// <summary>
        /// Получить текущую схему таблицы
        /// </summary>
        [HttpGet("schema/{tableName}")]
        public async Task<ActionResult<object>> GetSchema(string tableName)
        {
            var schema = await _migrator.GetCurrentSchemaAsync(tableName);
            return Ok(schema);
        }

        /// <summary>
        /// Сравнить две схемы
        /// </summary>
        [HttpPost("compare")]
        public async Task<ActionResult<SchemaDiff>> CompareSchemas(
            [FromQuery] string entityName,
            [FromQuery] string? withVersion = null)
        {
            var entity = await _metaRepo.GetByNameAsync(entityName);
            var currentSchema = EntitySchema.FromMetaEntity(entity);

            // TODO: Получить старую версию схемы из истории
            // var oldSchema = await _historyTracker.GetSchemaVersion(entityName, withVersion);

            // var diff = SchemaComparer.Compare(oldSchema, currentSchema);

            return Ok(new { Message = "Comparison not implemented yet" });
        }
    }
}
