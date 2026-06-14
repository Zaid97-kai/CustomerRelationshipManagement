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

        [HttpGet("claimed-elements")]
        public async Task<ActionResult<Dictionary<string, string>>> GetClaimedElements(
            [FromQuery] string? excludePackageId = null)
            => Ok(await _svc.GetClaimedElementsAsync(excludePackageId));

        [HttpPost("{id}/elements")]
        public async Task<ActionResult<PackageDto>> AddElement(string id, [FromBody] AddElementRequest request)
        {
            try { return Ok(await _svc.AddElementAsync(id, request)); }
            catch (KeyNotFoundException) { return NotFound(new { message = $"Package '{id}' not found." }); }
            catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
        }

        [HttpDelete("{id}/elements/{elementId}")]
        public async Task<ActionResult<PackageDto>> RemoveElement(string id, string elementId)
        {
            try { return Ok(await _svc.RemoveElementAsync(id, elementId)); }
            catch (KeyNotFoundException) { return NotFound(new { message = $"Package '{id}' not found." }); }
        }

        /// <summary>
        /// Export a complete, self-contained package bundle.
        /// Returns 200 if all elements resolved, 207 if some elements were missing from this environment.
        /// </summary>
        [HttpGet("{id}/export")]
        public async Task<IActionResult> Export(string id)
        {
            try
            {
                var result = await _svc.ExportAsync(id);
                if (result.Warnings.Count == 0)
                    return Ok(result.Bundle);

                Response.StatusCode = 207;
                return new ObjectResult(new { bundle = result.Bundle, warnings = result.Warnings });
            }
            catch (KeyNotFoundException) { return NotFound(new { message = $"Package '{id}' not found." }); }
        }

        /// <summary>
        /// Preview an import: classify each element as new/identical/conflict/missing_source.
        /// No writes occur. Returns 400 if the bundle format version is incompatible.
        /// </summary>
        [HttpPost("import/preview")]
        public async Task<ActionResult<ImportPreviewResult>> PreviewImport([FromBody] PackageExportBundle bundle)
        {
            try { return Ok(await _svc.PreviewImportAsync(bundle)); }
            catch (InvalidOperationException ex) { return BadRequest(new { message = ex.Message }); }
        }

        /// <summary>
        /// Apply an import after the developer has resolved conflicts.
        /// Returns 200 with ImportResult even on partial failure (check summary.failed).
        /// </summary>
        [HttpPost("import/apply")]
        public async Task<ActionResult<ImportResult>> ApplyImport([FromBody] ImportApplyRequest request)
        {
            try { return Ok(await _svc.ApplyImportAsync(request.Bundle, request.Resolutions)); }
            catch (InvalidOperationException ex) { return BadRequest(new { message = ex.Message }); }
        }
    }
}
