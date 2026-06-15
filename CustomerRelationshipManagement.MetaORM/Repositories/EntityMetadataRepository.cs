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
    /// Репозиторий для работы с мета-данными.
    /// Dialect-aware: works with SQL Server and PostgreSQL via IDbDialect.
    /// </summary>
    public class EntityMetadataRepository : IEntityMetadataRepository
    {
        private readonly IDbConnection _connection;
        private readonly IDbDialect _d;
        private const string METADATA_TABLE = "__MetaEntities";
        private const string METADATA_FIELDS_TABLE = "__MetaFields";

        // Internal DTO for Dapper mapping (AllowedValues stored as JSON string)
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
            public string AllowedValues { get; set; }
            public DateTime CreatedAt { get; set; }

            public MetaField ToMetaField() => new MetaField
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

        public EntityMetadataRepository(IDbConnection connection, IDbDialect dialect)
        {
            _connection = connection;
            _d = dialect;
            EnsureMetadataTablesExist().GetAwaiter().GetResult();
        }

        private async Task EnsureMetadataTablesExist()
        {
            var entitiesTable = _d.BuildCreateTableIfNotExists(METADATA_TABLE, new[]
            {
                $"{_d.Q("Id")} {_d.GuidType} PRIMARY KEY DEFAULT {_d.NewGuidExpression}",
                $"{_d.Q("Name")} {_d.GetStringType(200)} NOT NULL UNIQUE",
                $"{_d.Q("TableName")} {_d.GetStringType(200)} NOT NULL UNIQUE",
                $"{_d.Q("DisplayName")} {_d.GetStringType(200)} NULL",
                $"{_d.Q("Description")} {_d.TextType} NULL",
                $"{_d.Q("SchemaVersion")} {_d.IntType} NOT NULL DEFAULT 1",
                $"{_d.Q("EnableSoftDelete")} {_d.BoolType} NOT NULL DEFAULT {_d.BoolLiteral(true)}",
                $"{_d.Q("EnableAudit")} {_d.BoolType} NOT NULL DEFAULT {_d.BoolLiteral(true)}",
                $"{_d.Q("DisplayValueFieldName")} {_d.GetStringType(200)} NULL",
                $"{_d.Q("CreatedAt")} {_d.DateTimeType} NOT NULL DEFAULT {_d.UtcNowExpression}",
                $"{_d.Q("UpdatedAt")} {_d.DateTimeType} NULL",
            });

            var fieldsTable = _d.BuildCreateTableIfNotExists(METADATA_FIELDS_TABLE, new[]
            {
                $"{_d.Q("Id")} {_d.GuidType} PRIMARY KEY DEFAULT {_d.NewGuidExpression}",
                $"{_d.Q("EntityId")} {_d.GuidType} NOT NULL {_d.InlineForeignKey(METADATA_TABLE, "Id")} ON DELETE CASCADE",
                $"{_d.Q("Name")} {_d.GetStringType(200)} NOT NULL",
                $"{_d.Q("ColumnName")} {_d.GetStringType(200)} NOT NULL",
                $"{_d.Q("Type")} {_d.IntType} NOT NULL",
                $"{_d.Q("IsPrimaryKey")} {_d.BoolType} NOT NULL DEFAULT {_d.BoolLiteral(false)}",
                $"{_d.Q("IsForeignKey")} {_d.BoolType} NOT NULL DEFAULT {_d.BoolLiteral(false)}",
                $"{_d.Q("ReferenceEntityName")} {_d.GetStringType(200)} NULL",
                $"{_d.Q("IsNullable")} {_d.BoolType} NOT NULL DEFAULT {_d.BoolLiteral(false)}",
                $"{_d.Q("MaxLength")} {_d.IntType} NULL",
                $"{_d.Q("DefaultValue")} {_d.GetStringType(500)} NULL",
                $"{_d.Q("Precision")} {_d.IntType} NULL",
                $"{_d.Q("Scale")} {_d.IntType} NULL",
                $"{_d.Q("IsUnique")} {_d.BoolType} NOT NULL DEFAULT {_d.BoolLiteral(false)}",
                $"{_d.Q("IsIndexed")} {_d.BoolType} NOT NULL DEFAULT {_d.BoolLiteral(false)}",
                $"{_d.Q("DisplayName")} {_d.GetStringType(200)} NULL",
                $"{_d.Q("DisplayOrder")} {_d.IntType} NOT NULL DEFAULT 0",
                $"{_d.Q("ValidationRegex")} {_d.GetStringType(1000)} NULL",
                $"{_d.Q("AllowedValues")} {_d.TextType} NULL",
                $"{_d.Q("CreatedAt")} {_d.DateTimeType} NOT NULL DEFAULT {_d.UtcNowExpression}",
            });

            await _connection.ExecuteAsync(entitiesTable);
            await _connection.ExecuteAsync(fieldsTable);

            // Idempotent column additions for existing databases
            await _connection.ExecuteAsync(
                _d.BuildAddColumnIfNotExists(METADATA_TABLE, "DisplayValueFieldName",
                    $"{_d.Q("DisplayValueFieldName")} {_d.GetStringType(200)} NULL"));
        }

        public async Task<MetaEntity> CreateAsync(MetaEntity entity)
        {
            if (await ExistsAsync(entity.Name))
                throw new DuplicateEntityException(entity.Name);

            entity.Id = Guid.NewGuid();

            var sql = $"""
            INSERT INTO {_d.T(METADATA_TABLE)}
            ({_d.Q("Id")}, {_d.Q("Name")}, {_d.Q("TableName")}, {_d.Q("DisplayName")}, {_d.Q("Description")},
             {_d.Q("SchemaVersion")}, {_d.Q("EnableSoftDelete")}, {_d.Q("EnableAudit")}, {_d.Q("DisplayValueFieldName")})
            VALUES (@Id, @Name, @TableName, @DisplayName, @Description,
                    @SchemaVersion, @EnableSoftDelete, @EnableAudit, @DisplayValueFieldName)
            """;

            await _connection.ExecuteAsync(sql, entity);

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
            var sql = $"""
            UPDATE {_d.T(METADATA_TABLE)}
            SET {_d.Q("Name")} = @Name,
                {_d.Q("TableName")} = @TableName,
                {_d.Q("DisplayName")} = @DisplayName,
                {_d.Q("Description")} = @Description,
                {_d.Q("SchemaVersion")} = @SchemaVersion,
                {_d.Q("EnableSoftDelete")} = @EnableSoftDelete,
                {_d.Q("EnableAudit")} = @EnableAudit,
                {_d.Q("DisplayValueFieldName")} = @DisplayValueFieldName,
                {_d.Q("UpdatedAt")} = {_d.UtcNowExpression}
            WHERE {_d.Q("Id")} = @Id
            """;

            await _connection.ExecuteAsync(sql, entity);

            await _connection.ExecuteAsync(
                $"DELETE FROM {_d.T(METADATA_FIELDS_TABLE)} WHERE {_d.Q("EntityId")} = @EntityId",
                new { EntityId = entity.Id });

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
            await _connection.ExecuteAsync(
                $"DELETE FROM {_d.T(METADATA_TABLE)} WHERE {_d.Q("Id")} = @Id",
                new { Id = entityId });
        }

        public async Task<IEnumerable<MetaEntity>> GetAllAsync(bool includeSystem = false)
        {
            var sql = $"SELECT * FROM {_d.T(METADATA_TABLE)}";
            if (!includeSystem)
                sql += $" WHERE {_d.Q("Name")} NOT LIKE '\\_\\_%' ESCAPE '\\'"; // escape _ wildcards to match literal __

            var entities = await _connection.QueryAsync<MetaEntity>(sql);
            foreach (var entity in entities)
                entity.Fields = (await GetFieldsAsync(entity.Id)).ToList();

            return entities;
        }

        public async Task<MetaEntity> GetByIdAsync(Guid id)
        {
            var entity = await _connection.QueryFirstOrDefaultAsync<MetaEntity>(
                $"SELECT * FROM {_d.T(METADATA_TABLE)} WHERE {_d.Q("Id")} = @Id", new { Id = id });

            if (entity == null) throw new EntityNotFoundException(id);
            entity.Fields = (await GetFieldsAsync(entity.Id)).ToList();
            return entity;
        }

        public async Task<MetaEntity> GetByNameAsync(string name)
        {
            var entity = await _connection.QueryFirstOrDefaultAsync<MetaEntity>(
                $"SELECT * FROM {_d.T(METADATA_TABLE)} WHERE {_d.Q("Name")} = @Name", new { Name = name });

            if (entity == null) throw new EntityNotFoundException(name);
            entity.Fields = (await GetFieldsAsync(entity.Id)).ToList();
            return entity;
        }

        public async Task<MetaField> AddFieldAsync(Guid entityId, MetaField field)
        {
            field.EntityId = entityId;

            string allowedValuesJson = null;
            if (field.AllowedValues != null && field.AllowedValues.Any())
                allowedValuesJson = JsonSerializer.Serialize(field.AllowedValues);

            var sql = $"""
            INSERT INTO {_d.T(METADATA_FIELDS_TABLE)}
            ({_d.Q("Id")}, {_d.Q("EntityId")}, {_d.Q("Name")}, {_d.Q("ColumnName")},
             {_d.Q("Type")}, {_d.Q("IsPrimaryKey")}, {_d.Q("IsForeignKey")},
             {_d.Q("ReferenceEntityName")}, {_d.Q("IsNullable")}, {_d.Q("MaxLength")},
             {_d.Q("DefaultValue")}, {_d.Q("Precision")}, {_d.Q("Scale")},
             {_d.Q("IsUnique")}, {_d.Q("IsIndexed")}, {_d.Q("DisplayName")},
             {_d.Q("DisplayOrder")}, {_d.Q("ValidationRegex")}, {_d.Q("AllowedValues")})
            VALUES
            (@Id, @EntityId, @Name, @ColumnName,
             @Type, @IsPrimaryKey, @IsForeignKey,
             @ReferenceEntityName, @IsNullable, @MaxLength,
             @DefaultValue, @Precision, @Scale,
             @IsUnique, @IsIndexed, @DisplayName,
             @DisplayOrder, @ValidationRegex, @AllowedValues)
            """;

            await _connection.ExecuteAsync(sql, new
            {
                field.Id, field.EntityId, field.Name, field.ColumnName,
                field.Type, field.IsPrimaryKey, field.IsForeignKey,
                field.ReferenceEntityName, field.IsNullable, field.MaxLength,
                field.DefaultValue, field.Precision, field.Scale,
                field.IsUnique, field.IsIndexed, field.DisplayName,
                field.DisplayOrder, field.ValidationRegex,
                AllowedValues = allowedValuesJson
            });

            return field;
        }

        public async Task<MetaField> UpdateFieldAsync(MetaField field)
        {
            string allowedValuesJson = null;
            if (field.AllowedValues != null && field.AllowedValues.Any())
                allowedValuesJson = JsonSerializer.Serialize(field.AllowedValues);

            var sql = $"""
            UPDATE {_d.T(METADATA_FIELDS_TABLE)}
            SET {_d.Q("Name")} = @Name, {_d.Q("ColumnName")} = @ColumnName, {_d.Q("Type")} = @Type,
                {_d.Q("IsPrimaryKey")} = @IsPrimaryKey, {_d.Q("IsForeignKey")} = @IsForeignKey,
                {_d.Q("ReferenceEntityName")} = @ReferenceEntityName, {_d.Q("IsNullable")} = @IsNullable,
                {_d.Q("MaxLength")} = @MaxLength, {_d.Q("DefaultValue")} = @DefaultValue,
                {_d.Q("Precision")} = @Precision, {_d.Q("Scale")} = @Scale,
                {_d.Q("IsUnique")} = @IsUnique, {_d.Q("IsIndexed")} = @IsIndexed,
                {_d.Q("DisplayName")} = @DisplayName, {_d.Q("DisplayOrder")} = @DisplayOrder,
                {_d.Q("ValidationRegex")} = @ValidationRegex, {_d.Q("AllowedValues")} = @AllowedValues
            WHERE {_d.Q("Id")} = @Id
            """;

            await _connection.ExecuteAsync(sql, new
            {
                field.Id, field.Name, field.ColumnName, field.Type,
                field.IsPrimaryKey, field.IsForeignKey,
                field.ReferenceEntityName, field.IsNullable, field.MaxLength,
                field.DefaultValue, field.Precision, field.Scale,
                field.IsUnique, field.IsIndexed, field.DisplayName,
                field.DisplayOrder, field.ValidationRegex,
                AllowedValues = allowedValuesJson
            });

            return field;
        }

        public async Task RemoveFieldAsync(Guid fieldId)
        {
            await _connection.ExecuteAsync(
                $"DELETE FROM {_d.T(METADATA_FIELDS_TABLE)} WHERE {_d.Q("Id")} = @Id",
                new { Id = fieldId });
        }

        public async Task<IEnumerable<MetaField>> GetFieldsAsync(Guid entityId)
        {
            var sql = $"SELECT * FROM {_d.T(METADATA_FIELDS_TABLE)} WHERE {_d.Q("EntityId")} = @EntityId ORDER BY {_d.Q("DisplayOrder")}";
            var dtos = await _connection.QueryAsync<MetaFieldDto>(sql, new { EntityId = entityId });
            return dtos.Select(d => d.ToMetaField());
        }

        public async Task<bool> ExistsAsync(string name)
        {
            var count = await _connection.ExecuteScalarAsync<int>(
                $"SELECT COUNT(1) FROM {_d.T(METADATA_TABLE)} WHERE {_d.Q("Name")} = @Name",
                new { Name = name });
            return count > 0;
        }

        public async Task<MetaEntity> GetByTableNameAsync(string tableName)
        {
            var entity = await _connection.QueryFirstOrDefaultAsync<MetaEntity>(
                $"SELECT * FROM {_d.T(METADATA_TABLE)} WHERE {_d.Q("TableName")} = @TableName",
                new { TableName = tableName });

            if (entity == null) return null;
            entity.Fields = (await GetFieldsAsync(entity.Id)).ToList();
            return entity;
        }
    }
}
