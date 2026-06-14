using CustomerRelationshipManagement.Core.Entities;
using CustomerRelationshipManagement.Core.Exceptions;
using CustomerRelationshipManagement.Core.Interfaces;
using System.Data;
using System.Text.Json;
using Dapper;
using CustomerRelationshipManagement.Core.Enums;

namespace CustomerRelationshipManagement.MetaORM.Repositories
{
    /// <summary>
    /// Репозиторий для работы с мета-данными
    /// </summary>
    public class EntityMetadataRepository : IEntityMetadataRepository
    {
        private readonly IDbConnection _connection;
        private const string METADATA_TABLE = "__MetaEntities";
        private const string METADATA_FIELDS_TABLE = "__MetaFields";

        // Внутренний DTO для маппинга из БД
        private class MetaFieldDto
        {
            public Guid Id { get; set; }
            public Guid EntityId { get; set; }
            public string Name { get; set; }
            public string ColumnName { get; set; }
            public FieldType Type { get; set; }
            public bool IsPrimaryKey { get; set; }
            public bool IsForeignKey { get; set; }
            public string ReferenceEntityName { get; set; }
            public bool IsNullable { get; set; }
            public int? MaxLength { get; set; }
            public string DefaultValue { get; set; }
            public int? Precision { get; set; }
            public int? Scale { get; set; }
            public bool IsUnique { get; set; }
            public bool IsIndexed { get; set; }
            public string DisplayName { get; set; }
            public int DisplayOrder { get; set; }
            public string ValidationRegex { get; set; }
            public string AllowedValues { get; set; } // JSON строка из БД
            public DateTime CreatedAt { get; set; }

            public MetaField ToMetaField()
            {
                return new MetaField
                {
                    Id = Id,
                    EntityId = EntityId,
                    Name = Name,
                    ColumnName = ColumnName,
                    Type = Type,
                    IsPrimaryKey = IsPrimaryKey,
                    IsForeignKey = IsForeignKey,
                    ReferenceEntityName = ReferenceEntityName,
                    IsNullable = IsNullable,
                    MaxLength = MaxLength,
                    DefaultValue = DefaultValue,
                    Precision = Precision,
                    Scale = Scale,
                    IsUnique = IsUnique,
                    IsIndexed = IsIndexed,
                    DisplayName = DisplayName,
                    DisplayOrder = DisplayOrder,
                    ValidationRegex = ValidationRegex,
                    AllowedValues = string.IsNullOrEmpty(AllowedValues)
                        ? new List<string>()
                        : JsonSerializer.Deserialize<List<string>>(AllowedValues),
                    CreatedAt = CreatedAt
                };
            }
        }

        public EntityMetadataRepository(IDbConnection connection)
        {
            _connection = connection;
            EnsureMetadataTablesExist().GetAwaiter().GetResult();
        }

        private async Task EnsureMetadataTablesExist()
        {
            // Таблица для мета-сущностей
            var createEntitiesTable = $"""
            IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='{METADATA_TABLE}' and xtype='U')
            BEGIN
                CREATE TABLE [dbo].[{METADATA_TABLE}] (
                    [Id] UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
                    [Name] NVARCHAR(200) NOT NULL UNIQUE,
                    [TableName] NVARCHAR(200) NOT NULL UNIQUE,
                    [DisplayName] NVARCHAR(200) NULL,
                    [Description] NVARCHAR(MAX) NULL,
                    [SchemaVersion] INT NOT NULL DEFAULT 1,
                    [EnableSoftDelete] BIT NOT NULL DEFAULT 1,
                    [EnableAudit] BIT NOT NULL DEFAULT 1,
                    [CreatedAt] DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
                    [UpdatedAt] DATETIME2 NULL
                )
            END
            """;

            // Таблица для полей
            var createFieldsTable = $"""
            IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='{METADATA_FIELDS_TABLE}' and xtype='U')
            BEGIN
                CREATE TABLE [dbo].[{METADATA_FIELDS_TABLE}] (
                    [Id] UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
                    [EntityId] UNIQUEIDENTIFIER NOT NULL FOREIGN KEY REFERENCES [dbo].[{METADATA_TABLE}](Id) ON DELETE CASCADE,
                    [Name] NVARCHAR(200) NOT NULL,
                    [ColumnName] NVARCHAR(200) NOT NULL,
                    [Type] INT NOT NULL,
                    [IsPrimaryKey] BIT NOT NULL DEFAULT 0,
                    [IsForeignKey] BIT NOT NULL DEFAULT 0,
                    [ReferenceEntityName] NVARCHAR(200) NULL,
                    [IsNullable] BIT NOT NULL DEFAULT 0,
                    [MaxLength] INT NULL,
                    [DefaultValue] NVARCHAR(500) NULL,
                    [Precision] INT NULL,
                    [Scale] INT NULL,
                    [IsUnique] BIT NOT NULL DEFAULT 0,
                    [IsIndexed] BIT NOT NULL DEFAULT 0,
                    [DisplayName] NVARCHAR(200) NULL,
                    [DisplayOrder] INT NOT NULL DEFAULT 0,
                    [ValidationRegex] NVARCHAR(1000) NULL,
                    [AllowedValues] NVARCHAR(MAX) NULL,
                    [CreatedAt] DATETIME2 NOT NULL DEFAULT GETUTCDATE()
                )
            END
            """;

            await _connection.ExecuteAsync(createEntitiesTable);
            await _connection.ExecuteAsync(createFieldsTable);

            // Add DisplayValueFieldName column if it doesn't exist yet (schema migration for existing DBs)
            var addDisplayValueFieldName = $"""
            IF NOT EXISTS (
                SELECT * FROM INFORMATION_SCHEMA.COLUMNS
                WHERE TABLE_NAME='{METADATA_TABLE}' AND COLUMN_NAME='DisplayValueFieldName'
            )
            ALTER TABLE [dbo].[{METADATA_TABLE}] ADD [DisplayValueFieldName] NVARCHAR(200) NULL
            """;
            await _connection.ExecuteAsync(addDisplayValueFieldName);
        }

        public async Task<MetaEntity> CreateAsync(MetaEntity entity)
        {
            // Проверка на дубликат
            if (await ExistsAsync(entity.Name))
            {
                throw new DuplicateEntityException(entity.Name);
            }

            entity.Id = Guid.NewGuid();

            // Вставляем сущность
            var insertEntitySql = $"""
            INSERT INTO [dbo].[{METADATA_TABLE}]
            (Id, Name, TableName, DisplayName, Description, SchemaVersion, EnableSoftDelete, EnableAudit, DisplayValueFieldName)
            VALUES (@Id, @Name, @TableName, @DisplayName, @Description, @SchemaVersion, @EnableSoftDelete, @EnableAudit, @DisplayValueFieldName)
            """;

            await _connection.ExecuteAsync(insertEntitySql, entity);

            // Вставляем поля
            foreach (var field in entity.Fields)
            {
                field.Id = Guid.NewGuid();
                field.EntityId = entity.Id;
                await AddFieldAsync(entity.Id, field);
            }

            return entity;
        }

        public async Task<MetaEntity> UpdateAsync(MetaEntity entity)
        {
            var updateEntitySql = $"""
            UPDATE [dbo].[{METADATA_TABLE}]
            SET Name = @Name,
                TableName = @TableName,
                DisplayName = @DisplayName,
                Description = @Description,
                SchemaVersion = @SchemaVersion,
                EnableSoftDelete = @EnableSoftDelete,
                EnableAudit = @EnableAudit,
                DisplayValueFieldName = @DisplayValueFieldName,
                UpdatedAt = GETUTCDATE()
            WHERE Id = @Id
            """;

            await _connection.ExecuteAsync(updateEntitySql, entity);

            // Обновляем поля (удаляем старые и добавляем новые)
            await _connection.ExecuteAsync(
                $"DELETE FROM [dbo].[{METADATA_FIELDS_TABLE}] WHERE EntityId = @EntityId",
                new { EntityId = entity.Id }
            );

            foreach (var field in entity.Fields)
            {
                field.Id = Guid.NewGuid();
                field.EntityId = entity.Id;
                await AddFieldAsync(entity.Id, field);
            }

            return entity;
        }

        public async Task DeleteAsync(Guid entityId)
        {
            var deleteSql = $"DELETE FROM [dbo].[{METADATA_TABLE}] WHERE Id = @Id";
            await _connection.ExecuteAsync(deleteSql, new { Id = entityId });
        }

        public async Task<IEnumerable<MetaEntity>> GetAllAsync(bool includeSystem = false)
        {
            var sql = $"SELECT * FROM [dbo].[{METADATA_TABLE}]";
            if (!includeSystem)
            {
                sql += " WHERE Name NOT LIKE '[_][_]%'";
            }

            var entities = await _connection.QueryAsync<MetaEntity>(sql);

            foreach (var entity in entities)
            {
                entity.Fields = (await GetFieldsAsync(entity.Id)).ToList();
            }

            return entities;
        }

        public async Task<MetaEntity> GetByIdAsync(Guid id)
        {
            var sql = $"SELECT * FROM [dbo].[{METADATA_TABLE}] WHERE Id = @Id";
            var entity = await _connection.QueryFirstOrDefaultAsync<MetaEntity>(sql, new { Id = id });

            if (entity == null)
            {
                throw new EntityNotFoundException(id);
            }

            entity.Fields = (await GetFieldsAsync(entity.Id)).ToList();
            return entity;
        }

        public async Task<MetaEntity> GetByNameAsync(string name)
        {
            var sql = $"SELECT * FROM [dbo].[{METADATA_TABLE}] WHERE Name = @Name";
            var entity = await _connection.QueryFirstOrDefaultAsync<MetaEntity>(sql, new { Name = name });

            if (entity == null)
            {
                throw new EntityNotFoundException(name);
            }

            entity.Fields = (await GetFieldsAsync(entity.Id)).ToList();
            return entity;
        }

        public async Task<MetaField> AddFieldAsync(Guid entityId, MetaField field)
        {
            field.EntityId = entityId;

            // Преобразуем AllowedValues в JSON строку
            string allowedValuesJson = null;
            if (field.AllowedValues != null && field.AllowedValues.Any())
            {
                allowedValuesJson = JsonSerializer.Serialize(field.AllowedValues);
            }

            var insertFieldSql = $"""
            INSERT INTO [dbo].[{METADATA_FIELDS_TABLE}] 
            (Id, EntityId, Name, ColumnName, Type, IsPrimaryKey, IsForeignKey, 
             ReferenceEntityName, IsNullable, MaxLength, DefaultValue, Precision, 
             Scale, IsUnique, IsIndexed, DisplayName, DisplayOrder, ValidationRegex, AllowedValues)
            VALUES 
            (@Id, @EntityId, @Name, @ColumnName, @Type, @IsPrimaryKey, @IsForeignKey,
             @ReferenceEntityName, @IsNullable, @MaxLength, @DefaultValue, @Precision,
             @Scale, @IsUnique, @IsIndexed, @DisplayName, @DisplayOrder, @ValidationRegex, @AllowedValues)
            """;

            await _connection.ExecuteAsync(insertFieldSql, new
            {
                field.Id,
                field.EntityId,
                field.Name,
                field.ColumnName,
                field.Type,
                field.IsPrimaryKey,
                field.IsForeignKey,
                field.ReferenceEntityName,
                field.IsNullable,
                field.MaxLength,
                field.DefaultValue,
                field.Precision,
                field.Scale,
                field.IsUnique,
                field.IsIndexed,
                field.DisplayName,
                field.DisplayOrder,
                field.ValidationRegex,
                AllowedValues = allowedValuesJson  // Используем JSON строку
            });

            return field;
        }

        public async Task<MetaField> UpdateFieldAsync(MetaField field)
        {
            // Преобразуем AllowedValues в JSON строку
            string allowedValuesJson = null;
            if (field.AllowedValues != null && field.AllowedValues.Any())
            {
                allowedValuesJson = JsonSerializer.Serialize(field.AllowedValues);
            }

            var updateFieldSql = $"""
            UPDATE [dbo].[{METADATA_FIELDS_TABLE}] 
            SET Name = @Name, ColumnName = @ColumnName, Type = @Type, 
                IsPrimaryKey = @IsPrimaryKey, IsForeignKey = @IsForeignKey,
                ReferenceEntityName = @ReferenceEntityName, IsNullable = @IsNullable,
                MaxLength = @MaxLength, DefaultValue = @DefaultValue, Precision = @Precision,
                Scale = @Scale, IsUnique = @IsUnique, IsIndexed = @IsIndexed,
                DisplayName = @DisplayName, DisplayOrder = @DisplayOrder,
                ValidationRegex = @ValidationRegex, AllowedValues = @AllowedValues
            WHERE Id = @Id
            """;

            await _connection.ExecuteAsync(updateFieldSql, new
            {
                field.Id,
                field.Name,
                field.ColumnName,
                field.Type,
                field.IsPrimaryKey,
                field.IsForeignKey,
                field.ReferenceEntityName,
                field.IsNullable,
                field.MaxLength,
                field.DefaultValue,
                field.Precision,
                field.Scale,
                field.IsUnique,
                field.IsIndexed,
                field.DisplayName,
                field.DisplayOrder,
                field.ValidationRegex,
                AllowedValues = allowedValuesJson  // Используем JSON строку
            });

            return field;
        }

        public async Task RemoveFieldAsync(Guid fieldId)
        {
            var sql = $"DELETE FROM [dbo].[{METADATA_FIELDS_TABLE}] WHERE Id = @Id";
            await _connection.ExecuteAsync(sql, new { Id = fieldId });
        }

        public async Task<IEnumerable<MetaField>> GetFieldsAsync(Guid entityId)
        {
            var sql = $"SELECT * FROM [dbo].[{METADATA_FIELDS_TABLE}] WHERE EntityId = @EntityId ORDER BY DisplayOrder";

            // Используем DTO для маппинга
            var fieldDtos = await _connection.QueryAsync<MetaFieldDto>(sql, new { EntityId = entityId });

            // Преобразуем DTO в MetaField
            var fields = fieldDtos.Select(dto => dto.ToMetaField()).ToList();

            return fields;
        }

        public async Task<bool> ExistsAsync(string name)
        {
            var sql = $"SELECT COUNT(1) FROM [dbo].[{METADATA_TABLE}] WHERE Name = @Name";
            var count = await _connection.ExecuteScalarAsync<int>(sql, new { Name = name });
            return count > 0;
        }

        public async Task<MetaEntity> GetByTableNameAsync(string tableName)
        {
            var sql = $"SELECT * FROM [dbo].[{METADATA_TABLE}] WHERE TableName = @TableName";
            var entity = await _connection.QueryFirstOrDefaultAsync<MetaEntity>(sql, new { TableName = tableName });

            if (entity == null)
                return null;

            entity.Fields = (await GetFieldsAsync(entity.Id)).ToList();
            return entity;
        }
    }
}