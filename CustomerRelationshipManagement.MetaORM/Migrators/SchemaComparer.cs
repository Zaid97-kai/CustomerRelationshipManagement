using CustomerRelationshipManagement.Core.ValueObjects;

namespace CustomerRelationshipManagement.MetaORM.Migrators
{
    /// <summary>
    /// Сравнивает две схемы и возвращает изменения
    /// </summary>
    public class SchemaComparer
    {
        public static SchemaDiff Compare(EntitySchema oldSchema, EntitySchema newSchema)
        {
            var diff = new SchemaDiff();

            // Находим добавленные колонки
            foreach (var newColumn in newSchema.Columns)
            {
                if (!oldSchema.Columns.ContainsKey(newColumn.Key))
                {
                    diff.AddedColumns.Add(newColumn.Value);
                }
            }

            // Находим удаленные колонки
            foreach (var oldColumn in oldSchema.Columns)
            {
                if (!newSchema.Columns.ContainsKey(oldColumn.Key))
                {
                    diff.RemovedColumns.Add(oldColumn.Value);
                }
            }

            // Находим измененные колонки
            foreach (var oldColumn in oldSchema.Columns)
            {
                if (newSchema.Columns.TryGetValue(oldColumn.Key, out var newColumn))
                {
                    var columnChanges = CompareColumns(oldColumn.Value, newColumn);
                    if (columnChanges.HasChanges)
                    {
                        diff.ModifiedColumns.Add(columnChanges);
                    }
                }
            }

            // Находим изменения в индексах
            diff.AddedIndexes = newSchema.Indexes.Keys.Except(oldSchema.Indexes.Keys).ToList();
            diff.RemovedIndexes = oldSchema.Indexes.Keys.Except(newSchema.Indexes.Keys).ToList();

            return diff;
        }

        private static ColumnChange CompareColumns(DbColumnDefinition oldCol, DbColumnDefinition newCol)
        {
            var changes = new ColumnChange
            {
                OldColumn = oldCol,
                NewColumn = newCol,
                HasChanges = false
            };

            if (oldCol.SqlType != newCol.SqlType)
            {
                changes.TypeChanged = true;
                changes.HasChanges = true;
            }

            if (oldCol.IsNullable != newCol.IsNullable)
            {
                changes.NullableChanged = true;
                changes.HasChanges = true;
            }

            if (oldCol.DefaultValue != newCol.DefaultValue)
            {
                changes.DefaultChanged = true;
                changes.HasChanges = true;
            }

            if (oldCol.MaxLength != newCol.MaxLength)
            {
                changes.LengthChanged = true;
                changes.HasChanges = true;
            }

            return changes;
        }
    }
}
