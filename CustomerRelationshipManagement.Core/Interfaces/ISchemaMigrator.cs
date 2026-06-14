using CustomerRelationshipManagement.Core.Entities;
using CustomerRelationshipManagement.Core.ValueObjects;

namespace CustomerRelationshipManagement.Core.Interfaces
{
    /// <summary>
    /// Мигратор схемы базы данных
    /// </summary>
    public interface ISchemaMigrator
    {
        /// <summary>Применить миграцию для сущности</summary>
        Task<MigrationResult> MigrateAsync(MetaEntity oldEntity, MetaEntity newEntity);

        /// <summary>Создать таблицу для новой сущности</summary>
        Task CreateTableAsync(MetaEntity entity);

        /// <summary>Удалить таблицу</summary>
        Task DropTableAsync(string tableName);

        /// <summary>Получить текущую схему таблицы из БД</summary>
        Task<EntitySchema> GetCurrentSchemaAsync(string tableName);

        /// <summary>Проверить совместимость миграции</summary>
        Task<MigrationValidation> ValidateMigrationAsync(MetaEntity oldEntity, MetaEntity newEntity);

        /// <summary>Добавить FOREIGN KEY constraint на существующую колонку</summary>
        Task AddForeignKeyAsync(string tableName, string columnName, string referencedTableName);

        /// <summary>Удалить FOREIGN KEY constraint по колонке (если существует)</summary>
        Task DropForeignKeyIfExistsAsync(string tableName, string columnName);
    }
}
