using CustomerRelationshipManagement.Core.Entities;
using System.Data;
using Dapper;

namespace CustomerRelationshipManagement.MetaORM.Migrators
{
    /// <summary>
    /// Отслеживает историю миграций
    /// </summary>
    public class MigrationHistoryTracker
    {
        private readonly IDbConnection _connection;
        private const string HISTORY_TABLE = "__SchemaMigrations";

        public MigrationHistoryTracker(IDbConnection connection)
        {
            _connection = connection;
            EnsureHistoryTableExists().GetAwaiter().GetResult();
        }

        private async Task EnsureHistoryTableExists()
        {
            var sql = $"""
            IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='{HISTORY_TABLE}' and xtype='U')
            BEGIN
                CREATE TABLE [dbo].[{HISTORY_TABLE}] (
                    [Id] INT IDENTITY(1,1) PRIMARY KEY,
                    [EntityName] NVARCHAR(200) NOT NULL,
                    [EntityId] UNIQUEIDENTIFIER NOT NULL,
                    [Version] INT NOT NULL,
                    [MigrationType] NVARCHAR(50) NOT NULL,
                    [Script] NVARCHAR(MAX) NULL,
                    [AppliedAt] DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
                    [AppliedBy] NVARCHAR(200) NULL
                )
            END
            """;

            await _connection.ExecuteAsync(sql);
        }

        public async Task RecordMigrationAsync(MetaEntity entity, string migrationType, IDbTransaction transaction = null)
        {
            var sql = $"""
            INSERT INTO [dbo].[{HISTORY_TABLE}] 
            (EntityName, EntityId, Version, MigrationType, AppliedAt)
            VALUES (@EntityName, @EntityId, @Version, @MigrationType, GETUTCDATE())
            """;

            await _connection.ExecuteAsync(sql, new
            {
                EntityName = entity.Name,
                EntityId = entity.Id,
                Version = entity.SchemaVersion,
                MigrationType = migrationType
            }, transaction: transaction);
        }

        public async Task<IEnumerable<dynamic>> GetHistoryAsync(string entityName = null)
        {
            var sql = $"SELECT * FROM [dbo].[{HISTORY_TABLE}]";
            if (!string.IsNullOrEmpty(entityName))
            {
                sql += " WHERE EntityName = @EntityName ORDER BY AppliedAt DESC";
                return await _connection.QueryAsync(sql, new { EntityName = entityName });
            }

            return await _connection.QueryAsync(sql + " ORDER BY AppliedAt DESC");
        }
    }
}
