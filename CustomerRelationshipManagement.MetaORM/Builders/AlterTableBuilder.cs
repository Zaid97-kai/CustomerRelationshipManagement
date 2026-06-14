using CustomerRelationshipManagement.Core.Entities;
using CustomerRelationshipManagement.Core.Enums;
using CustomerRelationshipManagement.MetaORM.Migrators;
using System.Text;

namespace CustomerRelationshipManagement.MetaORM.Builders
{
    /// <summary>
    /// Построитель ALTER TABLE запросов для миграций
    /// </summary>
    public class AlterTableBuilder
    {
        private readonly string _schema;

        public AlterTableBuilder(string schema = "dbo")
        {
            _schema = schema;
        }

        /// <summary>Построить ADD COLUMN запрос</summary>
        public string BuildAddColumn(string tableName, MetaField field)
        {
            var columnDef = BuildColumnDefinition(field);
            return $"ALTER TABLE [{_schema}].[{tableName}] ADD {columnDef};";
        }

        /// <summary>Построить ADD MULTIPLE COLUMNS запрос</summary>
        public string BuildAddColumns(string tableName, List<MetaField> fields)
        {
            var sb = new StringBuilder();
            foreach (var field in fields)
            {
                sb.AppendLine($"ALTER TABLE [{_schema}].[{tableName}] ADD {BuildColumnDefinition(field)};");
            }
            return sb.ToString();
        }

        /// <summary>Построить DROP COLUMN запрос</summary>
        public string BuildDropColumn(string tableName, string columnName)
        {
            return $"ALTER TABLE [{_schema}].[{tableName}] DROP COLUMN [{columnName}];";
        }

        /// <summary>Построить DROP COLUMN с проверкой существования</summary>
        public string BuildDropColumnIfExists(string tableName, string columnName)
        {
            return $"""
            IF EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS 
                       WHERE TABLE_NAME = '{tableName}' AND COLUMN_NAME = '{columnName}')
            BEGIN
                ALTER TABLE [{_schema}].[{tableName}] DROP COLUMN [{columnName}];
            END
            """;
        }

        /// <summary>Построить ALTER COLUMN запрос</summary>
        public string BuildAlterColumn(string tableName, MetaField field)
        {
            var sqlType = GetSqlType(field);
            var nullable = field.IsNullable ? "NULL" : "NOT NULL";

            return $"ALTER TABLE [{_schema}].[{tableName}] ALTER COLUMN [{field.ColumnName}] {sqlType} {nullable};";
        }

        /// <summary>Построить RENAME COLUMN запрос</summary>
        public string BuildRenameColumn(string tableName, string oldName, string newName)
        {
            return $"EXEC sp_rename '[{_schema}].[{tableName}].[{oldName}]', '{newName}', 'COLUMN';";
        }

        /// <summary>Построить ADD CONSTRAINT запрос</summary>
        public string BuildAddPrimaryKey(string tableName, List<string> columns)
        {
            var columnsStr = string.Join(", ", columns.Select(c => $"[{c}]"));
            return $"ALTER TABLE [{_schema}].[{tableName}] ADD CONSTRAINT [PK_{tableName}] PRIMARY KEY ({columnsStr});";
        }

        /// <summary>Построить DROP CONSTRAINT запрос</summary>
        public string BuildDropConstraint(string tableName, string constraintName)
        {
            return $"ALTER TABLE [{_schema}].[{tableName}] DROP CONSTRAINT [{constraintName}];";
        }

        /// <summary>Построить ADD UNIQUE CONSTRAINT запрос</summary>
        public string BuildAddUniqueConstraint(string tableName, string constraintName, List<string> columns)
        {
            var columnsStr = string.Join(", ", columns.Select(c => $"[{c}]"));
            return $"ALTER TABLE [{_schema}].[{tableName}] ADD CONSTRAINT [{constraintName}] UNIQUE ({columnsStr});";
        }

        /// <summary>Построить ADD FOREIGN KEY запрос</summary>
        public string BuildAddForeignKey(string tableName, string constraintName,
            string columnName, string referencedTable, string referencedColumn)
        {
            return $"""
            ALTER TABLE [{_schema}].[{tableName}] 
            ADD CONSTRAINT [{constraintName}] 
            FOREIGN KEY ([{columnName}]) 
            REFERENCES [{_schema}].[{referencedTable}]([{referencedColumn}]);
            """;
        }

        /// <summary>Построить ADD INDEX запрос (не ALTER, но часто вместе)</summary>
        public string BuildAddIndex(string tableName, string indexName, List<string> columns, bool isUnique = false)
        {
            var unique = isUnique ? "UNIQUE " : "";
            var columnsStr = string.Join(", ", columns.Select(c => $"[{c}]"));
            return $"CREATE {unique}INDEX [{indexName}] ON [{_schema}].[{tableName}] ({columnsStr});";
        }

        /// <summary>Построить схему миграции из изменений</summary>
        public List<string> BuildMigrationScripts(string tableName, SchemaDiff diff)
        {
            var scripts = new List<string>();

            // Добавление колонок
            foreach (var column in diff.AddedColumns)
            {
                var field = new MetaField
                {
                    ColumnName = column.ColumnName,
                    Type = column.Type,
                    IsNullable = column.IsNullable,
                    MaxLength = column.MaxLength,
                    Precision = column.Precision,
                    Scale = column.Scale,
                    DefaultValue = column.DefaultValue
                };
                scripts.Add(BuildAddColumn(tableName, field));
            }

            // Изменение колонок
            foreach (var change in diff.ModifiedColumns)
            {
                var field = new MetaField
                {
                    ColumnName = change.NewColumn.ColumnName,
                    Type = change.NewColumn.Type,
                    IsNullable = change.NewColumn.IsNullable,
                    MaxLength = change.NewColumn.MaxLength,
                    Precision = change.NewColumn.Precision,
                    Scale = change.NewColumn.Scale
                };
                scripts.Add(BuildAlterColumn(tableName, field));
            }

            // Удаление колонок (с комментарием, что деструктивно)
            foreach (var column in diff.RemovedColumns)
            {
                scripts.Add($"-- WARNING: Destructive operation! {BuildDropColumnIfExists(tableName, column.ColumnName)}");
            }

            return scripts;
        }

        private string BuildColumnDefinition(MetaField field)
        {
            var sqlType = GetSqlType(field);
            var nullable = field.IsNullable ? "NULL" : "NOT NULL";
            var defaultValue = string.IsNullOrEmpty(field.DefaultValue)
                ? ""
                : $" DEFAULT {field.DefaultValue}";

            return $"[{field.ColumnName}] {sqlType} {nullable}{defaultValue}";
        }

        private string GetSqlType(MetaField field)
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
                FieldType.Reference => "UNIQUEIDENTIFIER",
                _ => "NVARCHAR(MAX)"
            };
        }

        /// <summary>Построить DROP INDEX запрос</summary>
        public string BuildDropIndex(string tableName, string indexName)
        {
            return $"DROP INDEX IF EXISTS [{indexName}] ON [{_schema}].[{tableName}];";
        }
    }
}
