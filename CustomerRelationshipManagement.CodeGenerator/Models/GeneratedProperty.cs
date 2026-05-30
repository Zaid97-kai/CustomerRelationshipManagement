namespace CustomerRelationshipManagement.CodeGenerator.Models
{
    /// <summary>
    /// Информация о сгенерированном свойстве
    /// </summary>
    public class GeneratedProperty
    {
        public string Name { get; set; }
        public string Type { get; set; }
        public bool IsNullable { get; set; }
        public List<string> Attributes { get; set; } = new();
        public string DefaultValue { get; set; }
        public string Description { get; set; }
    }
}
