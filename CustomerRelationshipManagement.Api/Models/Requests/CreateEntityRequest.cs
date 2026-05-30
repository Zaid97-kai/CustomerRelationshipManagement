using System.ComponentModel.DataAnnotations;

namespace CustomerRelationshipManagement.Api.Models.Requests
{
    /// <summary>
    /// Запрос на создание новой сущности
    /// </summary>
    public class CreateEntityRequest
    {
        [Required(ErrorMessage = "Имя сущности обязательно")]
        [RegularExpression(@"^[A-Za-z][A-Za-z0-9_]*$",
            ErrorMessage = "Имя должно начинаться с буквы и содержать только буквы, цифры и подчеркивания")]
        public string Name { get; set; }

        [Required(ErrorMessage = "Имя таблицы обязательно")]
        [RegularExpression(@"^[a-z][a-z0-9_]*$",
            ErrorMessage = "Имя таблицы должно быть в нижнем регистре")]
        public string TableName { get; set; }

        public string? DisplayName { get; set; }
        public string? Description { get; set; }

        public bool EnableSoftDelete { get; set; } = true;
        public bool EnableAudit { get; set; } = true;

        [Required(ErrorMessage = "Хотя бы одно поле обязательно")]
        [MinLength(1, ErrorMessage = "Хотя бы одно поле обязательно")]
        public List<CreateFieldRequest> Fields { get; set; } = new();
    }
}
