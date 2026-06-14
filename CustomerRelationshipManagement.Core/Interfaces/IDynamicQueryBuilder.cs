using CustomerRelationshipManagement.Core.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CustomerRelationshipManagement.Core.Interfaces
{
    /// <summary>
    /// Динамический построитель SQL запросов
    /// </summary>
    public interface IDynamicQueryBuilder
    {
        /// <summary>Построить CREATE TABLE запрос</summary>
        string BuildCreateTable(MetaEntity entity);

        /// <summary>Построить ALTER TABLE ADD COLUMN запрос</summary>
        string BuildAddColumn(MetaEntity entity, MetaField field);

        /// <summary>Построить ALTER TABLE DROP COLUMN запрос</summary>
        string BuildDropColumn(string tableName, string columnName);

        /// <summary>Построить ALTER TABLE ALTER COLUMN запрос</summary>
        string BuildAlterColumn(MetaEntity entity, MetaField oldField, MetaField newField);

        /// <summary>Построить SELECT запрос</summary>
        (string Sql, object Parameters) BuildSelect(string tableName,
            List<string> columns = null,
            Dictionary<string, object> filters = null,
            string orderBy = null,
            int? limit = null,
            int? offset = null,
            bool enableSoftDelete = false);

        /// <summary>Построить INSERT запрос</summary>
        (string Sql, object Parameters) BuildInsert(string tableName, Dictionary<string, object> data,
            bool enableSoftDelete = false, bool enableAudit = true);

        /// <summary>Построить UPDATE запрос</summary>
        (string Sql, object Parameters) BuildUpdate(MetaEntity entity,
            Guid id,
            Dictionary<string, object> data);

        /// <summary>Построить DELETE запрос</summary>
        (string Sql, object Parameters) BuildDelete(string tableName, Guid id, bool softDelete = true);

        /// <summary>Построить CREATE INDEX запрос</summary>
        string BuildCreateIndex(MetaIndex index, string tableName);

        /// <summary>Построить DROP INDEX запрос</summary>
        string BuildDropIndex(string indexName, string tableName);
    }
}
