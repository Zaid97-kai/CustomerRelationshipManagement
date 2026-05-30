using CustomerRelationshipManagement.Core.Entities;
using CustomerRelationshipManagement.Core.Enums;
using System;
using System.Collections.Generic;
using System.Dynamic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace CustomerRelationshipManagement.MetaORM.Mappers
{
    /// <summary>
    /// Маппинг данных между JSON, Dictionary и параметрами БД
    /// </summary>
    public class DataMapper
    {
        /// <summary>
        /// Преобразовать JSON строку в Dictionary для параметров
        /// </summary>
        public static Dictionary<string, object> JsonToParameters(string json, MetaEntity entity = null)
        {
            if (string.IsNullOrWhiteSpace(json))
                return new Dictionary<string, object>();

            var data = JsonSerializer.Deserialize<Dictionary<string, object>>(json);
            return TransformToDbParameters(data, entity);
        }

        /// <summary>
        /// Преобразовать ExpandoObject в Dictionary
        /// </summary>
        public static Dictionary<string, object> ExpandoToParameters(ExpandoObject expando, MetaEntity entity = null)
        {
            var data = new Dictionary<string, object>();
            foreach (var kvp in expando)
            {
                data[kvp.Key] = kvp.Value;
            }
            return TransformToDbParameters(data, entity);
        }

        /// <summary>
        /// Преобразовать данные для вставки в БД (валидация и конвертация)
        /// </summary>
        private static Dictionary<string, object> TransformToDbParameters(Dictionary<string, object> data, MetaEntity entity)
        {
            var result = new Dictionary<string, object>();

            foreach (var item in data)
            {
                var field = entity?.Fields.FirstOrDefault(f =>
                    f.Name.Equals(item.Key, StringComparison.OrdinalIgnoreCase) ||
                    f.ColumnName.Equals(item.Key, StringComparison.OrdinalIgnoreCase));

                if (field == null)
                {
                    // Если поле не найдено в мета-данных, пропускаем или логируем
                    continue;
                }

                // Конвертируем значение в нужный тип
                var convertedValue = TypeMapper.ConvertValue(item.Value, field.Type);

                // Для JSON полей - сериализуем обратно в JSON если это объект
                if (field.Type == FieldType.Json && convertedValue != null && convertedValue is not string)
                {
                    convertedValue = JsonSerializer.Serialize(convertedValue);
                }

                // Для Enum полей
                if (field.Type == FieldType.Enum && convertedValue != null && field.AllowedValues != null)
                {
                    var stringValue = convertedValue.ToString();
                    if (!field.AllowedValues.Contains(stringValue))
                    {
                        throw new ArgumentException($"Значение '{stringValue}' недопустимо для поля {field.Name}. " +
                            $"Допустимые значения: {string.Join(", ", field.AllowedValues)}");
                    }
                }

                result[field.ColumnName] = convertedValue ?? DBNull.Value;
            }

            return result;
        }

        /// <summary>
        /// Преобразовать результат из БД в Dictionary
        /// </summary>
        public static Dictionary<string, object> DbResultToDictionary(dynamic dbResult)
        {
            var dict = new Dictionary<string, object>();
            if (dbResult is IDictionary<string, object> dictionary)
            {
                foreach (var kvp in dictionary)
                {
                    dict[kvp.Key] = kvp.Value == DBNull.Value ? null : kvp.Value;
                }
            }
            return dict;
        }

        /// <summary>
        /// Преобразовать результат из БД в JSON строку
        /// </summary>
        public static string DbResultToJson(dynamic dbResult)
        {
            var dict = DbResultToDictionary(dbResult);
            return JsonSerializer.Serialize(dict);
        }

        /// <summary>
        /// Создать ExpandoObject из Dictionary
        /// </summary>
        public static ExpandoObject DictionaryToExpando(Dictionary<string, object> dict)
        {
            var expando = new ExpandoObject();
            var expandoDict = (IDictionary<string, object>)expando;

            foreach (var kvp in dict)
            {
                expandoDict[kvp.Key] = kvp.Value;
            }

            return expando;
        }

        /// <summary>
        /// Валидация данных перед сохранением
        /// </summary>
        public static List<string> ValidateData(Dictionary<string, object> data, MetaEntity entity)
        {
            var errors = new List<string>();

            foreach (var field in entity.Fields)
            {
                var hasValue = data.TryGetValue(field.Name, out var value) ||
                              data.TryGetValue(field.ColumnName, out value);

                // Проверка обязательности
                if (!field.IsNullable && !field.IsPrimaryKey && (value == null || value == DBNull.Value))
                {
                    errors.Add($"Поле '{field.DisplayName ?? field.Name}' обязательно для заполнения");
                    continue;
                }

                if (value == null || value == DBNull.Value)
                    continue;

                // Проверка MaxLength
                if (field.Type == FieldType.String && field.MaxLength.HasValue)
                {
                    var stringValue = value.ToString();
                    if (stringValue.Length > field.MaxLength.Value)
                    {
                        errors.Add($"Поле '{field.DisplayName ?? field.Name}' не может превышать {field.MaxLength} символов");
                    }
                }

                // Проверка Regex
                if (!string.IsNullOrEmpty(field.ValidationRegex) && value is string strValue)
                {
                    var regex = new System.Text.RegularExpressions.Regex(field.ValidationRegex);
                    if (!regex.IsMatch(strValue))
                    {
                        errors.Add($"Поле '{field.DisplayName ?? field.Name}' имеет неверный формат");
                    }
                }

                // Проверка Min/Max значений
                if (field.MinValue != null)
                {
                    var minValue = Convert.ToDecimal(field.MinValue);
                    var currentValue = Convert.ToDecimal(value);
                    if (currentValue < minValue)
                    {
                        errors.Add($"Значение поля '{field.DisplayName ?? field.Name}' не может быть меньше {field.MinValue}");
                    }
                }

                if (field.MaxValue != null)
                {
                    var maxValue = Convert.ToDecimal(field.MaxValue);
                    var currentValue = Convert.ToDecimal(value);
                    if (currentValue > maxValue)
                    {
                        errors.Add($"Значение поля '{field.DisplayName ?? field.Name}' не может быть больше {field.MaxValue}");
                    }
                }
            }

            return errors;
        }
    }
}
