using CustomerRelationshipManagement.Core.Enums;

namespace CustomerRelationshipManagement.CodeGenerator.Attributes
{
    /// <summary>
    /// Атрибут для маркировки полей динамических сущностей
    /// </summary>
    [AttributeUsage(AttributeTargets.Property)]
    public class DynamicFieldAttribute : Attribute
    {
        public string FieldName { get; }
        public string ColumnName { get; set; }
        public FieldType Type { get; set; }
        public bool IsNullable { get; set; }
        public int? MaxLength { get; set; }
        public bool IsUnique { get; set; }

        public DynamicFieldAttribute(string fieldName)
        {
            FieldName = fieldName;
        }
    }
}
