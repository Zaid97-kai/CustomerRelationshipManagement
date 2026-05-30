using CustomerRelationshipManagement.Core.Entities;
using CustomerRelationshipManagement.Core.Enums;
using System.Text.RegularExpressions;

namespace CustomerRelationshipManagement.MetaORM.Validators
{
    /// <summary>
    /// Специализированная валидация полей
    /// </summary>
    public class FieldValidator
    {
        private static readonly Regex EmailRegex = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);
        private static readonly Regex UrlRegex = new(@"^https?://[^\s]+$", RegexOptions.Compiled);
        private static readonly Regex PhoneRegex = new(@"^\+?[\d\s\-\(\)]{10,20}$", RegexOptions.Compiled);
        private static readonly Regex ColorRegex = new(@"^#([A-Fa-f0-9]{6}|[A-Fa-f0-9]{3})$", RegexOptions.Compiled);

        /// <summary>Валидация значения поля</summary>
        public static bool ValidateFieldValue(MetaField field, object value, out string errorMessage)
        {
            errorMessage = null;

            if (value == null || value == DBNull.Value)
            {
                if (!field.IsNullable && !field.IsPrimaryKey)
                {
                    errorMessage = $"Поле '{field.DisplayName ?? field.Name}' не может быть пустым";
                    return false;
                }
                return true;
            }

            // Валидация по типу
            switch (field.Type)
            {
                case FieldType.Email:
                    if (!EmailRegex.IsMatch(value.ToString()))
                    {
                        errorMessage = $"Поле '{field.DisplayName ?? field.Name}' должно быть корректным email адресом";
                        return false;
                    }
                    break;

                case FieldType.Url:
                    if (!UrlRegex.IsMatch(value.ToString()))
                    {
                        errorMessage = $"Поле '{field.DisplayName ?? field.Name}' должно быть корректным URL";
                        return false;
                    }
                    break;

                case FieldType.Phone:
                    if (!PhoneRegex.IsMatch(value.ToString()))
                    {
                        errorMessage = $"Поле '{field.DisplayName ?? field.Name}' должно быть корректным номером телефона";
                        return false;
                    }
                    break;

                case FieldType.Color:
                    if (!ColorRegex.IsMatch(value.ToString()))
                    {
                        errorMessage = $"Поле '{field.DisplayName ?? field.Name}' должно быть цветом в формате HEX (#RRGGBB или #RGB)";
                        return false;
                    }
                    break;

                case FieldType.Int:
                    if (!int.TryParse(value.ToString(), out _))
                    {
                        errorMessage = $"Поле '{field.DisplayName ?? field.Name}' должно быть целым числом";
                        return false;
                    }
                    break;

                case FieldType.Decimal:
                case FieldType.Money:
                    if (!decimal.TryParse(value.ToString(), out _))
                    {
                        errorMessage = $"Поле '{field.DisplayName ?? field.Name}' должно быть числом";
                        return false;
                    }
                    break;

                case FieldType.DateTime:
                    if (!DateTime.TryParse(value.ToString(), out _))
                    {
                        errorMessage = $"Поле '{field.DisplayName ?? field.Name}' должно быть датой и временем";
                        return false;
                    }
                    break;

                case FieldType.Date:
                    if (!DateTime.TryParse(value.ToString(), out _))
                    {
                        errorMessage = $"Поле '{field.DisplayName ?? field.Name}' должно быть датой";
                        return false;
                    }
                    break;

                case FieldType.Guid:
                    if (!Guid.TryParse(value.ToString(), out _))
                    {
                        errorMessage = $"Поле '{field.DisplayName ?? field.Name}' должно быть GUID";
                        return false;
                    }
                    break;
            }

            // Валидация длины для строк
            if (field.Type == FieldType.String && field.MaxLength.HasValue)
            {
                var strValue = value.ToString();
                if (strValue.Length > field.MaxLength.Value)
                {
                    errorMessage = $"Поле '{field.DisplayName ?? field.Name}' не может превышать {field.MaxLength} символов";
                    return false;
                }
            }

            // Валидация по регулярному выражению
            if (!string.IsNullOrEmpty(field.ValidationRegex))
            {
                var regex = new Regex(field.ValidationRegex);
                if (!regex.IsMatch(value.ToString()))
                {
                    errorMessage = $"Поле '{field.DisplayName ?? field.Name}' имеет неверный формат";
                    return false;
                }
            }

            // Валидация по списку допустимых значений
            if (field.AllowedValues != null && field.AllowedValues.Any())
            {
                var stringValue = value.ToString();
                if (!field.AllowedValues.Contains(stringValue))
                {
                    errorMessage = $"Значение '{stringValue}' недопустимо для поля '{field.DisplayName ?? field.Name}'. " +
                        $"Допустимые значения: {string.Join(", ", field.AllowedValues)}";
                    return false;
                }
            }

            // Валидация числовых границ
            if (field.MinValue != null || field.MaxValue != null)
            {
                if (decimal.TryParse(value.ToString(), out var numericValue))
                {
                    if (field.MinValue != null && numericValue < Convert.ToDecimal(field.MinValue))
                    {
                        errorMessage = $"Значение поля '{field.DisplayName ?? field.Name}' не может быть меньше {field.MinValue}";
                        return false;
                    }

                    if (field.MaxValue != null && numericValue > Convert.ToDecimal(field.MaxValue))
                    {
                        errorMessage = $"Значение поля '{field.DisplayName ?? field.Name}' не может быть больше {field.MaxValue}";
                        return false;
                    }
                }
            }

            return true;
        }

        /// <summary>Валидация всех полей сущности</summary>
        public static Dictionary<string, List<string>> ValidateAllFields(MetaEntity entity, Dictionary<string, object> data)
        {
            var errors = new Dictionary<string, List<string>>();

            foreach (var field in entity.Fields)
            {
                var hasValue = data.TryGetValue(field.Name, out var value) ||
                              data.TryGetValue(field.ColumnName, out value);

                if (!hasValue && !field.IsNullable && !field.IsPrimaryKey)
                {
                    if (!errors.ContainsKey(field.Name))
                        errors[field.Name] = new List<string>();
                    errors[field.Name].Add($"Поле обязательно для заполнения");
                    continue;
                }

                if (ValidateFieldValue(field, value, out var error))
                    continue;

                if (!errors.ContainsKey(field.Name))
                    errors[field.Name] = new List<string>();
                errors[field.Name].Add(error);
            }

            return errors;
        }
    }
}
