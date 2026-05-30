namespace CustomerRelationshipManagement.CodeGenerator.Attributes
{
    /// <summary>
    /// Атрибут для маркировки динамических сущностей
    /// </summary>
    [AttributeUsage(AttributeTargets.Class)]
    public class DynamicEntityAttribute : Attribute
    {
        public string EntityName { get; }
        public string TableName { get; set; }
        public string DisplayName { get; set; }
        public string Description { get; set; }

        public DynamicEntityAttribute(string entityName)
        {
            EntityName = entityName;
        }
    }
}
