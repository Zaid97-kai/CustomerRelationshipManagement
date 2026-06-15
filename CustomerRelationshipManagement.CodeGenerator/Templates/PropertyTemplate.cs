using System.Text;
using CustomerRelationshipManagement.Core.Entities;
using CustomerRelationshipManagement.Core.Enums;

namespace CustomerRelationshipManagement.CodeGenerator.Templates;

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
        if (field.MaxLength.HasValue && field.MaxLength.Value > 0)
        {
            sb.AppendLine($"        [MaxLength({field.MaxLength.Value})]");
        }

        if (!field.IsNullable && field.Type != FieldType.String && !field.IsPrimaryKey)
        {
            sb.AppendLine($"        [Required]");
        }

        // DynamicField атрибут
        sb.AppendLine($"        [DynamicField(\"{field.Name}\", ColumnName = \"{field.ColumnName}\", FieldTypeId = {(int)field.Type})]");

        // Свойство
        var csharpType = GetCSharpType(field.Type);
        var nullableMark = (field.IsNullable && field.Type != FieldType.String) ? "?" : "";
        var defaultValue = GetDefaultValue(field);

        //sb.AppendLine($"        public {csharpType}{nullableMark} {SanitizePropertyName(field.Name)} {{ get; set; }}{defaultValue}");
        sb.AppendLine($"        public {csharpType}{nullableMark} {SanitizePropertyName(field.Name)} {{ get; set; }}");
        sb.AppendLine();

        return sb.ToString();
    }

    private static string GetCSharpType(FieldType type)
    {
        return type switch
        {
            FieldType.String => "string",
            FieldType.Int => "int",
            FieldType.Long => "long",
            FieldType.Decimal => "decimal",
            FieldType.Bool => "bool",
            FieldType.DateTime => "DateTime",
            FieldType.Date => "DateTime",
            FieldType.Time => "TimeSpan",
            FieldType.Guid => "Guid",
            FieldType.Json => "string",
            FieldType.Money => "decimal",
            FieldType.Email => "string",
            FieldType.Url => "string",
            FieldType.Phone => "string",
            FieldType.Color => "string",
            FieldType.Enum => "string",
            FieldType.Binary => "byte[]",
            _ => "object"
        };
    }

    private static string GetDefaultValue(MetaField field)
    {
        if (!string.IsNullOrEmpty(field.DefaultValue))
        {
            return $" = {field.DefaultValue};";
        }

        return field.Type switch
        {
            FieldType.String => " = string.Empty;",
            FieldType.Bool => " = false;",
            FieldType.Int => " = 0;",
            FieldType.Long => " = 0L;",
            FieldType.Decimal or FieldType.Money => " = 0m;",
            FieldType.DateTime or FieldType.Date => " = DateTime.UtcNow;",
            FieldType.Guid => " = Guid.NewGuid();",
            _ => string.Empty
        };
    }

    private static string SanitizePropertyName(string name)
    {
        // Делаем имя свойства валидным для C#
        if (string.IsNullOrEmpty(name))
            return "Property";

        // Удаляем недопустимые символы
        var sanitized = new string(name.Where(c => char.IsLetterOrDigit(c)).ToArray());

        if (string.IsNullOrEmpty(sanitized))
            return "Property";

        // Первая буква заглавная
        if (char.IsLower(sanitized[0]))
            sanitized = char.ToUpper(sanitized[0]) + sanitized.Substring(1);

        return sanitized;
    }
}