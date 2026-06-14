using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CustomerRelationshipManagement.Core.Enums
{
    /// <summary>
    /// Типы данных, поддерживаемые системой
    /// </summary>
    public enum FieldType
    {
        /// <summary>Строка (VARCHAR/NVARCHAR)</summary>
        String = 1,

        /// <summary>Целое число (INT)</summary>
        Int = 2,

        /// <summary>Длинное целое (BIGINT)</summary>
        Long = 3,

        /// <summary>Число с плавающей точкой (DECIMAL)</summary>
        Decimal = 4,

        /// <summary>Логическое значение (BOOLEAN/BIT)</summary>
        Bool = 5,

        /// <summary>Дата и время (DATETIME/TIMESTAMP)</summary>
        DateTime = 6,

        /// <summary>Только дата (DATE)</summary>
        Date = 7,

        /// <summary>Только время (TIME)</summary>
        Time = 8,

        /// <summary>Уникальный идентификатор (UUID/GUID)</summary>
        Guid = 9,

        /// <summary>JSON документ (JSON/JSONB)</summary>
        Json = 10,

        /// <summary>Денежный тип (MONEY/DECIMAL(19,4))</summary>
        Money = 11,

        /// <summary>Email (с валидацией формата)</summary>
        Email = 12,

        /// <summary>URL/URI</summary>
        Url = 13,

        /// <summary>Телефонный номер</summary>
        Phone = 14,

        /// <summary>Цвет в HEX (#RRGGBB)</summary>
        Color = 15,

        /// <summary>Перечисление (хранится как строка или int)</summary>
        Enum = 16,

        /// <summary>Бинарные данные (BLOB)</summary>
        Binary = 17,

        /// <summary>Ссылка на другой объект (UNIQUEIDENTIFIER + FOREIGN KEY)</summary>
        Reference = 18
    }
}
