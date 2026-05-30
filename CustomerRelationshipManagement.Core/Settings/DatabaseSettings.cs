using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CustomerRelationshipManagement.Core.Settings
{
    public class DatabaseSettings
    {
        /// <summary>Строка подключения к БД для мета-данных</summary>
        public string MetadataConnectionString { get; set; }

        /// <summary>Строка подключения к основной БД</summary>
        public string DataConnectionString { get; set; }

        /// <summary>Тип БД (SqlServer, PostgreSQL, SQLite)</summary>
        public string DatabaseType { get; set; } = "SqlServer";

        /// <summary>Префикс для таблиц мета-данных</summary>
        public string MetadataTablePrefix { get; set; } = "__Meta";

        /// <summary>Схема по умолчанию</summary>
        public string DefaultSchema { get; set; } = "dbo";

        /// <summary>Включить автоматические миграции</summary>
        public bool AutoMigrate { get; set; } = false;

        /// <summary>Логировать SQL запросы</summary>
        public bool LogSqlQueries { get; set; } = true;

        /// <summary>Command timeout в секундах</summary>
        public int CommandTimeout { get; set; } = 30;
    }
}
