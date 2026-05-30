using CustomerRelationshipManagement.Core.Enums;

namespace CustomerRelationshipManagement.Core.Entities
{
    /// <summary>
    /// Представляет индекс для таблицы
    /// </summary>
    public class MetaIndex
    {
        public Guid Id { get; set; }
        public Guid EntityId { get; set; }

        /// <summary>
        /// Имя индекса
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Список полей, входящих в индекс
        /// </summary>
        public List<string> FieldNames { get; set; } = new();

        /// <summary>
        /// Тип индекса (обычный, уникальный, кластерный)
        /// </summary>
        public IndexType Type { get; set; } = IndexType.Normal;

        /// <summary>
        /// Для составных индексов - порядок сортировки каждого поля
        /// </summary>
        public Dictionary<string, bool> SortOrders { get; set; } = new(); // true = ASC, false = DESC

        /// <summary>
        /// Условие для частичного индекса (WHERE clause)
        /// </summary>
        public string FilterCondition { get; set; }

        public MetaIndex Clone()
        {
            return new MetaIndex
            {
                Id = Id,
                EntityId = EntityId,
                Name = Name,
                FieldNames = FieldNames.ToList(),
                Type = Type,
                SortOrders = new Dictionary<string, bool>(SortOrders),
                FilterCondition = FilterCondition
            };
        }
    }
}
