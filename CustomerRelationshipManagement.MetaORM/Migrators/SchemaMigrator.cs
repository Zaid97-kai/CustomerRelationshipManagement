using CustomerRelationshipManagement.Core.Entities;
using CustomerRelationshipManagement.Core.Enums;
using CustomerRelationshipManagement.Core.Interfaces;
using CustomerRelationshipManagement.Core.ValueObjects;
using CustomerRelationshipManagement.MetaORM.Builders;
using Dapper;
using System.Data;

namespace CustomerRelationshipManagement.MetaORM.Migrators
{
    /// <summary>
    /// Реализация мигратора схемы базы данных
    /// </summary>
    public class SchemaMigrator : ISchemaMigrator
    {
        private readonly IDbConnection _connection;
        private readonly SqlQueryBuilder _queryBuilder;
        private readonly MigrationHistoryTracker _historyTracker;
        private readonly AlterTableBuilder _alterBuilder;

        public SchemaMigrator(IDbConnection connection, string defaultSchema = "dbo")
        {
            _connection = connection;
            _queryBuilder = new SqlQueryBuilder(defaultSchema);
            _historyTracker = new MigrationHistoryTracker(connection);
            _alterBuilder = new AlterTableBuilder(defaultSchema);
        }

        public async Task CreateTableAsync(MetaEntity entity)
        {
            var sql = _queryBuilder.BuildCreateTable(entity);

            // Убеждаемся, что подключение открыто
            if (_connection.State != ConnectionState.Open)
            {
                _connection.Open();
            }

            using var transaction = _connection.BeginTransaction();
            try
            {
                await _connection.ExecuteAsync(sql, transaction: transaction);

                // Создаем индексы
                foreach (var index in entity.Indexes)
                {
                    var indexSql = _queryBuilder.BuildCreateIndex(index, entity.TableName);
                    await _connection.ExecuteAsync(indexSql, transaction: transaction);
                }

                // Записываем в историю миграций
                await _historyTracker.RecordMigrationAsync(entity, "CREATE", transaction);

                transaction.Commit();
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
            finally
            {
                // Не закрываем подключение здесь, оно должно жить дальше
                // _connection.Close();
            }
        }

        public async Task DropTableAsync(string tableName)
        {
            var sql = $"DROP TABLE IF EXISTS [dbo].[{tableName}]";
            await _connection.ExecuteAsync(sql);
        }

        public async Task<EntitySchema> GetCurrentSchemaAsync(string tableName)
        {
            var schema = new EntitySchema
            {
                EntityName = tableName,
                Columns = new Dictionary<string, DbColumnDefinition>()
            };

            // Получаем информацию о колонках из INFORMATION_SCHEMA
            var columnsSql = @"
            SELECT 
                COLUMN_NAME as ColumnName,
                DATA_TYPE as DataType,
                IS_NULLABLE as IsNullable,
                CHARACTER_MAXIMUM_LENGTH as MaxLength,
                NUMERIC_PRECISION as Precision,
                NUMERIC_SCALE as Scale,
                COLUMN_DEFAULT as DefaultValue
            FROM INFORMATION_SCHEMA.COLUMNS
            WHERE TABLE_NAME = @TableName";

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

            // Если таблица не существует - создаем
            if (oldEntity == null)
            {
                await CreateTableAsync(newEntity);
                result.Steps.Add(new MigrationStep
                {
                    Description = $"Создана таблица {newEntity.TableName}",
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
                // Добавляем новые колонки
                foreach (var column in diff.AddedColumns)
                {
                    var field = newEntity.Fields.First(f => f.ColumnName == column.ColumnName);
                    var step = new MigrationStep
                    {
                        Description = $"Добавление колонки {column.ColumnName}",
                        Sql = _alterBuilder.BuildAddColumn(newEntity.TableName, field)
                    };

                    await _connection.ExecuteAsync(step.Sql, transaction: transaction);
                    step.Status = MigrationStepStatus.Executed;
                    result.Steps.Add(step);
                }

                // Изменяем колонки
                foreach (var change in diff.ModifiedColumns)
                {
                    var step = new MigrationStep
                    {
                        Description = $"Изменение колонки {change.NewColumn.ColumnName}",
                        IsDestructive = change.MayCauseDataLoss
                    };

                    // Если изменение деструктивное, нужно быть осторожным
                    if (change.MayCauseDataLoss)
                    {
                        step.Sql = _alterBuilder.BuildAlterColumn(newEntity.TableName,
                            newEntity.Fields.First(f => f.ColumnName == change.NewColumn.ColumnName));
                    }
                    else
                    {
                        step.Sql = _alterBuilder.BuildAlterColumn(newEntity.TableName,
                            newEntity.Fields.First(f => f.ColumnName == change.NewColumn.ColumnName));
                    }

                    await _connection.ExecuteAsync(step.Sql, transaction: transaction);
                    step.Status = MigrationStepStatus.Executed;
                    result.Steps.Add(step);
                }

                // Удаляем колонки
                foreach (var column in diff.RemovedColumns)
                {
                    var step = new MigrationStep
                    {
                        Description = $"Удаление колонки {column.ColumnName}",
                        IsDestructive = true,
                        Sql = _alterBuilder.BuildDropColumnIfExists(newEntity.TableName, column.ColumnName)
                    };

                    await _connection.ExecuteAsync(step.Sql, transaction: transaction);
                    step.Status = MigrationStepStatus.Executed;
                    result.Steps.Add(step);
                }

                // Обновляем индексы
                foreach (var indexName in diff.RemovedIndexes)
                {
                    var step = new MigrationStep
                    {
                        Description = $"Удаление индекса {indexName}",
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
                        Description = $"Создание индекса {indexName}",
                        Sql = _alterBuilder.BuildAddIndex(newEntity.TableName, index.Name, index.FieldNames, index.Type == IndexType.Unique)
                    };

                    await _connection.ExecuteAsync(step.Sql, transaction: transaction);
                    step.Status = MigrationStepStatus.Executed;
                    result.Steps.Add(step);
                }

                // Обновляем версию схемы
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
            // Lookup the FK constraint name by table + column rather than relying on naming convention,
            // in case the constraint was created with a different name.
            var sql = $"""
            DECLARE @cn NVARCHAR(200)
            SELECT TOP 1 @cn = fk.name
            FROM sys.foreign_keys fk
            INNER JOIN sys.foreign_key_columns fkc ON fk.object_id = fkc.constraint_object_id
            INNER JOIN sys.columns c ON fkc.parent_object_id = c.object_id AND fkc.parent_column_id = c.column_id
            WHERE OBJECT_NAME(fk.parent_object_id) = '{tableName}' AND c.name = '{columnName}'
            IF @cn IS NOT NULL
                EXEC('ALTER TABLE [dbo].[{tableName}] DROP CONSTRAINT [' + @cn + ']')
            """;
            await _connection.ExecuteAsync(sql);
        }

        public async Task<MigrationValidation> ValidateMigrationAsync(MetaEntity oldEntity, MetaEntity newEntity)
        {
            var validation = new MigrationValidation();

            if (oldEntity == null)
            {
                return validation; // Новая сущность - всегда валидна
            }

            // Проверка на удаление полей с данными
            var removedFields = oldEntity.Fields
                .Where(old => !newEntity.Fields.Any(newF => newF.Name == old.Name))
                .ToList();

            foreach (var field in removedFields)
            {
                try
                {
                    // Проверяем, есть ли данные в этой колонке
                    var checkSql = $"""
                    SELECT COUNT(*) FROM [dbo].[{oldEntity.TableName}] 
                    WHERE [{field.ColumnName}] IS NOT NULL
                    """;

                    var count = await _connection.ExecuteScalarAsync<int>(checkSql);
                    if (count > 0)
                    {
                        validation.AddWarning($"Колонка '{field.DisplayName ?? field.Name}' содержит {count} записей и будет удалена!");
                    }
                }
                catch (Exception ex)
                {
                    validation.AddWarning($"Не удалось проверить колонку '{field.Name}': {ex.Message}");
                }
            }

            // Проверка изменения типов
            foreach (var newField in newEntity.Fields)
            {
                var oldField = oldEntity.Fields.FirstOrDefault(f => f.Name == newField.Name);
                if (oldField != null && oldField.Type != newField.Type)
                {
                    validation.AddWarning(
                        $"Изменение типа поля '{newField.DisplayName ?? newField.Name}' " +
                        $"с {oldField.Type} на {newField.Type} может привести к потере данных!"
                    );
                }

                // Проверка уменьшения длины строки
                if (oldField != null &&
                    oldField.Type == FieldType.String &&
                    newField.Type == FieldType.String &&
                    oldField.MaxLength.HasValue &&
                    newField.MaxLength.HasValue &&
                    newField.MaxLength < oldField.MaxLength)
                {
                    validation.AddWarning(
                        $"Уменьшение длины поля '{newField.DisplayName ?? newField.Name}' " +
                        $"с {oldField.MaxLength} до {newField.MaxLength} может привести к усечению данных!"
                    );
                }
            }

            return validation;
        }
    }
}
