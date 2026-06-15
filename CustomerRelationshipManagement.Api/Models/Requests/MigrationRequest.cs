using CustomerRelationshipManagement.Core.Enums;

namespace CustomerRelationshipManagement.Api.Models.Requests
{
    /// <summary>
    /// Запрос на миграцию схемы
    /// </summary>
    public class MigrationRequest
    {
        /// <summary>Имя сущности для миграции</summary>
        public string EntityName { get; set; }

        /// <summary>Принудительная миграция (игнорировать предупреждения)</summary>
        public bool Force { get; set; } = false;

        /// <summary>Только показать что изменится, без выполнения</summary>
        public bool DryRun { get; set; } = false;
    }

    /// <summary>
    /// Запрос на обновление сущности
    /// </summary>
    public class UpdateEntityRequest
    {
        public string DisplayName { get; set; }
        public string? Description { get; set; }
        public bool EnableSoftDelete { get; set; }
        public bool EnableAudit { get; set; }
        public string? DisplayValueFieldName { get; set; }
        public List<UpdateFieldRequest>? Fields { get; set; }
    }

    /// <summary>
    /// Запрос на обновление поля
    /// </summary>
    public class UpdateFieldRequest
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        public string ColumnName { get; set; }
        public FieldType? Type { get; set; }
        public bool? IsNullable { get; set; }
        public int? MaxLength { get; set; }
        public string DefaultValue { get; set; }
        public bool? IsUnique { get; set; }
        public bool? IsIndexed { get; set; }
        public string DisplayName { get; set; }
        public int? DisplayOrder { get; set; }
    }
}
