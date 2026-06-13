using CustomerRelationshipManagement.Api.Models.Workspace;

namespace CustomerRelationshipManagement.Api.Services
{
    public interface IWorkspaceService
    {
        WorkspaceConfigDto Get();
        WorkspaceConfigDto Save(WorkspaceConfigDto config);
    }
}
