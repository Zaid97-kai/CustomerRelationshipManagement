using CustomerRelationshipManagement.Api.Models.Packages;

namespace CustomerRelationshipManagement.Api.Services
{
    public interface IPackageService
    {
        Task<IReadOnlyList<PackageDto>> ListAsync(string? search = null, string? status = null);
        Task<PackageDto?> GetAsync(string id);
        Task<PackageDto> CreateAsync(CreatePackageRequest request);
        Task<PackageDto> UpdateAsync(string id, UpdatePackageRequest request);
        Task<bool> DeleteAsync(string id);
        Task<PackageDto> SetStatusAsync(string id, string status);
        Task<PackageDto> AddElementAsync(string id, AddElementRequest request);
        Task<PackageDto> RemoveElementAsync(string id, string elementId);
        Task<IReadOnlyDictionary<string, string>> GetClaimedElementsAsync(string? excludePackageId = null);
        Task<ExportResult> ExportAsync(string id);
        Task<ImportPreviewResult> PreviewImportAsync(PackageExportBundle bundle);
        Task<ImportResult> ApplyImportAsync(PackageExportBundle bundle, Dictionary<string, string> resolutions);
        Task EnsureTablesAsync();
    }
}
