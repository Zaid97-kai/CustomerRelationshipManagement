using CustomerRelationshipManagement.Core.Enums;

namespace CustomerRelationshipManagement.Core.Entities
{
    /// <summary>
    /// Представляет поле сущности (колонку в таблице)
    /// </summary>
    public class MetaField
    {
        public Guid Id { get; set; }
        public Guid EntityId { get; set; }

        /// <summary>
        /// Имя свойства в C# классе (PascalCase)
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Имя колонки в БД (snake_case)
        /// </summary>
        public string ColumnName { get; set; }

        /// <summary>
        /// Тип данных поля
        /// </summary>
        public FieldType Type { get; set; }

        /// <summary>
        /// Является ли поле первичным ключом
        /// </summary>
        public bool IsPrimaryKey { get; set; }

        /// <summary>
        /// Является ли поле внешним ключом
        /// </summary>
        public bool IsForeignKey { get; set; }

        /// <summary>
        /// Если IsForeignKey = true, ссылается на какую сущность
        /// </summary>
        public string ReferenceEntityName { get; set; }

        /// <summary>
        /// Может ли поле быть null
        /// </summary>
        public bool IsNullable { get; set; }

        /// <summary>
        /// Максимальная длина (для строк)
        /// </summary>
        public int? MaxLength { get; set; }

        /// <summary>
        /// Значение по умолчанию
        /// </summary>
        public string DefaultValue { get; set; }

        /// <summary>
        /// Точность для Decimal (общее количество цифр)
        /// </summary>
        public int? Precision { get; set; }

        /// <summary>
        /// Масштаб для Decimal (цифр после запятой)
        /// </summary>
        public int? Scale { get; set; }

        /// <summary>
        /// Уникальное ли поле
        /// </summary>
        public bool IsUnique { get; set; }

        /// <summary>
        /// Индексируемое ли поле
        /// </summary>
        public bool IsIndexed { get; set; }

        /// <summary>
        /// Отображаемое имя для UI
        /// </summary>
        public string DisplayName { get; set; }

        /// <summary>
        /// Порядок отображения в формах
        /// </summary>
        public int DisplayOrder { get; set; }

        /// <summary>
        /// Регулярное выражение для валидации (для строк)
        /// </summary>
        public string ValidationRegex { get; set; }

        /// <summary>
        /// Минимальное значение (для чисел и дат)
        /// </summary>
        public object MinValue { get; set; }

        /// <summary>
        /// Максимальное значение (для чисел и дат)
        /// </summary>
        public object MaxValue { get; set; }

        /// <summary>
        /// Список допустимых значений (для Enum-like полей)
        /// </summary>
        public List<string>? AllowedValues { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public string Description { get; set; }

        public MetaField Clone()
        {
            return new MetaField
            {
                Id = Id,
                EntityId = EntityId,
                Name = Name,
                ColumnName = ColumnName,
                Type = Type,
                IsPrimaryKey = IsPrimaryKey,
                IsForeignKey = IsForeignKey,
                ReferenceEntityName = ReferenceEntityName,
                IsNullable = IsNullable,
                MaxLength = MaxLength,
                DefaultValue = DefaultValue,
                Precision = Precision,
                Scale = Scale,
                IsUnique = IsUnique,
                IsIndexed = IsIndexed,
                DisplayName = DisplayName,
                DisplayOrder = DisplayOrder,
                ValidationRegex = ValidationRegex,
                MinValue = MinValue,
                MaxValue = MaxValue,
                AllowedValues = AllowedValues?.ToList(),
                CreatedAt = CreatedAt
            };
        }
    }
}
