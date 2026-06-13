using CustomerRelationshipManagement.Api.Models.PageSchema;
using CustomerRelationshipManagement.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace CustomerRelationshipManagement.Api.Controllers
{
    [ApiController]
    [Route("api/pages")]
    [Produces("application/json")]
    public class PagesController : ControllerBase
    {
        private readonly IPageSchemaService _service;
        private readonly ILogger<PagesController> _logger;

        public PagesController(IPageSchemaService service, ILogger<PagesController> logger)
        {
            _service = service;
            _logger = logger;
        }

        /// <summary>List all schemas, optionally filtered by entity name.</summary>
        [HttpGet]
        public ActionResult<IReadOnlyList<PageSchemaMeta>> List([FromQuery] string? entityName = null)
            => Ok(_service.List(entityName));

        /// <summary>Get a single schema by ID.</summary>
        [HttpGet("{id}")]
        public ActionResult<PageSchemaDto> Get(string id)
        {
            var schema = _service.Get(id);
            if (schema is null) return NotFound(new { message = $"Schema '{id}' not found." });
            return Ok(schema);
        }

        /// <summary>Create a new schema. The server assigns the ID.</summary>
        [HttpPost]
        public ActionResult<PageSchemaDto> Create([FromBody] PageSchemaDto schema)
        {
            var created = _service.Create(schema);
            _logger.LogInformation("Created page schema {Id} for entity {Entity}", created.Id, created.EntityName);
            return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
        }

        /// <summary>Replace an existing schema.</summary>
        [HttpPut("{id}")]
        public ActionResult<PageSchemaDto> Update(string id, [FromBody] PageSchemaDto schema)
        {
            try
            {
                var updated = _service.Update(id, schema);
                _logger.LogInformation("Updated page schema {Id}", id);
                return Ok(updated);
            }
            catch (KeyNotFoundException)
            {
                return NotFound(new { message = $"Schema '{id}' not found." });
            }
        }

        /// <summary>Delete a schema.</summary>
        [HttpDelete("{id}")]
        public IActionResult Delete(string id)
        {
            if (!_service.Delete(id))
                return NotFound(new { message = $"Schema '{id}' not found." });
            return NoContent();
        }
    }
}
