using CustomerRelationshipManagement.Core.Entities;
using CustomerRelationshipManagement.Core.Enums;

namespace CustomerRelationshipManagement.Core.ValueObjects
{
    /// <summary>
    /// Определение колонки БД
    /// </summary>
    /// <summary>
    /// Определение колонки базы данных
    /// </summary>
    public class DbColumnDefinition
    {
        /// <summary>Имя колонки</summary>
        public string ColumnName { get; set; }

        /// <summary>Тип поля (мета)</summary>
        public FieldType Type { get; set; }

        /// <summary>SQL тип (например, NVARCHAR(255))</summary>
        public string SqlType { get; set; }

        /// <summary>Может ли быть NULL</summary>
        public bool IsNullable { get; set; }

        /// <summary>Значение по умолчанию</summary>
        public string DefaultValue { get; set; }

        /// <summary>Максимальная длина (для строк)</summary>
        public int? MaxLength { get; set; }

        /// <summary>Точность (для decimal)</summary>
        public int? Precision { get; set; }

        /// <summary>Масштаб (для decimal)</summary>
        public int? Scale { get; set; }

        /// <summary>Является ли первичным ключом</summary>
        public bool IsPrimaryKey { get; set; }

        /// <summary>Является ли уникальным</summary>
        public bool IsUnique { get; set; }

        public static DbColumnDefinition FromMetaField(MetaField field)
        {
            return new DbColumnDefinition
            {
                ColumnName = field.ColumnName,
                Type = field.Type,
                SqlType = GetSqlTypeFromField(field),
                IsNullable = field.IsNullable,
                DefaultValue = field.DefaultValue,
                MaxLength = field.MaxLength,
                Precision = field.Precision,
                Scale = field.Scale,
                IsPrimaryKey = field.IsPrimaryKey,
                IsUnique = field.IsUnique
            };
        }

        private static string GetSqlTypeFromField(MetaField field)
        {
            return field.Type switch
            {
                FieldType.String => field.MaxLength.HasValue && field.MaxLength > 0 && field.MaxLength <= 8000
                    ? $"NVARCHAR({field.MaxLength})"
                    : "NVARCHAR(MAX)",
                FieldType.Int => "INT",
                FieldType.Long => "BIGINT",
                FieldType.Decimal => $"DECIMAL({field.Precision ?? 18}, {field.Scale ?? 2})",
                FieldType.Bool => "BIT",
                FieldType.DateTime => "DATETIME2",
                FieldType.Date => "DATE",
                FieldType.Time => "TIME",
                FieldType.Guid => "UNIQUEIDENTIFIER",
                FieldType.Json => "NVARCHAR(MAX)",
                FieldType.Money => "DECIMAL(19,4)",
                FieldType.Email => "NVARCHAR(255)",
                FieldType.Url => "NVARCHAR(500)",
                FieldType.Phone => "NVARCHAR(50)",
                FieldType.Color => "NVARCHAR(7)",
                FieldType.Enum => "NVARCHAR(200)",
                FieldType.Binary => "VARBINARY(MAX)",
                _ => "NVARCHAR(MAX)"
            };
        }
    }
}
