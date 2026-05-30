using CustomerRelationshipManagement.Core.Entities;
using CustomerRelationshipManagement.Core.Enums;
using CustomerRelationshipManagement.Core.Exceptions;

namespace CustomerRelationshipManagement.MetaORM.Validators
{
    public class EntityValidator
    {
        public void Validate(MetaEntity entity)
        {
            var errors = new List<string>();

            // Проверка имени
            if (string.IsNullOrWhiteSpace(entity.Name))
            {
                errors.Add("Имя сущности обязательно");
            }
            else if (!System.Text.RegularExpressions.Regex.IsMatch(entity.Name, @"^[A-Za-z][A-Za-z0-9_]*$"))
            {
                errors.Add("Имя сущности должно начинаться с буквы и содержать только буквы, цифры и подчеркивания");
            }

            // Проверка имени таблицы
            if (string.IsNullOrWhiteSpace(entity.TableName))
            {
                errors.Add("Имя таблицы обязательно");
            }

            // Проверка полей
            if (!entity.Fields.Any())
            {
                errors.Add("Сущность должна содержать хотя бы одно поле");
            }

            // Проверка каждого поля
            foreach (var field in entity.Fields)
            {
                ValidateField(field, errors);
            }

            // Проверка уникальности имен полей
            var duplicateNames = entity.Fields
                .GroupBy(f => f.Name)
                .Where(g => g.Count() > 1)
                .Select(g => g.Key);

            foreach (var dupName in duplicateNames)
            {
                errors.Add($"Дубликат имени поля: {dupName}");
            }

            if (errors.Any())
            {
                throw new SchemaValidationException(errors);
            }
        }

        private void ValidateField(MetaField field, List<string> errors)
        {
            if (string.IsNullOrWhiteSpace(field.Name))
            {
                errors.Add("Имя поля обязательно");
            }

            if (field.Type == FieldType.String && field.MaxLength.HasValue && field.MaxLength <= 0)
            {
                errors.Add($"MaxLength для поля {field.Name} должен быть больше 0");
            }

            if (field.Type == FieldType.Decimal)
            {
                if (field.Precision.HasValue && (field.Precision < 1 || field.Precision > 38))
                {
                    errors.Add($"Precision для поля {field.Name} должен быть от 1 до 38");
                }

                if (field.Scale.HasValue && field.Scale < 0)
                {
                    errors.Add($"Scale для поля {field.Name} не может быть отрицательным");
                }
            }
        }
    }
}
