using CustomerRelationshipManagement.Core.Entities;
using CustomerRelationshipManagement.Core.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CustomerRelationshipManagement.MetaORM.Builders
{
    /// <summary>
    /// Специализированный построитель CREATE TABLE запросов
    /// </summary>
    public class CreateTableBuilder
    {
        private readonly string _schema;
        private readonly bool _includeSystemFields;

        public CreateTableBuilder(string schema = "dbo", bool includeSystemFields = true)
        {
            _schema = schema;
            _includeSystemFields = includeSystemFields;
        }

        /// <summary>Построить полный CREATE TABLE запрос</summary>
        public string BuildCreateTable(MetaEntity entity)
        {
            var sb = new StringBuilder();

            sb.AppendLine($"CREATE TABLE [{_schema}].[{entity.TableName}] (");

            // Добавляем колонки
            var columns = BuildColumns(entity);
            sb.Append(string.Join(",\n", columns));

            // Добавляем PRIMARY KEY constraint если нужно
            var primaryKey = BuildPrimaryKey(entity);
            if (!string.IsNullOrEmpty(primaryKey))
            {
                sb.AppendLine(",");
                sb.Append(primaryKey);
            }

            sb.AppendLine("\n);");

            return sb.ToString();
        }

        /// <summary>Построить колонки таблицы</summary>
        private List<string> BuildColumns(MetaEntity entity)
        {
            var columns = new List<string>();

            // ID всегда первый
            columns.Add("    [Id] UNIQUEIDENTIFIER NOT NULL");

            // Пользовательские поля
            foreach (var field in entity.Fields.Where(f => !f.IsPrimaryKey))
            {
                columns.Add($"    {BuildColumnDefinition(field)}");
            }

            // Системные поля
            if (_includeSystemFields)
            {
                if (entity.EnableSoftDelete)
                {
                    columns.Add("    [IsDeleted] BIT NOT NULL DEFAULT 0");
                    columns.Add("    [DeletedAt] DATETIME2 NULL");
                }

                if (entity.EnableAudit)
                {
                    columns.Add("    [CreatedAt] DATETIME2 NOT NULL DEFAULT GETUTCDATE()");
                    columns.Add("    [CreatedBy] NVARCHAR(200) NULL");
                    columns.Add("    [UpdatedAt] DATETIME2 NULL");
                    columns.Add("    [UpdatedBy] NVARCHAR(200) NULL");
                }
            }

            return columns;
        }

        /// <summary>Построить определение колонки</summary>
        private string BuildColumnDefinition(MetaField field)
        {
            var sqlType = GetSqlType(field);
            var nullable = field.IsNullable ? "NULL" : "NOT NULL";
            var defaultValue = string.IsNullOrEmpty(field.DefaultValue)
                ? ""
                : $" DEFAULT {field.DefaultValue}";

            return $"[{field.ColumnName}] {sqlType} {nullable}{defaultValue}";
        }

        /// <summary>Получить SQL тип для поля</summary>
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
                FieldType.Email => "NVARCHAR(255)",
                FieldType.Url => "NVARCHAR(500)",
                FieldType.Phone => "NVARCHAR(50)",
                FieldType.Color => "NVARCHAR(7)",
                FieldType.Enum => "NVARCHAR(200)",
                FieldType.Binary => "VARBINARY(MAX)",
                _ => "NVARCHAR(MAX)"
            };
        }

        /// <summary>Построить PRIMARY KEY constraint</summary>
        private string BuildPrimaryKey(MetaEntity entity)
        {
            var pkFields = entity.Fields.Where(f => f.IsPrimaryKey).ToList();
            if (!pkFields.Any())
            {
                // По умолчанию PK на поле Id
                return "    CONSTRAINT [PK_{entity.TableName}] PRIMARY KEY ([Id])";
            }

            var pkColumns = string.Join(", ", pkFields.Select(f => $"[{f.ColumnName}]"));
            return $"    CONSTRAINT [PK_{entity.TableName}] PRIMARY KEY ({pkColumns})";
        }

        /// <summary>Построить CREATE TABLE с CHECK constraints</summary>
        public string BuildCreateTableWithConstraints(MetaEntity entity)
        {
            var sql = BuildCreateTable(entity);
            var constraints = new StringBuilder();

            // Добавляем CHECK constraints
            foreach (var field in entity.Fields.Where(f => f.MinValue != null || f.MaxValue != null))
            {
                var checks = new List<string>();
                if (field.MinValue != null)
                {
                    checks.Add($"[{field.ColumnName}] >= {field.MinValue}");
                }
                if (field.MaxValue != null)
                {
                    checks.Add($"[{field.ColumnName}] <= {field.MaxValue}");
                }

                if (checks.Any())
                {
                    constraints.AppendLine(
                        $"ALTER TABLE [{_schema}].[{entity.TableName}] ADD CONSTRAINT [CK_{entity.TableName}_{field.ColumnName}] CHECK ({string.Join(" AND ", checks)});"
                    );
                }
            }

            return sql + "\n" + constraints.ToString();
        }
    }
}
