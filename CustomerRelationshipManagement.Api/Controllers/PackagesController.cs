using CustomerRelationshipManagement.Api.Models.Packages;
using CustomerRelationshipManagement.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace CustomerRelationshipManagement.Api.Controllers
{
    [ApiController]
    [Route("api/packages")]
    [Produces("application/json")]
    public class PackagesController : ControllerBase
    {
        private readonly IPackageService _svc;
        private readonly ILogger<PackagesController> _logger;

        public PackagesController(IPackageService svc, ILogger<PackagesController> logger)
        {
            _svc = svc;
            _logger = logger;
        }

        [HttpGet]
        public async Task<ActionResult<IReadOnlyList<PackageDto>>> List(
            [FromQuery] string? search = null,
            [FromQuery] string? status = null)
            => Ok(await _svc.ListAsync(search, status));

        [HttpGet("{id}")]
        public async Task<ActionResult<PackageDto>> Get(string id)
        {
            var pkg = await _svc.GetAsync(id);
            return pkg is null ? NotFound(new { message = $"Package '{id}' not found." }) : Ok(pkg);
        }

        [HttpPost]
        public async Task<ActionResult<PackageDto>> Create([FromBody] CreatePackageRequest request)
        {
            var pkg = await _svc.CreateAsync(request);
            return CreatedAtAction(nameof(Get), new { id = pkg.Id }, pkg);
        }

        [HttpPut("{id}")]
        public async Task<ActionResult<PackageDto>> Update(string id, [FromBody] UpdatePackageRequest request)
        {
            try { return Ok(await _svc.UpdateAsync(id, request)); }
            catch (KeyNotFoundException) { return NotFound(new { message = $"Package '{id}' not found." }); }
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(string id)
            => await _svc.DeleteAsync(id) ? NoContent() : NotFound(new { message = $"Package '{id}' not found." });

        [HttpPost("{id}/archive")]
        public async Task<ActionResult<PackageDto>> Archive(string id)
            => Ok(await _svc.SetStatusAsync(id, "archived"));

        [HttpPost("{id}/restore")]
        public async Task<ActionResult<PackageDto>> Restore(string id)
            => Ok(await _svc.SetStatusAsync(id, "active"));

        [HttpPost("{id}/elements")]
        public async Task<ActionResult<PackageDto>> AddElement(string id, [FromBody] AddElementRequest request)
        {
            try { return Ok(await _svc.AddElementAsync(id, request)); }
            catch (KeyNotFoundException) { return NotFound(new { message = $"Package '{id}' not found." }); }
        }

        [HttpDelete("{id}/elements/{elementId}")]
        public async Task<ActionResult<PackageDto>> RemoveElement(string id, string elementId)
        {
            try { return Ok(await _svc.RemoveElementAsync(id, elementId)); }
            catch (KeyNotFoundException) { return NotFound(new { message = $"Package '{id}' not found." }); }
        }

        [HttpGet("{id}/export")]
        public async Task<ActionResult<PackageExportBundle>> Export(string id)
        {
            try
            {
                var bundle = await _svc.ExportAsync(id);
                return File(
                    System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(bundle),
                    "application/json",
                    $"{bundle.Manifest.Name.Replace(' ', '_')}.pkg");
            }
            catch (KeyNotFoundException) { return NotFound(new { message = $"Package '{id}' not found." }); }
        }

        [HttpPost("import")]
        public async Task<ActionResult<PackageDto>> Import([FromBody] PackageExportBundle bundle)
        {
            var pkg = await _svc.ImportAsync(bundle);
            return CreatedAtAction(nameof(Get), new { id = pkg.Id }, pkg);
        }
    }
}
