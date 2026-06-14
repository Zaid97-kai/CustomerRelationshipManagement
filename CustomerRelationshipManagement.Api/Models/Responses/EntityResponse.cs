using CustomerRelationshipManagement.Core.Enums;
using CustomerRelationshipManagement.Core.Extensions;

namespace CustomerRelationshipManagement.Api.Models.Responses
{
    /// <summary>
    /// Ответ с информацией о сущности
    /// </summary>
    public class EntityResponse
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        public string TableName { get; set; }
        public string DisplayName { get; set; }
        public string Description { get; set; }
        public int SchemaVersion { get; set; }
        public bool EnableSoftDelete { get; set; }
        public bool EnableAudit { get; set; }
        public string DisplayValueFieldName { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public List<FieldResponse> Fields { get; set; } = new();
        public List<IndexResponse> Indexes { get; set; } = new();
    }

    /// <summary>
    /// Ответ с информацией о поле
    /// </summary>
    public class FieldResponse
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        public string ColumnName { get; set; }
        public FieldType Type { get; set; }
        public string TypeName => Type.ToString();
        public string CSharpType => Type.ToCSharpType();
        public bool IsPrimaryKey { get; set; }
        public bool IsForeignKey { get; set; }
        public string ReferenceEntityName { get; set; }
        public bool IsNullable { get; set; }
        public int? MaxLength { get; set; }
        public string DefaultValue { get; set; }
        public bool IsUnique { get; set; }
        public bool IsIndexed { get; set; }
        public string DisplayName { get; set; }
        public int DisplayOrder { get; set; }
    }

    /// <summary>
    /// Ответ с информацией об индексе
    /// </summary>
    public class IndexResponse
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        public List<string> Fields { get; set; }
        public string Type { get; set; }
    }
}
