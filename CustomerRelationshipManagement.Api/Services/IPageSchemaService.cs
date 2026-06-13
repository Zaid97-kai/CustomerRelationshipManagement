using CustomerRelationshipManagement.Api.Models.PageSchema;

namespace CustomerRelationshipManagement.Api.Services
{
    public interface IPageSchemaService
    {
        IReadOnlyList<PageSchemaMeta> List(string? entityName = null);
        PageSchemaDto? Get(string id);
        PageSchemaDto Create(PageSchemaDto schema);
        PageSchemaDto Update(string id, PageSchemaDto schema);
        bool Delete(string id);
    }
}
