using CustomerRelationshipManagement.Core.Entities;

namespace CustomerRelationshipManagement.Core.Interfaces
{
    /// <summary>
    /// Encapsulates all database-specific SQL syntax differences so the rest of the
    /// codebase is database-agnostic.  Implementations: SqlServerDialect, PostgreSqlDialect.
    /// </summary>
    public interface IDbDialect
    {
        /// <summary>"SqlServer" or "PostgreSql"</summary>
        string DatabaseType { get; }

        /// <summary>Default schema name ("dbo" / "public")</summary>
        string DefaultSchema { get; }

        // ── Identifier quoting ──────────────────────────────────────────────
        /// <summary>Quote a single identifier: [Name] vs "Name"</summary>
        string Q(string name);

        /// <summary>Quote schema.table using DefaultSchema</summary>
        string T(string tableName);

        /// <summary>Quote schema.table using explicit schema</summary>
        string T(string schema, string tableName);

        // ── Column type names ───────────────────────────────────────────────
        string GuidType { get; }
        string BoolType { get; }
        string DateTimeType { get; }
        string TextType { get; }
        string IntType { get; }
        string BigIntType { get; }

        /// <summary>Variable-length string: NVARCHAR(n)/NVARCHAR(MAX) vs VARCHAR(n)/TEXT</summary>
        string GetStringType(int? maxLength);

        /// <summary>Map a MetaField to its SQL column type string</summary>
        string GetColumnType(MetaField field);

        // ── SQL expressions ─────────────────────────────────────────────────
        /// <summary>NEWID() vs gen_random_uuid()</summary>
        string NewGuidExpression { get; }

        /// <summary>GETUTCDATE() vs NOW()</summary>
        string UtcNowExpression { get; }

        /// <summary>Boolean literal: 1/0 vs TRUE/FALSE</summary>
        string BoolLiteral(bool value);

        /// <summary>Auto-increment PK type for history tables: INT IDENTITY(1,1) PRIMARY KEY vs SERIAL PRIMARY KEY</summary>
        string SerialPrimaryKey { get; }

        // ── Inline FK clause (appended after column def) ────────────────────
        /// <summary>FOREIGN KEY REFERENCES [schema].[table]([col]) vs REFERENCES "schema"."table"("col")</summary>
        string InlineForeignKey(string refTable, string refColumn);

        // ── DDL builders ────────────────────────────────────────────────────
        string BuildCreateTableIfNotExists(string tableName, IEnumerable<string> columnDefs);
        string BuildAddColumnIfNotExists(string tableName, string columnName, string columnDef);
        string BuildDropColumnIfExists(string tableName, string columnName);
        string BuildRenameColumn(string tableName, string oldName, string newName);
        string BuildCreateIndex(string tableName, string indexName, IEnumerable<string> columns, bool unique, string filter = null);
        string BuildDropIndex(string tableName, string indexName);
        string BuildAddForeignKey(string tableName, string constraintName, string column, string refTable, string refColumn);
        string BuildDropForeignKeyByColumn(string tableName, string columnName);

        // ── DML builders ────────────────────────────────────────────────────
        /// <summary>Full INSERT statement that returns the new row's Id</summary>
        string BuildInsertReturningId(string tableName, IEnumerable<string> columns, IEnumerable<string> valueParams);

        /// <summary>Pagination suffix appended to a SELECT: ORDER BY … OFFSET/FETCH vs LIMIT/OFFSET</summary>
        string BuildPaginationSuffix(int limit, int offset, string orderBy);

        /// <summary>
        /// IN clause for a list parameter. SQL Server: "col IN @param"; PostgreSQL: "col = ANY(@param)".
        /// For PostgreSQL, pass the parameter value as T[] (array), not List&lt;T&gt;.
        /// </summary>
        string BuildInClause(string quotedColumn, string paramName);
    }
}
