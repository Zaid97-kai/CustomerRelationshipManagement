using CustomerRelationshipManagement.Core.Entities;
using CustomerRelationshipManagement.Core.Interfaces;
using System.Data;
using Dapper;

namespace CustomerRelationshipManagement.MetaORM.Migrators
{
    public class MigrationHistoryTracker
    {
        private readonly IDbConnection _connection;
        private readonly IDbDialect _d;
        private const string HISTORY_TABLE = "__SchemaMigrations";

        public MigrationHistoryTracker(IDbConnection connection, IDbDialect dialect)
        {
            _connection = connection;
            _d = dialect;
            EnsureHistoryTableExists().GetAwaiter().GetResult();
        }

        private async Task EnsureHistoryTableExists()
        {
            var sql = _d.BuildCreateTableIfNotExists(HISTORY_TABLE, new[]
            {
                $"{_d.Q("Id")} {_d.SerialPrimaryKey}",
                $"{_d.Q("EntityName")} {_d.GetStringType(200)} NOT NULL",
                $"{_d.Q("EntityId")} {_d.GuidType} NOT NULL",
                $"{_d.Q("Version")} {_d.IntType} NOT NULL",
                $"{_d.Q("MigrationType")} {_d.GetStringType(50)} NOT NULL",
                $"{_d.Q("Script")} {_d.TextType} NULL",
                $"{_d.Q("AppliedAt")} {_d.DateTimeType} NOT NULL DEFAULT {_d.UtcNowExpression}",
                $"{_d.Q("AppliedBy")} {_d.GetStringType(200)} NULL",
            });

            await _connection.ExecuteAsync(sql);
        }

        public async Task RecordMigrationAsync(MetaEntity entity, string migrationType, IDbTransaction transaction = null)
        {
            var sql = $"""
            INSERT INTO {_d.T(HISTORY_TABLE)}
            ({_d.Q("EntityName")}, {_d.Q("EntityId")}, {_d.Q("Version")}, {_d.Q("MigrationType")}, {_d.Q("AppliedAt")})
            VALUES (@EntityName, @EntityId, @Version, @MigrationType, {_d.UtcNowExpression})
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
            var sql = $"SELECT * FROM {_d.T(HISTORY_TABLE)}";
            if (!string.IsNullOrEmpty(entityName))
            {
                sql += $" WHERE {_d.Q("EntityName")} = @EntityName ORDER BY {_d.Q("AppliedAt")} DESC";
                return await _connection.QueryAsync(sql, new { EntityName = entityName });
            }
            return await _connection.QueryAsync(sql + $" ORDER BY {_d.Q("AppliedAt")} DESC");
        }
    }
}
