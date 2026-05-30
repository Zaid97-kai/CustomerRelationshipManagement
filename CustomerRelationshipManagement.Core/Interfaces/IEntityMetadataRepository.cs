using CustomerRelationshipManagement.Core.Entities;

namespace CustomerRelationshipManagement.Core.Interfaces
{
    /// <summary>
    /// Репозиторий для работы с мета-данными сущностей
    /// </summary>
    public interface IEntityMetadataRepository
    {
        /// <summary>Создать новую мета-сущность</summary>
        Task<MetaEntity> CreateAsync(MetaEntity entity);

        /// <summary>Обновить мета-сущность</summary>
        Task<MetaEntity> UpdateAsync(MetaEntity entity);

        /// <summary>Удалить мета-сущность</summary>
        Task DeleteAsync(Guid entityId);

        /// <summary>Получить все сущности</summary>
        Task<IEnumerable<MetaEntity>> GetAllAsync(bool includeSystem = false);

        /// <summary>Получить сущность по ID</summary>
        Task<MetaEntity> GetByIdAsync(Guid id);

        /// <summary>Получить сущность по имени</summary>
        Task<MetaEntity> GetByNameAsync(string name);

        /// <summary>Получить сущность по имени таблицы</summary>
        Task<MetaEntity> GetByTableNameAsync(string tableName);  // <-- Добавить этот метод

        /// <summary>Добавить поле к сущности</summary>
        Task<MetaField> AddFieldAsync(Guid entityId, MetaField field);

        /// <summary>Обновить поле</summary>
        Task<MetaField> UpdateFieldAsync(MetaField field);

        /// <summary>Удалить поле</summary>
        Task RemoveFieldAsync(Guid fieldId);

        /// <summary>Получить все поля сущности</summary>
        Task<IEnumerable<MetaField>> GetFieldsAsync(Guid entityId);

        /// <summary>Проверить существование сущности</summary>
        Task<bool> ExistsAsync(string name);
    }
}
