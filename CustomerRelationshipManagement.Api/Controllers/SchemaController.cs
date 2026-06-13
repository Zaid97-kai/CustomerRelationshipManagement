using CustomerRelationshipManagement.Api.Models.Requests;
using CustomerRelationshipManagement.Api.Models.Responses;
using CustomerRelationshipManagement.Core.Interfaces;
using CustomerRelationshipManagement.Core.ValueObjects;
using CustomerRelationshipManagement.MetaORM.Migrators;
using Dapper;
using Microsoft.AspNetCore.Mvc;
using System.Data;
using System.Diagnostics;

namespace CustomerRelationshipManagement.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Produces("application/json")]
    public class SchemaController : ControllerBase
    {
        private readonly ISchemaMigrator _migrator;
        private readonly IEntityMetadataRepository _metaRepo;
        private readonly IDbConnection _connection;
        private readonly ILogger<SchemaController> _logger;

        public SchemaController(
            ISchemaMigrator migrator,
            IEntityMetadataRepository metaRepo,
            IDbConnection connection,
            ILogger<SchemaController> logger)
        {
            _migrator = migrator;
            _metaRepo = metaRepo;
            _connection = connection;
            _logger = logger;
        }

        /// <summary>Применить миграцию для сущности</summary>
        [HttpPost("migrate")]
        public async Task<ActionResult<MigrationResponse>> Migrate([FromBody] MigrationRequest request)
        {
            var stopwatch = Stopwatch.StartNew();
            _logger.LogInformation("Starting migration for {EntityName}", request.EntityName);

            var entity = await _metaRepo.GetByNameAsync(request.EntityName);
            var oldEntity = await _metaRepo.GetByTableNameAsync(entity.TableName);

            var validation = await _migrator.ValidateMigrationAsync(oldEntity, entity);

            if (!validation.IsValid && !request.Force)
            {
                return BadRequest(new
                {
                    Message = "Migration has critical issues",
                    Warnings = validation.Warnings,
                    Errors = validation.Errors
                });
            }

            if (request.DryRun)
            {
                stopwatch.Stop();
                return Ok(new MigrationResponse
                {
                    Success = true,
                    Message = "Dry run completed — no changes applied",
                    Warnings = validation.Warnings,
                    Duration = stopwatch.Elapsed
                });
            }

            var result = await _migrator.MigrateAsync(oldEntity, entity);
            stopwatch.Stop();

            var response = MigrationResponse.FromResult(result, stopwatch.Elapsed);
            response.Warnings = validation.Warnings;
            response.Message = result.Success ? "Migration completed successfully" : "Migration failed";

            return Ok(response);
        }

        /// <summary>Получить текущую схему таблицы из базы данных</summary>
        [HttpGet("schema/{tableName}")]
        public async Task<ActionResult<EntitySchema>> GetSchema(string tableName)
        {
            var schema = await _migrator.GetCurrentSchemaAsync(tableName);
            return Ok(schema);
        }

        /// <summary>Сравнить мета-схему с реальной схемой таблицы</summary>
        [HttpGet("compare/{entityName}")]
        public async Task<ActionResult<object>> CompareSchemas(string entityName)
        {
            var entity = await _metaRepo.GetByNameAsync(entityName);
            var metaSchema = EntitySchema.FromMetaEntity(entity);
            var dbSchema = await _migrator.GetCurrentSchemaAsync(entity.TableName);

            var diff = SchemaComparer.Compare(dbSchema, metaSchema);

            return Ok(new SchemaDiffResponse
            {
                EntityName = entityName,
                TableName = entity.TableName,
                MetaVersion = entity.SchemaVersion,
                HasDifferences = diff.HasChanges,
                TotalChanges = diff.TotalChanges,
                AddedColumns = diff.AddedColumns.Select(c => c.ColumnName),
                RemovedColumns = diff.RemovedColumns.Select(c => c.ColumnName),
                ModifiedColumns = diff.ModifiedColumns.Select(c => c.ToString()),
                AddedIndexes = diff.AddedIndexes,
                RemovedIndexes = diff.RemovedIndexes
            });
        }

        /// <summary>История миграций</summary>
        [HttpGet("history")]
        public async Task<ActionResult<IEnumerable<object>>> GetHistory([FromQuery] string? entityName = null)
        {
            var sql = "SELECT * FROM [dbo].[__SchemaMigrations]";
            if (!string.IsNullOrEmpty(entityName))
                sql += " WHERE EntityName = @EntityName ORDER BY AppliedAt DESC";
            else
                sql += " ORDER BY AppliedAt DESC";

            var results = await _connection.QueryAsync(sql,
                string.IsNullOrEmpty(entityName) ? null : (object)new { EntityName = entityName });

            return Ok(results);
        }

        /// <summary>Проверить соединение с базой данных</summary>
        [HttpGet("health")]
        public async Task<ActionResult<object>> HealthCheck()
        {
            try
            {
                var version = await _connection.ExecuteScalarAsync<string>("SELECT @@VERSION");
                return Ok(new
                {
                    Status = "healthy",
                    DatabaseVersion = version?.Split('\n')[0]?.Trim()
                });
            }
            catch (Exception ex)
            {
                return StatusCode(503, new { Status = "unhealthy", Error = ex.Message });
            }
        }
    }
}
