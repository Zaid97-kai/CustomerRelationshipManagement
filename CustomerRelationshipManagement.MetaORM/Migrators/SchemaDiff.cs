using CustomerRelationshipManagement.Core.ValueObjects;

namespace CustomerRelationshipManagement.MetaORM.Migrators
{
    /// <summary>
    /// Различия между двумя схемами
    /// </summary>
    public class SchemaDiff
    {
        /// <summary>Добавленные колонки</summary>
        public List<DbColumnDefinition> AddedColumns { get; set; } = new();

        /// <summary>Удаленные колонки</summary>
        public List<DbColumnDefinition> RemovedColumns { get; set; } = new();

        /// <summary>Измененные колонки</summary>
        public List<ColumnChange> ModifiedColumns { get; set; } = new();

        /// <summary>Добавленные индексы</summary>
        public List<string> AddedIndexes { get; set; } = new();

        /// <summary>Удаленные индексы</summary>
        public List<string> RemovedIndexes { get; set; } = new();

        /// <summary>Добавленные внешние ключи</summary>
        public List<ForeignKeyChange> AddedForeignKeys { get; set; } = new();

        /// <summary>Удаленные внешние ключи</summary>
        public List<string> RemovedForeignKeys { get; set; } = new();

        /// <summary>Есть ли какие-либо изменения</summary>
        public bool HasChanges => AddedColumns.Any() || RemovedColumns.Any() ||
                                  ModifiedColumns.Any() || AddedIndexes.Any() ||
                                  RemovedIndexes.Any() || AddedForeignKeys.Any() ||
                                  RemovedForeignKeys.Any();

        /// <summary>Количество изменений</summary>
        public int TotalChanges => AddedColumns.Count + RemovedColumns.Count + ModifiedColumns.Count +
                                   AddedIndexes.Count + RemovedIndexes.Count;

        public override string ToString()
        {
            var changes = new List<string>();

            if (AddedColumns.Any())
                changes.Add($"Добавлено колонок: {AddedColumns.Count}");
            if (RemovedColumns.Any())
                changes.Add($"Удалено колонок: {RemovedColumns.Count}");
            if (ModifiedColumns.Any())
                changes.Add($"Изменено колонок: {ModifiedColumns.Count}");
            if (AddedIndexes.Any())
                changes.Add($"Добавлено индексов: {AddedIndexes.Count}");
            if (RemovedIndexes.Any())
                changes.Add($"Удалено индексов: {RemovedIndexes.Count}");

            return string.Join(", ", changes);
        }
    }

    /// <summary>
    /// Изменение колонки
    /// </summary>
    public class ColumnChange
    {
        /// <summary>Старая колонка</summary>
        public DbColumnDefinition OldColumn { get; set; }

        /// <summary>Новая колонка</summary>
        public DbColumnDefinition NewColumn { get; set; }

        /// <summary>Есть ли изменения</summary>
        public bool HasChanges { get; set; }

        /// <summary>Изменился ли тип</summary>
        public bool TypeChanged { get; set; }

        /// <summary>Изменилась ли nullable</summary>
        public bool NullableChanged { get; set; }

        /// <summary>Изменилось ли значение по умолчанию</summary>
        public bool DefaultChanged { get; set; }

        /// <summary>Изменилась ли длина</summary>
        public bool LengthChanged { get; set; }

        /// <summary>Может ли изменение привести к потере данных</summary>
        public bool MayCauseDataLoss => TypeChanged || (NullableChanged && !NewColumn.IsNullable);

        public override string ToString()
        {
            var changes = new List<string>();
            if (TypeChanged) changes.Add($"тип: {OldColumn.SqlType} -> {NewColumn.SqlType}");
            if (NullableChanged) changes.Add($"nullable: {OldColumn.IsNullable} -> {NewColumn.IsNullable}");
            if (LengthChanged) changes.Add($"длина: {OldColumn.MaxLength} -> {NewColumn.MaxLength}");

            return $"{NewColumn.ColumnName}: {string.Join(", ", changes)}";
        }
    }

    /// <summary>
    /// Изменение внешнего ключа
    /// </summary>
    public class ForeignKeyChange
    {
        public string Name { get; set; }
        public string ColumnName { get; set; }
        public string ReferencedTable { get; set; }
        public string ReferencedColumn { get; set; }
    }
}
