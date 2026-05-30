using CustomerRelationshipManagement.Core.Enums;
using System.ComponentModel.DataAnnotations;

namespace CustomerRelationshipManagement.Api.Models.Requests
{
    /// <summary>
    /// Запрос на создание поля
    /// </summary>
    public class CreateFieldRequest
    {
        [Required(ErrorMessage = "Имя поля обязательно")]
        [RegularExpression(@"^[A-Za-z][A-Za-z0-9_]*$",
            ErrorMessage = "Имя должно начинаться с буквы и содержать только буквы, цифры и подчеркивания")]
        public string Name { get; set; }

        [Required(ErrorMessage = "Имя колонки обязательно")]
        [RegularExpression(@"^[a-z][a-z0-9_]*$",
            ErrorMessage = "Имя колонки должно быть в нижнем регистре")]
        public string ColumnName { get; set; }

        [Required(ErrorMessage = "Тип поля обязателен")]
        public FieldType Type { get; set; }

        public bool IsPrimaryKey { get; set; } = false;
        public bool IsForeignKey { get; set; } = false;
        public string? ReferenceEntityName { get; set; }  // nullable
        public bool IsNullable { get; set; } = false;
        public int? MaxLength { get; set; }
        public string? DefaultValue { get; set; }  // nullable
        public int? Precision { get; set; }
        public int? Scale { get; set; }
        public bool IsUnique { get; set; } = false;
        public bool IsIndexed { get; set; } = false;
        public string? DisplayName { get; set; }  // nullable
        public int DisplayOrder { get; set; } = 0;
        public string? ValidationRegex { get; set; }  // nullable
        public List<string>? AllowedValues { get; set; }  // nullable
    }
}
