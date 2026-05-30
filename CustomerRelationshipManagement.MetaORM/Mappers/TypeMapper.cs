using CustomerRelationshipManagement.Core.Enums;
using System.Collections.Concurrent;

namespace CustomerRelationshipManagement.MetaORM.Mappers
{
    /// <summary>
    /// Маппинг типов между C#, SQL и FieldType
    /// </summary>
    public class TypeMapper
    {
        private static readonly ConcurrentDictionary<Type, FieldType> _clrToFieldType = new();
        private static readonly ConcurrentDictionary<FieldType, Type> _fieldTypeToClr = new();
        private static readonly ConcurrentDictionary<Type, string> _clrToSqlType = new();

        static TypeMapper()
        {
            // Инициализация маппингов
            InitializeMappings();
        }

        private static void InitializeMappings()
        {
            // FieldType -> CLR Type
            _fieldTypeToClr[FieldType.String] = typeof(string);
            _fieldTypeToClr[FieldType.Int] = typeof(int);
            _fieldTypeToClr[FieldType.Long] = typeof(long);
            _fieldTypeToClr[FieldType.Decimal] = typeof(decimal);
            _fieldTypeToClr[FieldType.Bool] = typeof(bool);
            _fieldTypeToClr[FieldType.DateTime] = typeof(DateTime);
            _fieldTypeToClr[FieldType.Date] = typeof(DateTime);
            _fieldTypeToClr[FieldType.Time] = typeof(TimeSpan);
            _fieldTypeToClr[FieldType.Guid] = typeof(Guid);
            _fieldTypeToClr[FieldType.Json] = typeof(string);
            _fieldTypeToClr[FieldType.Money] = typeof(decimal);
            _fieldTypeToClr[FieldType.Email] = typeof(string);
            _fieldTypeToClr[FieldType.Url] = typeof(string);
            _fieldTypeToClr[FieldType.Phone] = typeof(string);
            _fieldTypeToClr[FieldType.Color] = typeof(string);
            _fieldTypeToClr[FieldType.Enum] = typeof(string);
            _fieldTypeToClr[FieldType.Binary] = typeof(byte[]);

            // CLR Type -> FieldType
            foreach (var kvp in _fieldTypeToClr)
            {
                _clrToFieldType[kvp.Value] = kvp.Key;
            }

            // CLR Type -> SQL Type (SQL Server)
            _clrToSqlType[typeof(string)] = "NVARCHAR(MAX)";
            _clrToSqlType[typeof(int)] = "INT";
            _clrToSqlType[typeof(long)] = "BIGINT";
            _clrToSqlType[typeof(decimal)] = "DECIMAL(18,2)";
            _clrToSqlType[typeof(bool)] = "BIT";
            _clrToSqlType[typeof(DateTime)] = "DATETIME2";
            _clrToSqlType[typeof(TimeSpan)] = "TIME";
            _clrToSqlType[typeof(Guid)] = "UNIQUEIDENTIFIER";
            _clrToSqlType[typeof(byte[])] = "VARBINARY(MAX)";
        }

        /// <summary>Получить FieldType из CLR типа</summary>
        public static FieldType GetFieldType(Type clrType)
        {
            // Обработка nullable типов
            var underlyingType = Nullable.GetUnderlyingType(clrType) ?? clrType;

            if (_clrToFieldType.TryGetValue(underlyingType, out var fieldType))
                return fieldType;

            // Для чисел с плавающей точкой
            if (underlyingType == typeof(float) || underlyingType == typeof(double))
                return FieldType.Decimal;

            // Для enum
            if (underlyingType.IsEnum)
                return FieldType.Enum;

            return FieldType.String;
        }

        /// <summary>Получить CLR тип из FieldType</summary>
        public static Type GetClrType(FieldType fieldType, bool isNullable = false)
        {
            if (_fieldTypeToClr.TryGetValue(fieldType, out var clrType))
            {
                return isNullable && clrType.IsValueType && clrType != typeof(string)
                    ? typeof(Nullable<>).MakeGenericType(clrType)
                    : clrType;
            }

            return typeof(object);
        }

        /// <summary>Получить SQL тип для CLR типа</summary>
        public static string GetSqlType(Type clrType, int? maxLength = null, int? precision = null, int? scale = null)
        {
            var underlyingType = Nullable.GetUnderlyingType(clrType) ?? clrType;

            if (underlyingType == typeof(string))
                return maxLength.HasValue && maxLength > 0 && maxLength <= 8000
                    ? $"NVARCHAR({maxLength})"
                    : "NVARCHAR(MAX)";

            if (underlyingType == typeof(decimal))
                return $"DECIMAL({precision ?? 18}, {scale ?? 2})";

            if (underlyingType == typeof(byte[]))
                return "VARBINARY(MAX)";

            return _clrToSqlType.GetValueOrDefault(underlyingType, "NVARCHAR(MAX)");
        }

        /// <summary>Преобразовать значение в нужный тип</summary>
        public static object ConvertValue(object value, FieldType targetType)
        {
            if (value == null || value == DBNull.Value)
                return null;

            try
            {
                return targetType switch
                {
                    FieldType.String => Convert.ToString(value),
                    FieldType.Int => Convert.ToInt32(value),
                    FieldType.Long => Convert.ToInt64(value),
                    FieldType.Decimal => Convert.ToDecimal(value),
                    FieldType.Bool => Convert.ToBoolean(value),
                    FieldType.DateTime => Convert.ToDateTime(value),
                    FieldType.Date => Convert.ToDateTime(value).Date,
                    FieldType.Time => TimeSpan.TryParse(value.ToString(), out var time) ? time : TimeSpan.Zero,
                    FieldType.Guid => Guid.TryParse(value.ToString(), out var guid) ? guid : Guid.Empty,
                    FieldType.Money => Convert.ToDecimal(value),
                    _ => value
                };
            }
            catch
            {
                return value;
            }
        }

        /// <summary>Проверить, совместимы ли типы</summary>
        public static bool AreTypesCompatible(object value, FieldType targetType)
        {
            if (value == null)
                return true;

            try
            {
                ConvertValue(value, targetType);
                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}
