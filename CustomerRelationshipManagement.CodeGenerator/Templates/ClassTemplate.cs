using CustomerRelationshipManagement.Core.Entities;
using CustomerRelationshipManagement.Core.Enums;
using System.Text;

namespace CustomerRelationshipManagement.CodeGenerator.Templates
{
    /// <summary>
    /// Шаблон генерации C# класса
    /// </summary>
    public class ClassTemplate
    {
        private const string NAMESPACE = "CustomerRelationshipManagement.DynamicEntities";

        public static string Generate(MetaEntity entity)
        {
            var sb = new StringBuilder();

            // Usings
            sb.AppendLine("using System;");
            sb.AppendLine("using System.Collections.Generic;");
            sb.AppendLine("using System.ComponentModel.DataAnnotations;");
            sb.AppendLine("using CustomerRelationshipManagement.CodeGenerator.Attributes;");
            sb.AppendLine();

            // Namespace
            sb.AppendLine($"namespace {NAMESPACE}");
            sb.AppendLine("{");

            // Class summary
            sb.AppendLine($"    /// <summary>");
            sb.AppendLine($"    /// Динамическая сущность: {entity.DisplayName ?? entity.Name}");
            if (!string.IsNullOrEmpty(entity.Description))
                sb.AppendLine($"    /// {entity.Description}");
            sb.AppendLine($"    /// </summary>");

            // Attributes
            sb.AppendLine($"    [DynamicEntity(\"{entity.Name}\", TableName = \"{entity.TableName}\")]");

            // Class declaration
            sb.AppendLine($"    public class {entity.Name}");
            sb.AppendLine($"    {{");

            // Properties
            foreach (var field in entity.Fields)
            {
                sb.AppendLine(PropertyTemplate.Generate(field));
            }

            // Constructors
            sb.AppendLine(GenerateConstructor(entity));

            // Methods (ToString, Equals, GetHashCode)
            sb.AppendLine(GenerateToString(entity));
            sb.AppendLine(GenerateEquals(entity));
            sb.AppendLine(GenerateGetHashCode(entity));

            sb.AppendLine($"    }}");
            sb.AppendLine($"}}");

            return sb.ToString();
        }

        private static string GenerateConstructor(MetaEntity entity)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"        /// <summary>");
            sb.AppendLine($"        /// Конструктор по умолчанию");
            sb.AppendLine($"        /// </summary>");
            sb.AppendLine($"        public {entity.Name}()");
            sb.AppendLine($"        {{");

            // Инициализация свойств по умолчанию
            foreach (var field in entity.Fields)
            {
                if (!string.IsNullOrEmpty(field.DefaultValue))
                {
                    sb.AppendLine($"            {field.Name} = {field.DefaultValue};");
                }
                else if (field.Type == FieldType.String)
                {
                    sb.AppendLine($"            {field.Name} = string.Empty;");
                }
            }

            sb.AppendLine($"        }}");
            sb.AppendLine();

            return sb.ToString();
        }

        private static string GenerateToString(MetaEntity entity)
        {
            var firstStringField = entity.Fields.FirstOrDefault(f => f.Type == FieldType.String);
            var property = firstStringField?.Name ?? "Id";

            // Используем обычную интерполяцию вместо необработанной строки
            var sb = new StringBuilder();
            sb.AppendLine("        public override string ToString()");
            sb.AppendLine("        {");
            sb.AppendLine($"            return $\"{entity.Name}: {{{property}}}\";");
            sb.AppendLine("        }");
            sb.AppendLine();

            return sb.ToString();
        }

        private static string GenerateEquals(MetaEntity entity)
        {
            var sb = new StringBuilder();
            sb.AppendLine("        public override bool Equals(object obj)");
            sb.AppendLine("        {");
            sb.AppendLine("            if (obj == null || GetType() != obj.GetType())");
            sb.AppendLine("                return false;");
            sb.AppendLine();
            sb.AppendLine($"            var other = ({entity.Name})obj;");
            sb.AppendLine("            return Id == other.Id;");
            sb.AppendLine("        }");
            sb.AppendLine();

            return sb.ToString();
        }

        private static string GenerateGetHashCode(MetaEntity entity)
        {
            var sb = new StringBuilder();
            sb.AppendLine("        public override int GetHashCode()");
            sb.AppendLine("        {");
            sb.AppendLine("            return Id.GetHashCode();");
            sb.AppendLine("        }");
            sb.AppendLine();

            return sb.ToString();
        }
    }
}