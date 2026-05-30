using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CustomerRelationshipManagement.Core.Enums
{
    public enum IndexType
    {
        /// <summary>Обычный индекс</summary>
        Normal = 1,

        /// <summary>Уникальный индекс (UNIQUE)</summary>
        Unique = 2,

        /// <summary>Кластерный индекс (только один на таблицу)</summary>
        Clustered = 3,

        /// <summary>Полнотекстовый индекс</summary>
        FullText = 4
    }
}
