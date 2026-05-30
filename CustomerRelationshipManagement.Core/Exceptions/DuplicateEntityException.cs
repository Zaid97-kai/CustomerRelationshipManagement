using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CustomerRelationshipManagement.Core.Exceptions
{
    public class DuplicateEntityException : Exception
    {
        public string EntityName { get; }

        public DuplicateEntityException(string entityName)
            : base($"Сущность с именем '{entityName}' уже существует")
        {
            EntityName = entityName;
        }
    }
}
