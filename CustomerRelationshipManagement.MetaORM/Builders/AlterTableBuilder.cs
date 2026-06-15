using CustomerRelationshipManagement.Core.Entities;
using CustomerRelationshipManagement.Core.Enums;
using CustomerRelationshipManagement.Core.Interfaces;
using CustomerRelationshipManagement.MetaORM.Migrators;
using System.Text;

namespace CustomerRelationshipManagement.MetaORM.Builders
{
    /// <summary>
    /// Builds ALTER TABLE / index DDL statements using the injected IDbDialect
    /// so the same class works for both SQL Server and PostgreSQL.
    /// </summary>
    public class AlterTableBuilder
    {
        private readonly IDbDialect _d;

        public AlterTableBuilder(IDbDialect dialect)
        {
            _d = dialect;
        }

        public string BuildAddColumn(string tableName, MetaField field) =>
            $"ALTER TABLE {_d.T(tableName)} ADD {ColumnDef(field)};";

        public string BuildDropColumnIfExists(string tableName, string columnName) =>
            _d.BuildDropColumnIfExists(tableName, columnName);

        public string BuildAlterColumn(string tableName, MetaField field)
        {
            var sqlType = _d.GetColumnType(field);
            var nullable = field.IsNullable ? "NULL" : "NOT NULL";
            return $"ALTER TABLE {_d.T(tableName)} ALTER COLUMN {_d.Q(field.ColumnName)} {sqlType} {nullable};";
        }

        public string BuildRenameColumn(string tableName, string oldName, string newName) =>
            _d.BuildRenameColumn(tableName, oldName, newName);

        public string BuildAddPrimaryKey(string tableName, List<string> columns)
        {
            var cols = string.Join(", ", columns.Select(_d.Q));
            return $"ALTER TABLE {_d.T(tableName)} ADD CONSTRAINT {_d.Q($"PK_{tableName}")} PRIMARY KEY ({cols});";
        }

        public string BuildDropConstraint(string tableName, string constraintName) =>
            $"ALTER TABLE {_d.T(tableName)} DROP CONSTRAINT {_d.Q(constraintName)};";

        public string BuildAddUniqueConstraint(string tableName, string constraintName, List<string> columns)
        {
            var cols = string.Join(", ", columns.Select(_d.Q));
            return $"ALTER TABLE {_d.T(tableName)} ADD CONSTRAINT {_d.Q(constraintName)} UNIQUE ({cols});";
        }

        public string BuildAddForeignKey(string tableName, string constraintName,
            string columnName, string referencedTable, string referencedColumn) =>
            _d.BuildAddForeignKey(tableName, constraintName, columnName, referencedTable, referencedColumn);

        public string BuildAddIndex(string tableName, string indexName, List<string> columns, bool isUnique = false) =>
            _d.BuildCreateIndex(tableName, indexName, columns, isUnique);

        public string BuildDropIndex(string tableName, string indexName) =>
            _d.BuildDropIndex(tableName, indexName);

        public List<string> BuildMigrationScripts(string tableName, SchemaDiff diff)
        {
            var scripts = new List<string>();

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

            foreach (var column in diff.RemovedColumns)
                scripts.Add($"-- WARNING: destructive! {BuildDropColumnIfExists(tableName, column.ColumnName)}");

            return scripts;
        }

        // ── Helper ────────────────────────────────────────────────────────────

        private string ColumnDef(MetaField field)
        {
            var sqlType = _d.GetColumnType(field);
            var nullable = field.IsNullable ? "NULL" : "NOT NULL";
            var def = string.IsNullOrEmpty(field.DefaultValue) ? "" : $" DEFAULT {field.DefaultValue}";
            return $"{_d.Q(field.ColumnName)} {sqlType} {nullable}{def}";
        }
    }
}
