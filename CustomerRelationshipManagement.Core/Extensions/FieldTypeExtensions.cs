using CustomerRelationshipManagement.Core.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CustomerRelationshipManagement.Core.Extensions
{
    public static class FieldTypeExtensions
    {
        /// <summary>Получить C# тип для FieldType</summary>
        public static string ToCSharpType(this FieldType type, bool isNullable = false)
        {
            var typeName = type switch
            {
                FieldType.String => "string",
                FieldType.Int => "int",
                FieldType.Long => "long",
                FieldType.Decimal => "decimal",
                FieldType.Bool => "bool",
                FieldType.DateTime => "DateTime",
                FieldType.Date => "DateTime",
                FieldType.Time => "TimeSpan",
                FieldType.Guid => "Guid",
                FieldType.Json => "string",
                FieldType.Money => "decimal",
                FieldType.Email => "string",
                FieldType.Url => "string",
                FieldType.Phone => "string",
                FieldType.Color => "string",
                FieldType.Enum => "string",
                FieldType.Reference => "Guid",
                _ => "object"
            };

            return isNullable && typeName != "string" ? $"{typeName}?" : typeName;
        }

        /// <summary>Получить DB тип для конкретной БД</summary>
        public static string ToDbType(this FieldType type, string databaseType = "SqlServer")
        {
            return databaseType switch
            {
                "SqlServer" => type.ToSqlServerType(),
                "PostgreSQL" => type.ToPostgreSqlType(),
                "SQLite" => type.ToSqliteType(),
                _ => type.ToSqlServerType()
            };
        }

        private static string ToSqlServerType(this FieldType type)
        {
            return type switch
            {
                FieldType.String => "NVARCHAR(MAX)",
                FieldType.Int => "INT",
                FieldType.Long => "BIGINT",
                FieldType.Decimal => "DECIMAL(18,2)",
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

        private static string ToPostgreSqlType(this FieldType type)
        {
            return type switch
            {
                FieldType.String => "TEXT",
                FieldType.Int => "INTEGER",
                FieldType.Long => "BIGINT",
                FieldType.Decimal => "NUMERIC(18,2)",
                FieldType.Bool => "BOOLEAN",
                FieldType.DateTime => "TIMESTAMP",
                FieldType.Date => "DATE",
                FieldType.Time => "TIME",
                FieldType.Guid => "UUID",
                FieldType.Json => "JSONB",
                FieldType.Money => "MONEY",
                FieldType.Reference => "UUID",
                _ => "TEXT"
            };
        }

        private static string ToSqliteType(this FieldType type)
        {
            return type switch
            {
                FieldType.String => "TEXT",
                FieldType.Int => "INTEGER",
                FieldType.Long => "INTEGER",
                FieldType.Decimal => "REAL",
                FieldType.Bool => "INTEGER",
                FieldType.DateTime => "TEXT",
                FieldType.Date => "TEXT",
                FieldType.Time => "TEXT",
                FieldType.Guid => "TEXT",
                FieldType.Json => "TEXT",
                FieldType.Money => "REAL",
                FieldType.Reference => "TEXT",
                _ => "TEXT"
            };
        }

        /// <summary>Получить .NET Type</summary>
        public static Type ToSystemType(this FieldType type)
        {
            return type switch
            {
                FieldType.String => typeof(string),
                FieldType.Int => typeof(int),
                FieldType.Long => typeof(long),
                FieldType.Decimal => typeof(decimal),
                FieldType.Bool => typeof(bool),
                FieldType.DateTime => typeof(DateTime),
                FieldType.Date => typeof(DateTime),
                FieldType.Time => typeof(TimeSpan),
                FieldType.Guid => typeof(Guid),
                FieldType.Json => typeof(string),
                FieldType.Reference => typeof(Guid),
                _ => typeof(object)
            };
        }
    }
}
