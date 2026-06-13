using System.Text.Json;
using CustomerRelationshipManagement.Api.Models.Workspace;

namespace CustomerRelationshipManagement.Api.Services
{
    /// <summary>
    /// Persists the workspace navigation config as a single workspace.config.json file
    /// in the Configuration project directory so it travels with source control.
    /// </summary>
    public class WorkspaceService : IWorkspaceService
    {
        private readonly string _filePath;
        private readonly object _lock = new();

        private static readonly JsonSerializerOptions _jsonOpts = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = true,
            PropertyNameCaseInsensitive = true,
        };

        public WorkspaceService(IConfiguration configuration, IWebHostEnvironment env)
        {
            var configDir = ResolveConfigDir(configuration, env);
            Directory.CreateDirectory(configDir);
            _filePath = Path.Combine(configDir, "workspace.config.json");
        }

        public WorkspaceConfigDto Get()
        {
            lock (_lock)
            {
                if (!File.Exists(_filePath))
                    return new WorkspaceConfigDto { UpdatedAt = DateTime.UtcNow };

                var json = File.ReadAllText(_filePath);
                return JsonSerializer.Deserialize<WorkspaceConfigDto>(json, _jsonOpts)
                       ?? new WorkspaceConfigDto();
            }
        }

        public WorkspaceConfigDto Save(WorkspaceConfigDto config)
        {
            config.UpdatedAt = DateTime.UtcNow;
            // Normalise ordering
            for (int i = 0; i < config.Sections.Count; i++)
            {
                config.Sections[i].Order = i;
                for (int j = 0; j < config.Sections[i].Items.Count; j++)
                    config.Sections[i].Items[j].Order = j;
            }

            lock (_lock)
            {
                File.WriteAllText(_filePath, JsonSerializer.Serialize(config, _jsonOpts));
            }
            return config;
        }

        // ── helpers ──────────────────────────────────────────────────────────

        private static string ResolveConfigDir(IConfiguration configuration, IWebHostEnvironment env)
        {
            var configured = configuration["Configuration:ProjectPath"];
            if (!string.IsNullOrWhiteSpace(configured))
            {
                return Path.IsPathRooted(configured)
                    ? configured
                    : Path.GetFullPath(Path.Combine(env.ContentRootPath, configured));
            }

            // Default: sibling Configuration project
            var apiRoot = env.ContentRootPath;
            var solutionRoot = Path.GetDirectoryName(apiRoot) ?? apiRoot;
            var defaultPath = Path.Combine(solutionRoot, "CustomerRelationshipManagement.Configuration");
            return Directory.Exists(defaultPath) ? defaultPath : apiRoot;
        }
    }
}
