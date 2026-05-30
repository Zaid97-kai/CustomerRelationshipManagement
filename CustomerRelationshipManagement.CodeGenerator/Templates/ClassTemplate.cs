using CustomerRelationshipManagement.Core.Entities;
using System.Text;

namespace CustomerRelationshipManagement.CodeGenerator.Templates
{
    public class ClassTemplate
    {
        private const string NAMESPACE = "CustomerRelationshipManagement.Configuration.Generated";

        public static string Generate(MetaEntity entity)
        {
            var sb = new StringBuilder();
            var className = SanitizeClassName(entity.Name);

            // Usings
            sb.AppendLine("using System;");
            sb.AppendLine("using System.Collections.Generic;");
            sb.AppendLine("using System.ComponentModel.DataAnnotations;");
            sb.AppendLine("using System.ComponentModel.DataAnnotations.Schema;");
            sb.AppendLine("using System.Text.Json.Serialization;");
            sb.AppendLine("using CustomerRelationshipManagement.Core.Enums;");
            sb.AppendLine("using CustomerRelationshipManagement.CodeGenerator.Attributes;");
            sb.AppendLine();

            // Class declaration (без namespace, он уже добавлен в заголовке)
            sb.AppendLine($"/// <summary>");
            sb.AppendLine($"/// Динамическая сущность: {entity.DisplayName ?? entity.Name}");
            if (!string.IsNullOrEmpty(entity.Description))
                sb.AppendLine($"/// {entity.Description}");
            sb.AppendLine($"/// </summary>");

            sb.AppendLine($"public class {className}");
            sb.AppendLine($"{{");

            // Id property (always present)
            sb.AppendLine($"        /// <summary>");
            sb.AppendLine($"        /// Уникальный идентификатор");
            sb.AppendLine($"        /// </summary>");
            sb.AppendLine($"        [Key]");
            sb.AppendLine($"        public Guid Id {{ get; set; }} = Guid.NewGuid();");
            sb.AppendLine();

            // Properties
            foreach (var field in entity.Fields.Where(f => f.Name != "Id"))
            {
                sb.Append(PropertyTemplate.Generate(field));
            }

            // Constructor
            sb.Append(GenerateConstructor(entity));

            // Methods - используем обычные строки вместо raw string literals
            sb.Append(GenerateToString(entity));
            sb.Append(GenerateEquals(entity));
            sb.Append(GenerateGetHashCode(entity));

            sb.AppendLine($"}}");

            return sb.ToString();
        }

        private static string SanitizeClassName(string name)
        {
            // Удаляем недопустимые символы из имени класса
            var sanitized = new string(name.Where(c => char.IsLetterOrDigit(c)).ToArray());
            if (string.IsNullOrEmpty(sanitized))
                sanitized = "DynamicEntity";

            // Первая буква заглавная
            if (char.IsLower(sanitized[0]))
                sanitized = char.ToUpper(sanitized[0]) + sanitized.Substring(1);

            return sanitized;
        }

        private static string GenerateConstructor(MetaEntity entity)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"        /// <summary>");
            sb.AppendLine($"        /// Конструктор по умолчанию");
            sb.AppendLine($"        /// </summary>");
            sb.AppendLine($"        public {SanitizeClassName(entity.Name)}()");
            sb.AppendLine($"        {{");
            sb.AppendLine($"        }}");
            sb.AppendLine();

            return sb.ToString();
        }

        private static string GenerateToString(MetaEntity entity)
        {
            var sb = new StringBuilder();
            sb.AppendLine("        public override string ToString()");
            sb.AppendLine("        {");
            sb.AppendLine($"            return $\"{entity.Name} [Id={{{{Id}}}}]\";");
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
            sb.AppendLine($"            var other = ({SanitizeClassName(entity.Name)})obj;");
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