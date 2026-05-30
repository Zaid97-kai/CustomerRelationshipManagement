using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CustomerRelationshipManagement.Core.Exceptions
{
    public class EntityNotFoundException : Exception
    {
        public string EntityName { get; }
        public Guid? EntityId { get; }

        public EntityNotFoundException(string entityName)
            : base($"Сущность '{entityName}' не найдена")
        {
            EntityName = entityName;
        }

        public EntityNotFoundException(Guid entityId)
            : base($"Сущность с ID '{entityId}' не найдена")
        {
            EntityId = entityId;
        }

        public EntityNotFoundException(string message, Exception inner)
            : base(message, inner) { }
    }
}
