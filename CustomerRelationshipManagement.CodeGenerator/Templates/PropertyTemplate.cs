using CustomerRelationshipManagement.Core.Entities;
using CustomerRelationshipManagement.Core.Enums;
using CustomerRelationshipManagement.Core.Extensions;
using System.Text;

namespace CustomerRelationshipManagement.CodeGenerator.Templates
{
    /// <summary>
    /// Шаблон генерации свойства
    /// </summary>
    public class PropertyTemplate
    {
        public static string Generate(MetaField field)
        {
            var sb = new StringBuilder();

            // XML комментарий
            sb.AppendLine($"        /// <summary>");
            sb.AppendLine($"        /// {field.DisplayName ?? field.Name}");
            if (!string.IsNullOrEmpty(field.Description))
                sb.AppendLine($"        /// {field.Description}");
            sb.AppendLine($"        /// </summary>");

            // Data annotations атрибуты
            if (field.MaxLength.HasValue)
            {
                sb.AppendLine($"        [MaxLength({field.MaxLength})]");
            }

            if (!field.IsNullable && field.Type != FieldType.String && !field.IsPrimaryKey)
            {
                sb.AppendLine($"        [Required]");
            }

            if (field.IsUnique)
            {
                sb.AppendLine($"        [Unique]");
            }

            // DynamicField атрибут
            sb.AppendLine($"        [DynamicField(\"{field.Name}\", ColumnName = \"{field.ColumnName}\", Type = FieldType.{field.Type})]");

            // Свойство
            var csharpType = field.Type.ToCSharpType();
            var nullableMark = (field.IsNullable && field.Type != FieldType.String) ? "?" : "";
            var defaultValue = !string.IsNullOrEmpty(field.DefaultValue) ? $" = {field.DefaultValue};" :
                              (field.Type == FieldType.String ? " = string.Empty;" : "");

            sb.AppendLine($"        public {csharpType}{nullableMark} {field.Name} {{ get; set; }}{defaultValue}");
            sb.AppendLine();

            return sb.ToString();
        }
    }
}
