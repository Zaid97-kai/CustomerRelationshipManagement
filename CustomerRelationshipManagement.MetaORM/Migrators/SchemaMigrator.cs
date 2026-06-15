using CustomerRelationshipManagement.Core.Entities;
using CustomerRelationshipManagement.Core.Enums;
using CustomerRelationshipManagement.Core.Interfaces;
using CustomerRelationshipManagement.Core.ValueObjects;
using CustomerRelationshipManagement.MetaORM.Builders;
using Dapper;
using System.Data;

namespace CustomerRelationshipManagement.MetaORM.Migrators
{
    public class SchemaMigrator : ISchemaMigrator
    {
        private readonly IDbConnection _connection;
        private readonly IDbDialect _d;
        private readonly SqlQueryBuilder _queryBuilder;
        private readonly MigrationHistoryTracker _historyTracker;
        private readonly AlterTableBuilder _alterBuilder;

        public SchemaMigrator(IDbConnection connection, IDbDialect dialect,
            SqlQueryBuilder queryBuilder, AlterTableBuilder alterBuilder)
        {
            _connection = connection;
            _d = dialect;
            _queryBuilder = queryBuilder;
            _alterBuilder = alterBuilder;
            _historyTracker = new MigrationHistoryTracker(connection, dialect);
        }

        public async Task CreateTableAsync(MetaEntity entity)
        {
            var sql = _queryBuilder.BuildCreateTable(entity);

            if (_connection.State != ConnectionState.Open)
                _connection.Open();

            using var transaction = _connection.BeginTransaction();
            try
            {
                await _connection.ExecuteAsync(sql, transaction: transaction);

                foreach (var index in entity.Indexes)
                {
                    var indexSql = _queryBuilder.BuildCreateIndex(index, entity.TableName);
                    await _connection.ExecuteAsync(indexSql, transaction: transaction);
                }

                await _historyTracker.RecordMigrationAsync(entity, "CREATE", transaction);
                transaction.Commit();
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }

        public async Task DropTableAsync(string tableName)
        {
            await _connection.ExecuteAsync($"DROP TABLE IF EXISTS {_d.T(tableName)}");
        }

        public async Task<EntitySchema> GetCurrentSchemaAsync(string tableName)
        {
            var schema = new EntitySchema
            {
                EntityName = tableName,
                Columns = new Dictionary<string, DbColumnDefinition>()
            };

            // INFORMATION_SCHEMA.COLUMNS works on both SQL Server and PostgreSQL
            var columnsSql = """
            SELECT
                COLUMN_NAME as ColumnName,
                DATA_TYPE as DataType,
                IS_NULLABLE as IsNullable,
                CHARACTER_MAXIMUM_LENGTH as MaxLength,
                NUMERIC_PRECISION as Precision,
                NUMERIC_SCALE as Scale,
                COLUMN_DEFAULT as DefaultValue
            FROM INFORMATION_SCHEMA.COLUMNS
            WHERE TABLE_NAME = @TableName
            """;

            var columns = await _connection.QueryAsync<dynamic>(columnsSql, new { TableName = tableName });

            foreach (var col in columns)
            {
                schema.Columns[col.ColumnName] = new DbColumnDefinition
                {
                    ColumnName = col.ColumnName,
                    SqlType = col.DataType,
                    IsNullable = col.IsNullable == "YES",
                    MaxLength = col.MaxLength,
                    Precision = col.Precision,
                    Scale = col.Scale,
                    DefaultValue = col.DefaultValue
                };
            }

            return schema;
        }

        public async Task<MigrationResult> MigrateAsync(MetaEntity oldEntity, MetaEntity newEntity)
        {
            var result = new MigrationResult { Success = true, Steps = new List<MigrationStep>() };

            if (oldEntity == null)
            {
                await CreateTableAsync(newEntity);
                result.Steps.Add(new MigrationStep
                {
                    Description = $"Created table {newEntity.TableName}",
                    Status = MigrationStepStatus.Executed
                });
                result.NewVersion = 1;
                return result;
            }

            var oldSchema = EntitySchema.FromMetaEntity(oldEntity);
            var newSchema = EntitySchema.FromMetaEntity(newEntity);
            var diff = SchemaComparer.Compare(oldSchema, newSchema);

            using var transaction = _connection.BeginTransaction();
            try
            {
                foreach (var column in diff.AddedColumns)
                {
                    var field = newEntity.Fields.First(f => f.ColumnName == column.ColumnName);
                    var step = new MigrationStep
                    {
                        Description = $"Add column {column.ColumnName}",
                        Sql = _alterBuilder.BuildAddColumn(newEntity.TableName, field)
                    };
                    await _connection.ExecuteAsync(step.Sql, transaction: transaction);
                    step.Status = MigrationStepStatus.Executed;
                    result.Steps.Add(step);
                }

                foreach (var change in diff.ModifiedColumns)
                {
                    var step = new MigrationStep
                    {
                        Description = $"Alter column {change.NewColumn.ColumnName}",
                        IsDestructive = change.MayCauseDataLoss,
                        Sql = _alterBuilder.BuildAlterColumn(newEntity.TableName,
                            newEntity.Fields.First(f => f.ColumnName == change.NewColumn.ColumnName))
                    };
                    await _connection.ExecuteAsync(step.Sql, transaction: transaction);
                    step.Status = MigrationStepStatus.Executed;
                    result.Steps.Add(step);
                }

                foreach (var column in diff.RemovedColumns)
                {
                    var step = new MigrationStep
                    {
                        Description = $"Drop column {column.ColumnName}",
                        IsDestructive = true,
                        Sql = _alterBuilder.BuildDropColumnIfExists(newEntity.TableName, column.ColumnName)
                    };
                    await _connection.ExecuteAsync(step.Sql, transaction: transaction);
                    step.Status = MigrationStepStatus.Executed;
                    result.Steps.Add(step);
                }

                foreach (var indexName in diff.RemovedIndexes)
                {
                    var step = new MigrationStep
                    {
                        Description = $"Drop index {indexName}",
                        Sql = _alterBuilder.BuildDropIndex(newEntity.TableName, indexName)
                    };
                    await _connection.ExecuteAsync(step.Sql, transaction: transaction);
                    step.Status = MigrationStepStatus.Executed;
                    result.Steps.Add(step);
                }

                foreach (var indexName in diff.AddedIndexes)
                {
                    var index = newEntity.Indexes.First(i => i.Name == indexName);
                    var step = new MigrationStep
                    {
                        Description = $"Create index {indexName}",
                        Sql = _alterBuilder.BuildAddIndex(newEntity.TableName, index.Name,
                            index.FieldNames, index.Type == IndexType.Unique)
                    };
                    await _connection.ExecuteAsync(step.Sql, transaction: transaction);
                    step.Status = MigrationStepStatus.Executed;
                    result.Steps.Add(step);
                }

                newEntity.SchemaVersion = oldEntity.SchemaVersion + 1;
                await _historyTracker.RecordMigrationAsync(newEntity, "ALTER", transaction);
                transaction.Commit();
                result.NewVersion = newEntity.SchemaVersion;
            }
            catch (Exception ex)
            {
                transaction.Rollback();
                result.Success = false;
                result.Errors.Add(ex.Message);
            }

            return result;
        }

        public async Task AddForeignKeyAsync(string tableName, string columnName, string referencedTableName)
        {
            var constraintName = $"FK_{tableName}_{columnName}";
            var sql = _alterBuilder.BuildAddForeignKey(tableName, constraintName, columnName, referencedTableName, "Id");
            await _connection.ExecuteAsync(sql);
        }

        public async Task DropForeignKeyIfExistsAsync(string tableName, string columnName)
        {
            await _connection.ExecuteAsync(_d.BuildDropForeignKeyByColumn(tableName, columnName));
        }

        public async Task<MigrationValidation> ValidateMigrationAsync(MetaEntity oldEntity, MetaEntity newEntity)
        {
            var validation = new MigrationValidation();

            if (oldEntity == null) return validation;

            var removedFields = oldEntity.Fields
                .Where(old => !newEntity.Fields.Any(n => n.Name == old.Name))
                .ToList();

            foreach (var field in removedFields)
            {
                try
                {
                    var count = await _connection.ExecuteScalarAsync<int>(
                        $"SELECT COUNT(*) FROM {_d.T(oldEntity.TableName)} WHERE {_d.Q(field.ColumnName)} IS NOT NULL");
                    if (count > 0)
                        validation.AddWarning($"Column '{field.DisplayName ?? field.Name}' has {count} non-null rows and will be dropped!");
                }
                catch (Exception ex)
                {
                    validation.AddWarning($"Could not check column '{field.Name}': {ex.Message}");
                }
            }

            foreach (var newField in newEntity.Fields)
            {
                var oldField = oldEntity.Fields.FirstOrDefault(f => f.Name == newField.Name);
                if (oldField != null && oldField.Type != newField.Type)
                    validation.AddWarning($"Type change on '{newField.DisplayName ?? newField.Name}' from {oldField.Type} to {newField.Type} may cause data loss.");

                if (oldField != null &&
                    oldField.Type == FieldType.String &&
                    newField.Type == FieldType.String &&
                    oldField.MaxLength.HasValue && newField.MaxLength.HasValue &&
                    newField.MaxLength < oldField.MaxLength)
                    validation.AddWarning($"Shrinking '{newField.DisplayName ?? newField.Name}' from {oldField.MaxLength} to {newField.MaxLength} may truncate data.");
            }

            return validation;
        }
    }
}
