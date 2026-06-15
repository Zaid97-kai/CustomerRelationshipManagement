using CustomerRelationshipManagement.Core.Entities;
using CustomerRelationshipManagement.Core.Enums;
using CustomerRelationshipManagement.Core.Interfaces;

namespace CustomerRelationshipManagement.MetaORM.Dialects
{
    public sealed class SqlServerDialect : IDbDialect
    {
        public string DatabaseType => "SqlServer";
        public string DefaultSchema { get; }

        public SqlServerDialect(string defaultSchema = "dbo")
        {
            DefaultSchema = defaultSchema;
        }

        // ── Identifiers ─────────────────────────────────────────────────────
        public string Q(string name) => $"[{name}]";
        public string T(string tableName) => $"[{DefaultSchema}].[{tableName}]";
        public string T(string schema, string tableName) => $"[{schema}].[{tableName}]";

        // ── Types ────────────────────────────────────────────────────────────
        public string GuidType => "UNIQUEIDENTIFIER";
        public string BoolType => "BIT";
        public string DateTimeType => "DATETIME2";
        public string TextType => "NVARCHAR(MAX)";
        public string IntType => "INT";
        public string BigIntType => "BIGINT";

        public string GetStringType(int? maxLength) =>
            maxLength.HasValue && maxLength.Value > 0 && maxLength.Value <= 8000
                ? $"NVARCHAR({maxLength.Value})"
                : "NVARCHAR(MAX)";

        public string GetColumnType(MetaField field) => field.Type switch
        {
            FieldType.String  => GetStringType(field.MaxLength),
            FieldType.Int     => "INT",
            FieldType.Long    => "BIGINT",
            FieldType.Decimal => $"DECIMAL({field.Precision ?? 18}, {field.Scale ?? 2})",
            FieldType.Bool    => "BIT",
            FieldType.DateTime => "DATETIME2",
            FieldType.Date    => "DATE",
            FieldType.Time    => "TIME",
            FieldType.Guid    => "UNIQUEIDENTIFIER",
            FieldType.Json    => "NVARCHAR(MAX)",
            FieldType.Money   => "DECIMAL(19,4)",
            FieldType.Email   => "NVARCHAR(255)",
            FieldType.Url     => "NVARCHAR(500)",
            FieldType.Phone   => "NVARCHAR(50)",
            FieldType.Color   => "NVARCHAR(7)",
            FieldType.Enum    => "NVARCHAR(200)",
            FieldType.Binary  => "VARBINARY(MAX)",
            FieldType.Reference => "UNIQUEIDENTIFIER",
            _ => "NVARCHAR(MAX)"
        };

        // ── Expressions ──────────────────────────────────────────────────────
        public string NewGuidExpression => "NEWID()";
        public string UtcNowExpression  => "GETUTCDATE()";
        public string BoolLiteral(bool value) => value ? "1" : "0";
        public string SerialPrimaryKey => "INT IDENTITY(1,1) PRIMARY KEY";

        // ── FK ───────────────────────────────────────────────────────────────
        public string InlineForeignKey(string refTable, string refColumn) =>
            $"FOREIGN KEY REFERENCES {T(refTable)}({Q(refColumn)})";

        // ── DDL ──────────────────────────────────────────────────────────────
        public string BuildCreateTableIfNotExists(string tableName, IEnumerable<string> columnDefs)
        {
            var cols = string.Join(",\n    ", columnDefs);
            return $"""
            IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='{tableName}' AND xtype='U')
            BEGIN
                CREATE TABLE {T(tableName)} (
                    {cols}
                )
            END
            """;
        }

        public string BuildAddColumnIfNotExists(string tableName, string columnName, string columnDef)
        {
            return $"""
            IF NOT EXISTS (
                SELECT * FROM INFORMATION_SCHEMA.COLUMNS
                WHERE TABLE_NAME='{tableName}' AND COLUMN_NAME='{columnName}'
            )
                ALTER TABLE {T(tableName)} ADD {columnDef}
            """;
        }

        public string BuildDropColumnIfExists(string tableName, string columnName)
        {
            return $"""
            IF EXISTS (
                SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
                WHERE TABLE_NAME='{tableName}' AND COLUMN_NAME='{columnName}'
            )
            BEGIN
                ALTER TABLE {T(tableName)} DROP COLUMN {Q(columnName)};
            END
            """;
        }

        public string BuildRenameColumn(string tableName, string oldName, string newName) =>
            $"EXEC sp_rename '{T(tableName)}.{Q(oldName)}', '{newName}', 'COLUMN';";

        public string BuildCreateIndex(string tableName, string indexName,
            IEnumerable<string> columns, bool unique, string filter = null)
        {
            var u = unique ? "UNIQUE " : "";
            var cols = string.Join(", ", columns.Select(Q));
            var where = string.IsNullOrEmpty(filter) ? "" : $" WHERE {filter}";
            return $"CREATE {u}INDEX IF NOT EXISTS {Q(indexName)} ON {T(tableName)} ({cols}){where};";
        }

        public string BuildDropIndex(string tableName, string indexName) =>
            $"DROP INDEX IF EXISTS {Q(indexName)} ON {T(tableName)};";

        public string BuildAddForeignKey(string tableName, string constraintName,
            string column, string refTable, string refColumn) =>
            $"""
            ALTER TABLE {T(tableName)}
            ADD CONSTRAINT {Q(constraintName)}
            FOREIGN KEY ({Q(column)}) REFERENCES {T(refTable)}({Q(refColumn)});
            """;

        public string BuildDropForeignKeyByColumn(string tableName, string columnName) =>
            $"""
            DECLARE @cn NVARCHAR(200)
            SELECT TOP 1 @cn = fk.name
            FROM sys.foreign_keys fk
            INNER JOIN sys.foreign_key_columns fkc ON fk.object_id = fkc.constraint_object_id
            INNER JOIN sys.columns c ON fkc.parent_object_id = c.object_id AND fkc.parent_column_id = c.column_id
            WHERE OBJECT_NAME(fk.parent_object_id) = '{tableName}' AND c.name = '{columnName}'
            IF @cn IS NOT NULL
                EXEC('ALTER TABLE {T(tableName)} DROP CONSTRAINT [' + @cn + ']')
            """;

        // ── DML ──────────────────────────────────────────────────────────────
        public string BuildInsertReturningId(string tableName,
            IEnumerable<string> columns, IEnumerable<string> valueParams)
        {
            var cols = string.Join(", ", columns.Select(Q));
            var vals = string.Join(", ", valueParams);
            return $"""
            INSERT INTO {T(tableName)} ({cols})
            OUTPUT INSERTED.{Q("Id")}
            VALUES ({vals});
            """;
        }

        public string BuildPaginationSuffix(int limit, int offset, string orderBy)
        {
            var ob = string.IsNullOrEmpty(orderBy) ? "(SELECT NULL)" : orderBy;
            return $" ORDER BY {ob} OFFSET {offset} ROWS FETCH NEXT {limit} ROWS ONLY";
        }

        public string BuildInClause(string quotedColumn, string paramName)
            => $"{quotedColumn} IN @{paramName}";
    }
}
