using System.Text.Json;
using CustomerRelationshipManagement.Api.Models.PageSchema;

namespace CustomerRelationshipManagement.Api.Services
{
    /// <summary>
    /// Stores page schemas as {id}.schema.json files under the configured directory.
    /// Each file contains a complete <see cref="PageSchemaDto"/> serialised with camelCase JSON.
    /// </summary>
    public class PageSchemaService : IPageSchemaService
    {
        private readonly string _dir;

        private static readonly JsonSerializerOptions _jsonOpts = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = true,
            PropertyNameCaseInsensitive = true,
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
        };

        public PageSchemaService(IConfiguration configuration, IWebHostEnvironment env)
        {
            var relative = configuration["PageSchemas:Directory"] ?? "PageSchemas";
            _dir = Path.IsPathRooted(relative)
                ? relative
                : Path.Combine(env.ContentRootPath, relative);

            Directory.CreateDirectory(_dir);
        }

        public IReadOnlyList<PageSchemaMeta> List(string? entityName = null)
        {
            var results = new List<PageSchemaMeta>();
            foreach (var file in Directory.EnumerateFiles(_dir, "*.schema.json"))
            {
                try
                {
                    var dto = ReadFile(file);
                    if (dto is null) continue;
                    if (entityName is not null &&
                        !string.Equals(dto.EntityName, entityName, StringComparison.OrdinalIgnoreCase))
                        continue;

                    results.Add(new PageSchemaMeta
                    {
                        Id = dto.Id,
                        EntityName = dto.EntityName,
                        Name = dto.Name,
                        Title = dto.Title,
                        UpdatedAt = dto.UpdatedAt,
                    });
                }
                catch { /* skip corrupt files */ }
            }
            return results.OrderByDescending(s => s.UpdatedAt).ToList();
        }

        public PageSchemaDto? Get(string id)
        {
            var path = FilePath(id);
            return File.Exists(path) ? ReadFile(path) : null;
        }

        public PageSchemaDto Create(PageSchemaDto schema)
        {
            schema.Id = Guid.NewGuid().ToString();
            schema.Version = 1;
            schema.CreatedAt = DateTime.UtcNow;
            schema.UpdatedAt = DateTime.UtcNow;
            WriteFile(schema);
            return schema;
        }

        public PageSchemaDto Update(string id, PageSchemaDto schema)
        {
            var existing = Get(id) ?? throw new KeyNotFoundException($"Schema '{id}' not found.");
            schema.Id = id;
            schema.CreatedAt = existing.CreatedAt;
            schema.UpdatedAt = DateTime.UtcNow;
            schema.Version = existing.Version + 1;
            WriteFile(schema);
            return schema;
        }

        public bool Delete(string id)
        {
            var path = FilePath(id);
            if (!File.Exists(path)) return false;
            File.Delete(path);
            return true;
        }

        // ── helpers ──────────────────────────────────────────────────────────────

        private string FilePath(string id) => Path.Combine(_dir, $"{id}.schema.json");

        private PageSchemaDto? ReadFile(string path)
        {
            var json = File.ReadAllText(path);
            return JsonSerializer.Deserialize<PageSchemaDto>(json, _jsonOpts);
        }

        private void WriteFile(PageSchemaDto schema)
        {
            var json = JsonSerializer.Serialize(schema, _jsonOpts);
            File.WriteAllText(FilePath(schema.Id), json);
        }
    }
}
