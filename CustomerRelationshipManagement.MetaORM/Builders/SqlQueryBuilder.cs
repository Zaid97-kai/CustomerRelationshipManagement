using CustomerRelationshipManagement.Core.Entities;
using CustomerRelationshipManagement.Core.Enums;
using CustomerRelationshipManagement.Core.Interfaces;
using System.Text;

namespace CustomerRelationshipManagement.MetaORM.Builders
{
    /// <summary>
    /// Реализация построителя SQL запросов для SQL Server
    /// </summary>
    public class SqlQueryBuilder : IDynamicQueryBuilder
    {
        private readonly string _defaultSchema;
        private readonly bool _enableSoftDelete;

        public SqlQueryBuilder(string defaultSchema = "dbo", bool enableSoftDelete = true)
        {
            _defaultSchema = defaultSchema;
            _enableSoftDelete = enableSoftDelete;
        }

        public string BuildCreateTable(MetaEntity entity)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"CREATE TABLE [{_defaultSchema}].[{entity.TableName}] (");

            // Добавляем стандартные поля
            sb.AppendLine("    [Id] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWID(),");

            // Добавляем пользовательские поля
            foreach (var field in entity.Fields.Where(f => !f.IsPrimaryKey))
            {
                sb.AppendLine($"    {BuildColumnDefinition(field)},");
            }

            // Добавляем служебные поля
            if (entity.EnableSoftDelete)
            {
                sb.AppendLine("    [IsDeleted] BIT NOT NULL DEFAULT 0,");
                sb.AppendLine("    [DeletedAt] DATETIME2 NULL,");
            }

            if (entity.EnableAudit)
            {
                sb.AppendLine("    [CreatedAt] DATETIME2 NOT NULL DEFAULT GETUTCDATE(),");
                sb.AppendLine("    [CreatedBy] NVARCHAR(200) NULL,");
                sb.AppendLine("    [UpdatedAt] DATETIME2 NULL,");
                sb.AppendLine("    [UpdatedBy] NVARCHAR(200) NULL,");
            }

            // Убираем последнюю запятую
            var result = sb.ToString().TrimEnd(',', '\r', '\n');
            result += "\n);";

            return result;
        }

        public string BuildAddColumn(MetaEntity entity, MetaField field)
        {
            return $"ALTER TABLE [{_defaultSchema}].[{entity.TableName}] ADD {BuildColumnDefinition(field)};";
        }

        public string BuildDropColumn(string tableName, string columnName)
        {
            return $"ALTER TABLE [{_defaultSchema}].[{tableName}] DROP COLUMN [{columnName}];";
        }

        public string BuildAlterColumn(MetaEntity entity, MetaField oldField, MetaField newField)
        {
            var statements = new List<string>();

            // Если изменилось имя колонки
            if (oldField.ColumnName != newField.ColumnName)
            {
                statements.Add(
                    $"EXEC sp_rename '[ {_defaultSchema}].[{entity.TableName}].[{oldField.ColumnName}]', '{newField.ColumnName}', 'COLUMN';"
                );
            }

            // Если изменился тип или nullable
            if (oldField.Type != newField.Type || oldField.IsNullable != newField.IsNullable)
            {
                var columnDef = BuildColumnDefinition(newField);
                statements.Add(
                    $"ALTER TABLE [{_defaultSchema}].[{entity.TableName}] ALTER COLUMN {columnDef};"
                );
            }

            return string.Join("\n", statements);
        }

        public (string Sql, object Parameters) BuildSelect(string tableName,
            List<string> columns = null,
            Dictionary<string, object> filters = null,
            string orderBy = null,
            int? limit = null,
            int? offset = null)
        {
            var parameters = new Dictionary<string, object>();
            var conditions = new List<string>();

            // SELECT часть
            var selectColumns = columns == null || !columns.Any()
                ? "*"
                : string.Join(", ", columns.Select(c => $"[{c}]"));

            var sql = new StringBuilder($"SELECT {selectColumns} FROM [{_defaultSchema}].[{tableName}]");

            // WHERE часть
            if (filters != null && filters.Any())
            {
                foreach (var filter in filters)
                {
                    var paramName = $"@p{parameters.Count}";
                    conditions.Add($"[{filter.Key}] = {paramName}");
                    parameters[paramName] = filter.Value;
                }
            }

            // Мягкое удаление
            if (_enableSoftDelete)
            {
                conditions.Add("[IsDeleted] = 0");
            }

            if (conditions.Any())
            {
                sql.Append(" WHERE " + string.Join(" AND ", conditions));
            }

            // ORDER BY
            if (!string.IsNullOrEmpty(orderBy))
            {
                sql.Append($" ORDER BY {orderBy}");
            }

            // OFFSET FETCH (пагинация)
            if (limit.HasValue)
            {
                if (offset.HasValue)
                {
                    sql.Append($" OFFSET {offset.Value} ROWS FETCH NEXT {limit.Value} ROWS ONLY");
                }
                else
                {
                    sql.Append($" OFFSET 0 ROWS FETCH NEXT {limit.Value} ROWS ONLY");
                }
            }

            return (sql.ToString(), parameters);
        }

        public (string Sql, object Parameters) BuildInsert(string tableName, Dictionary<string, object> data)
        {
            var columns = new List<string>();
            var values = new List<string>();
            var parameters = new Dictionary<string, object>();

            foreach (var item in data)
            {
                columns.Add($"[{item.Key}]");
                var paramName = $"@p{parameters.Count}";
                values.Add(paramName);
                parameters[paramName] = item.Value;
            }

            // Добавляем служебные поля
            if (_enableSoftDelete)
            {
                columns.Add("[IsDeleted]");
                values.Add("0");
            }

            columns.Add("[CreatedAt]");
            values.Add("GETUTCDATE()");

            var sql = $"""
            INSERT INTO [{_defaultSchema}].[{tableName}] 
            ({string.Join(", ", columns)})
            VALUES ({string.Join(", ", values)});
            SELECT CAST(SCOPE_IDENTITY() as UNIQUEIDENTIFIER);
            """;

            return (sql, parameters);
        }

        public (string Sql, object Parameters) BuildUpdate(string tableName,
            Guid id,
            Dictionary<string, object> data)
        {
            var sets = new List<string>();
            var parameters = new Dictionary<string, object>();

            foreach (var item in data)
            {
                var paramName = $"@p{parameters.Count}";
                sets.Add($"[{item.Key}] = {paramName}");
                parameters[paramName] = item.Value;
            }

            // Обновляем время изменения
            sets.Add("[UpdatedAt] = GETUTCDATE()");

            parameters["@Id"] = id;

            var sql = $"""
            UPDATE [{_defaultSchema}].[{tableName}]
            SET {string.Join(", ", sets)}
            WHERE [Id] = @Id
            """;

            return (sql, parameters);
        }

        public (string Sql, object Parameters) BuildDelete(string tableName, Guid id, bool softDelete = true)
        {
            if (softDelete && _enableSoftDelete)
            {
                // Мягкое удаление
                var sql = $"""
                UPDATE [{_defaultSchema}].[{tableName}]
                SET [IsDeleted] = 1, [DeletedAt] = GETUTCDATE()
                WHERE [Id] = @Id
                """;
                return (sql, new { Id = id });
            }
            else
            {
                // Жесткое удаление
                var sql = $"DELETE FROM [{_defaultSchema}].[{tableName}] WHERE [Id] = @Id";
                return (sql, new { Id = id });
            }
        }

        public string BuildCreateIndex(MetaIndex index, string tableName)
        {
            var unique = index.Type == IndexType.Unique ? "UNIQUE " : "";
            var clustered = index.Type == IndexType.Clustered ? "CLUSTERED " : "";

            var columns = string.Join(", ", index.FieldNames.Select(f =>
                $"[{f}] {(index.SortOrders.ContainsKey(f) && !index.SortOrders[f] ? "DESC" : "ASC")}"
            ));

            var filter = string.IsNullOrEmpty(index.FilterCondition)
                ? ""
                : $" WHERE {index.FilterCondition}";

            return $"""
            CREATE {unique}{clustered}INDEX [{index.Name}] 
            ON [{_defaultSchema}].[{tableName}] ({columns})
            {filter};
            """;
        }

        public string BuildDropIndex(string indexName, string tableName)
        {
            return $"DROP INDEX [{indexName}] ON [{_defaultSchema}].[{tableName}];";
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
                FieldType.String => field.MaxLength.HasValue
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
                _ => "NVARCHAR(MAX)"
            };
        }
    }
}
