using CustomerRelationshipManagement.Core.Entities;
using CustomerRelationshipManagement.Core.Enums;
using CustomerRelationshipManagement.Core.Interfaces;

namespace CustomerRelationshipManagement.MetaORM.Dialects
{
    public sealed class PostgreSqlDialect : IDbDialect
    {
        public string DatabaseType => "PostgreSql";
        public string DefaultSchema { get; }

        public PostgreSqlDialect(string defaultSchema = "public")
        {
            DefaultSchema = defaultSchema;
        }

        // ── Identifiers ─────────────────────────────────────────────────────
        public string Q(string name) => $"\"{name}\"";
        public string T(string tableName) => $"\"{DefaultSchema}\".\"{tableName}\"";
        public string T(string schema, string tableName) => $"\"{schema}\".\"{tableName}\"";

        // ── Types ────────────────────────────────────────────────────────────
        public string GuidType => "UUID";
        public string BoolType => "BOOLEAN";
        public string DateTimeType => "TIMESTAMP";
        public string TextType => "TEXT";
        public string IntType => "INTEGER";
        public string BigIntType => "BIGINT";

        public string GetStringType(int? maxLength) =>
            maxLength.HasValue && maxLength.Value > 0 ? $"VARCHAR({maxLength.Value})" : "TEXT";

        public string GetColumnType(MetaField field) => field.Type switch
        {
            FieldType.String  => GetStringType(field.MaxLength),
            FieldType.Int     => "INTEGER",
            FieldType.Long    => "BIGINT",
            FieldType.Decimal => $"NUMERIC({field.Precision ?? 18}, {field.Scale ?? 2})",
            FieldType.Bool    => "BOOLEAN",
            FieldType.DateTime => "TIMESTAMP",
            FieldType.Date    => "DATE",
            FieldType.Time    => "TIME",
            FieldType.Guid    => "UUID",
            FieldType.Json    => "JSONB",
            FieldType.Money   => "NUMERIC(19,4)",
            FieldType.Email   => "VARCHAR(255)",
            FieldType.Url     => "VARCHAR(500)",
            FieldType.Phone   => "VARCHAR(50)",
            FieldType.Color   => "VARCHAR(7)",
            FieldType.Enum    => "VARCHAR(200)",
            FieldType.Binary  => "BYTEA",
            FieldType.Reference => "UUID",
            _ => "TEXT"
        };

        // ── Expressions ──────────────────────────────────────────────────────
        public string NewGuidExpression => "gen_random_uuid()";
        public string UtcNowExpression  => "NOW()";
        public string BoolLiteral(bool value) => value ? "TRUE" : "FALSE";
        public string SerialPrimaryKey => "SERIAL PRIMARY KEY";

        // ── FK ───────────────────────────────────────────────────────────────
        public string InlineForeignKey(string refTable, string refColumn) =>
            $"REFERENCES {T(refTable)}({Q(refColumn)})";

        // ── DDL ──────────────────────────────────────────────────────────────
        public string BuildCreateTableIfNotExists(string tableName, IEnumerable<string> columnDefs)
        {
            var cols = string.Join(",\n    ", columnDefs);
            return $"""
            CREATE TABLE IF NOT EXISTS {T(tableName)} (
                {cols}
            );
            """;
        }

        // PostgreSQL 9.6+ supports IF NOT EXISTS on ADD COLUMN
        public string BuildAddColumnIfNotExists(string tableName, string columnName, string columnDef) =>
            $"ALTER TABLE {T(tableName)} ADD COLUMN IF NOT EXISTS {columnDef};";

        public string BuildDropColumnIfExists(string tableName, string columnName) =>
            $"ALTER TABLE {T(tableName)} DROP COLUMN IF EXISTS {Q(columnName)};";

        public string BuildRenameColumn(string tableName, string oldName, string newName) =>
            $"ALTER TABLE {T(tableName)} RENAME COLUMN {Q(oldName)} TO {Q(newName)};";

        public string BuildCreateIndex(string tableName, string indexName,
            IEnumerable<string> columns, bool unique, string filter = null)
        {
            var u = unique ? "UNIQUE " : "";
            var cols = string.Join(", ", columns.Select(Q));
            var where = string.IsNullOrEmpty(filter) ? "" : $" WHERE {filter}";
            return $"CREATE {u}INDEX IF NOT EXISTS {Q(indexName)} ON {T(tableName)} ({cols}){where};";
        }

        // In PostgreSQL, DROP INDEX is schema-global (no ON table)
        public string BuildDropIndex(string tableName, string indexName) =>
            $"DROP INDEX IF EXISTS {Q(indexName)};";

        public string BuildAddForeignKey(string tableName, string constraintName,
            string column, string refTable, string refColumn) =>
            $"""
            ALTER TABLE {T(tableName)}
            ADD CONSTRAINT {Q(constraintName)}
            FOREIGN KEY ({Q(column)}) REFERENCES {T(refTable)}({Q(refColumn)});
            """;

        public string BuildDropForeignKeyByColumn(string tableName, string columnName) =>
            $"""
            DO $$
            DECLARE v_cn TEXT;
            BEGIN
                SELECT tc.constraint_name INTO v_cn
                FROM information_schema.table_constraints tc
                JOIN information_schema.key_column_usage kcu
                    ON tc.constraint_name = kcu.constraint_name
                   AND tc.table_schema   = kcu.table_schema
                WHERE tc.table_schema    = '{DefaultSchema}'
                  AND tc.table_name      = '{tableName}'
                  AND kcu.column_name    = '{columnName}'
                  AND tc.constraint_type = 'FOREIGN KEY'
                LIMIT 1;
                IF v_cn IS NOT NULL THEN
                    EXECUTE format('ALTER TABLE {T(tableName)} DROP CONSTRAINT %I', v_cn);
                END IF;
            END $$;
            """;

        // ── DML ──────────────────────────────────────────────────────────────
        public string BuildInsertReturningId(string tableName,
            IEnumerable<string> columns, IEnumerable<string> valueParams)
        {
            var cols = string.Join(", ", columns.Select(Q));
            var vals = string.Join(", ", valueParams);
            return $"""
            INSERT INTO {T(tableName)} ({cols})
            VALUES ({vals})
            RETURNING {Q("Id")};
            """;
        }

        public string BuildPaginationSuffix(int limit, int offset, string orderBy)
        {
            var ob = string.IsNullOrEmpty(orderBy) ? "" : $" ORDER BY {orderBy}";
            return $"{ob} LIMIT {limit} OFFSET {offset}";
        }

        public string BuildInClause(string quotedColumn, string paramName)
            => $"{quotedColumn} = ANY(@{paramName})";
    }
}
