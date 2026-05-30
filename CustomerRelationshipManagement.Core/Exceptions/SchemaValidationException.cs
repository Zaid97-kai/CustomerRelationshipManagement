using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CustomerRelationshipManagement.Core.Exceptions
{
    public class SchemaValidationException : Exception
    {
        public List<string> ValidationErrors { get; } = new();

        public SchemaValidationException(string message) : base(message) { }

        public SchemaValidationException(List<string> errors)
            : base("Ошибки валидации схемы")
        {
            ValidationErrors = errors;
        }
    }
}
