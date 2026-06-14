using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace CustomerRelationshipManagement.Core.Entities
{
    /// <summary>
    /// Представляет мета-сущность (таблицу в БД)
    /// </summary>
    public class MetaEntity
    {
        public Guid Id { get; set; }

        /// <summary>
        /// Имя сущности в PascalCase (например, "Product", "CustomerOrder")
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Имя таблицы в БД (snake_case или camelCase, например "products")
        /// </summary>
        public string TableName { get; set; }

        /// <summary>
        /// Отображаемое имя для UI (например, "Товары")
        /// </summary>
        public string DisplayName { get; set; }

        /// <summary>
        /// Описание сущности
        /// </summary>
        public string Description { get; set; }

        /// <summary>
        /// Список полей сущности
        /// </summary>
        public List<MetaField>? Fields { get; set; } = new();

        /// <summary>
        /// Список индексов
        /// </summary>
        public List<MetaIndex> Indexes { get; set; } = new();

        /// <summary>
        /// Версия схемы (для миграций)
        /// </summary>
        public int SchemaVersion { get; set; } = 1;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }

        /// <summary>
        /// Имя поля (String), которое используется как отображаемое значение в reference-полях других сущностей
        /// </summary>
        public string DisplayValueFieldName { get; set; }

        /// <summary>
        /// Включено ли мягкое удаление (IsDeleted флаг)
        /// </summary>
        public bool EnableSoftDelete { get; set; } = true;

        /// <summary>
        /// Включено ли аудирование (CreatedBy, UpdatedBy)
        /// </summary>
        public bool EnableAudit { get; set; } = true;

        [JsonIgnore]
        public bool IsSystemEntity => Name.StartsWith("__");

        public MetaEntity Clone()
        {
            return new MetaEntity
            {
                Id = Id,
                Name = Name,
                TableName = TableName,
                DisplayName = DisplayName,
                Description = Description,
                Fields = Fields.Select(f => f.Clone()).ToList(),
                Indexes = Indexes.Select(i => i.Clone()).ToList(),
                SchemaVersion = SchemaVersion,
                CreatedAt = CreatedAt,
                UpdatedAt = UpdatedAt,
                EnableSoftDelete = EnableSoftDelete,
                EnableAudit = EnableAudit,
                DisplayValueFieldName = DisplayValueFieldName,
            };
        }
    }
}
