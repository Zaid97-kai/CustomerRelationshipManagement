using CustomerRelationshipManagement.Core.Entities;
using CustomerRelationshipManagement.Core.Enums;
using CustomerRelationshipManagement.Core.Interfaces;
using System.Text;

namespace CustomerRelationshipManagement.MetaORM.Builders
{
    /// <summary>
    /// Dialect-aware DML / DDL query builder.  Injected as Scoped; the underlying
    /// IDbDialect (SqlServerDialect / PostgreSqlDialect) is a Singleton.
    /// </summary>
    public class SqlQueryBuilder : IDynamicQueryBuilder
    {
        private readonly IDbDialect _d;

        public SqlQueryBuilder(IDbDialect dialect)
        {
            _d = dialect;
        }

        public string GetSchema() => _d.DefaultSchema;

        // ── DDL ──────────────────────────────────────────────────────────────

        public string BuildCreateTable(MetaEntity entity)
        {
            var cols = new List<string>
            {
                $"{_d.Q("Id")} {_d.GuidType} NOT NULL PRIMARY KEY DEFAULT {_d.NewGuidExpression}"
            };

            foreach (var field in entity.Fields.Where(f => !f.IsPrimaryKey))
                cols.Add(BuildColumnDefinition(field));

            if (entity.EnableSoftDelete)
            {
                cols.Add($"{_d.Q("IsDeleted")} {_d.BoolType} NOT NULL DEFAULT {_d.BoolLiteral(false)}");
                cols.Add($"{_d.Q("DeletedAt")} {_d.DateTimeType} NULL");
            }

            if (entity.EnableAudit)
            {
                cols.Add($"{_d.Q("CreatedAt")} {_d.DateTimeType} NOT NULL DEFAULT {_d.UtcNowExpression}");
                cols.Add($"{_d.Q("CreatedBy")} {_d.GetStringType(200)} NULL");
                cols.Add($"{_d.Q("UpdatedAt")} {_d.DateTimeType} NULL");
                cols.Add($"{_d.Q("UpdatedBy")} {_d.GetStringType(200)} NULL");
            }

            return _d.BuildCreateTableIfNotExists(entity.TableName, cols);
        }

        public string BuildAddColumn(MetaEntity entity, MetaField field) =>
            $"ALTER TABLE {_d.T(entity.TableName)} ADD {BuildColumnDefinition(field)};";

        public string BuildDropColumn(string tableName, string columnName) =>
            _d.BuildDropColumnIfExists(tableName, columnName);

        public string BuildAlterColumn(MetaEntity entity, MetaField oldField, MetaField newField)
        {
            var statements = new List<string>();

            if (oldField.ColumnName != newField.ColumnName)
                statements.Add(_d.BuildRenameColumn(entity.TableName, oldField.ColumnName, newField.ColumnName));

            if (oldField.Type != newField.Type || oldField.IsNullable != newField.IsNullable)
                statements.Add($"ALTER TABLE {_d.T(entity.TableName)} ALTER COLUMN {BuildColumnDefinition(newField)};");

            return string.Join("\n", statements);
        }

        public string BuildCreateIndex(MetaIndex index, string tableName)
        {
            var cols = index.FieldNames.Select(f => _d.Q(f));
            return _d.BuildCreateIndex(tableName, index.Name, cols, index.Type == IndexType.Unique, index.FilterCondition);
        }

        public string BuildDropIndex(string indexName, string tableName) =>
            _d.BuildDropIndex(tableName, indexName);

        // ── DML ──────────────────────────────────────────────────────────────

        public (string Sql, object Parameters) BuildSelect(
            string tableName,
            List<string> columns = null,
            Dictionary<string, object> filters = null,
            string orderBy = null,
            int? limit = null,
            int? offset = null,
            bool enableSoftDelete = false)
        {
            var parameters = new Dictionary<string, object>();
            var conditions = new List<string>();

            var selectColumns = columns == null || !columns.Any()
                ? "*"
                : string.Join(", ", columns.Select(_d.Q));

            var sql = new StringBuilder($"SELECT {selectColumns} FROM {_d.T(tableName)}");

            if (filters != null && filters.Any())
            {
                foreach (var filter in filters)
                {
                    var paramName = $"@p{parameters.Count}";
                    conditions.Add($"{_d.Q(filter.Key)} = {paramName}");
                    parameters[paramName] = filter.Value;
                }
            }

            if (enableSoftDelete)
                conditions.Add($"{_d.Q("IsDeleted")} = {_d.BoolLiteral(false)}");

            if (conditions.Any())
                sql.Append(" WHERE " + string.Join(" AND ", conditions));

            if (limit.HasValue)
                sql.Append(_d.BuildPaginationSuffix(limit.Value, offset ?? 0, orderBy));
            else if (!string.IsNullOrEmpty(orderBy))
                sql.Append($" ORDER BY {orderBy}");

            return (sql.ToString(), parameters);
        }

        public (string Sql, object Parameters) BuildInsert(
            string tableName,
            Dictionary<string, object> data,
            bool enableSoftDelete = false,
            bool enableAudit = true)
        {
            var columns = new List<string>();
            var values = new List<string>();
            var parameters = new Dictionary<string, object>();

            foreach (var item in data)
            {
                columns.Add(item.Key);
                var paramName = $"@p{parameters.Count}";
                values.Add(paramName);
                parameters[paramName] = item.Value;
            }

            if (enableSoftDelete && !data.ContainsKey("IsDeleted"))
            {
                columns.Add("IsDeleted");
                values.Add(_d.BoolLiteral(false));
            }

            if (enableAudit && !data.ContainsKey("CreatedAt"))
            {
                columns.Add("CreatedAt");
                values.Add(_d.UtcNowExpression);
            }

            var sql = _d.BuildInsertReturningId(tableName, columns, values);
            return (sql, parameters);
        }

        public (string Sql, object Parameters) BuildUpdate(
            MetaEntity entity,
            Guid id,
            Dictionary<string, object> data)
        {
            var sets = new List<string>();
            var parameters = new Dictionary<string, object>();

            foreach (var item in data)
            {
                var paramName = $"@p{parameters.Count}";
                sets.Add($"{_d.Q(item.Key)} = {paramName}");
                parameters[paramName] = item.Value;
            }

            if (entity.EnableAudit)
                sets.Add($"{_d.Q("UpdatedAt")} = {_d.UtcNowExpression}");

            parameters["@Id"] = id;

            var sql = $"""
            UPDATE {_d.T(entity.TableName)}
            SET {string.Join(", ", sets)}
            WHERE {_d.Q("Id")} = @Id
            """;

            return (sql, parameters);
        }

        public (string Sql, object Parameters) BuildDelete(string tableName, Guid id, bool softDelete = true)
        {
            if (softDelete)
            {
                var sql = $"""
                UPDATE {_d.T(tableName)}
                SET {_d.Q("IsDeleted")} = {_d.BoolLiteral(true)}, {_d.Q("DeletedAt")} = {_d.UtcNowExpression}
                WHERE {_d.Q("Id")} = @Id
                """;
                return (sql, new { Id = id });
            }
            return ($"DELETE FROM {_d.T(tableName)} WHERE {_d.Q("Id")} = @Id", new { Id = id });
        }

        // ── Helpers ───────────────────────────────────────────────────────────

        private string BuildColumnDefinition(MetaField field)
        {
            var sqlType = _d.GetColumnType(field);
            var nullable = field.IsNullable ? "NULL" : "NOT NULL";
            var def = string.IsNullOrEmpty(field.DefaultValue) ? "" : $" DEFAULT {field.DefaultValue}";
            return $"{_d.Q(field.ColumnName)} {sqlType} {nullable}{def}";
        }
    }
}
