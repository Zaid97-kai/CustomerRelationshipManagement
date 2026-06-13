using CustomerRelationshipManagement.Api.Models.Workspace;
using CustomerRelationshipManagement.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace CustomerRelationshipManagement.Api.Controllers
{
    [ApiController]
    [Route("api/workspace")]
    [Produces("application/json")]
    public class WorkspaceController : ControllerBase
    {
        private readonly IWorkspaceService _service;

        public WorkspaceController(IWorkspaceService service) => _service = service;

        /// <summary>Return the current workspace navigation config.</summary>
        [HttpGet]
        public ActionResult<WorkspaceConfigDto> Get() => Ok(_service.Get());

        /// <summary>Replace the workspace navigation config.</summary>
        [HttpPut]
        public ActionResult<WorkspaceConfigDto> Save([FromBody] WorkspaceConfigDto config)
            => Ok(_service.Save(config));
    }
}
