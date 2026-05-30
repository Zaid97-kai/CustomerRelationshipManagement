using CustomerRelationshipManagement.Core.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CustomerRelationshipManagement.Core.ValueObjects
{
    /// <summary>
    /// Снимок схемы сущности для сравнения при миграциях
    /// </summary>
    public class EntitySchema
    {
        public Guid EntityId { get; set; }
        public string EntityName { get; set; }
        public int Version { get; set; }
        public Dictionary<string, DbColumnDefinition> Columns { get; set; } = new();
        public List<string> PrimaryKeyColumns { get; set; } = new();
        public List<string> UniqueConstraints { get; set; } = new();
        public Dictionary<string, List<string>> Indexes { get; set; } = new();
        public DateTime SnapshotDate { get; set; }

        public static EntitySchema FromMetaEntity(MetaEntity entity)
        {
            var schema = new EntitySchema
            {
                EntityId = entity.Id,
                EntityName = entity.TableName,
                Version = entity.SchemaVersion,
                SnapshotDate = DateTime.UtcNow,
                Columns = new Dictionary<string, DbColumnDefinition>(),
                PrimaryKeyColumns = new List<string>(),
                UniqueConstraints = new List<string>()
            };

            foreach (var field in entity.Fields)
            {
                schema.Columns[field.ColumnName] = DbColumnDefinition.FromMetaField(field);

                if (field.IsPrimaryKey)
                    schema.PrimaryKeyColumns.Add(field.ColumnName);

                if (field.IsUnique)
                    schema.UniqueConstraints.Add(field.ColumnName);
            }

            foreach (var index in entity.Indexes)
            {
                schema.Indexes[index.Name] = index.FieldNames;
            }

            return schema;
        }
    }
}
