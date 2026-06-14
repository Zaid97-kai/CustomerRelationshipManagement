using System.Data;
using System.Text.Json;
using CustomerRelationshipManagement.Api.Models.Packages;
using Dapper;

namespace CustomerRelationshipManagement.Api.Services
{
    public class PackageService : IPackageService
    {
        private readonly IDbConnection _db;
        private readonly string _packagesDir;
        private readonly ILogger<PackageService> _logger;

        private const string PKG_TABLE = "__Packages";
        private const string EL_TABLE = "__PackageElements";

        private static readonly JsonSerializerOptions _json = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
            WriteIndented = true,
            PropertyNameCaseInsensitive = true,
        };

        public PackageService(
            IDbConnection db,
            IConfiguration configuration,
            IWebHostEnvironment env,
            ILogger<PackageService> logger)
        {
            _db = db;
            _logger = logger;

            var configProjectPath = configuration["Configuration:ProjectPath"];
            var configRoot = string.IsNullOrWhiteSpace(configProjectPath)
                ? Path.Combine(Path.GetDirectoryName(env.ContentRootPath) ?? env.ContentRootPath,
                               "CustomerRelationshipManagement.Configuration")
                : Path.IsPathRooted(configProjectPath)
                    ? configProjectPath
                    : Path.GetFullPath(Path.Combine(env.ContentRootPath, configProjectPath));

            _packagesDir = Path.Combine(configRoot, "packages");
            Directory.CreateDirectory(_packagesDir);
        }

        // ── Table init ────────────────────────────────────────────────────────

        public async Task EnsureTablesAsync()
        {
            await _db.ExecuteAsync($@"
                IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='{PKG_TABLE}' AND xtype='U')
                CREATE TABLE [dbo].[{PKG_TABLE}] (
                    [Id]          UNIQUEIDENTIFIER  NOT NULL PRIMARY KEY DEFAULT NEWID(),
                    [Name]        NVARCHAR(200)     NOT NULL,
                    [Description] NVARCHAR(MAX)     NULL,
                    [Version]     NVARCHAR(50)      NOT NULL DEFAULT '1.0.0',
                    [Author]      NVARCHAR(200)     NULL,
                    [Status]      NVARCHAR(20)      NOT NULL DEFAULT 'active',
                    [FilePath]    NVARCHAR(500)     NULL,
                    [CreatedAt]   DATETIME2         NOT NULL DEFAULT GETUTCDATE(),
                    [UpdatedAt]   DATETIME2         NOT NULL DEFAULT GETUTCDATE()
                );");

            await _db.ExecuteAsync($@"
                IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='{EL_TABLE}' AND xtype='U')
                CREATE TABLE [dbo].[{EL_TABLE}] (
                    [PackageId]   UNIQUEIDENTIFIER  NOT NULL,
                    [ElementId]   NVARCHAR(200)     NOT NULL,
                    [ElementType] NVARCHAR(50)      NOT NULL,
                    [ElementName] NVARCHAR(200)     NOT NULL,
                    [AddedAt]     DATETIME2         NOT NULL DEFAULT GETUTCDATE(),
                    PRIMARY KEY ([PackageId], [ElementId])
                );");
        }

        // ── List ──────────────────────────────────────────────────────────────

        public async Task<IReadOnlyList<PackageDto>> ListAsync(string? search = null, string? status = null)
        {
            var where = new List<string>();
            var p = new DynamicParameters();

            if (!string.IsNullOrWhiteSpace(search))
            {
                where.Add("Name LIKE @search");
                p.Add("search", $"%{search}%");
            }
            if (!string.IsNullOrWhiteSpace(status))
            {
                where.Add("Status = @status");
                p.Add("status", status);
            }

            var sql = $"SELECT * FROM [dbo].[{PKG_TABLE}]"
                      + (where.Count > 0 ? " WHERE " + string.Join(" AND ", where) : "")
                      + " ORDER BY UpdatedAt DESC";

            var rows = await _db.QueryAsync(sql, p);
            var packages = rows.Select(MapRow).ToList();

            if (packages.Count > 0)
            {
                var ids = packages.Select(p2 => (object)Guid.Parse(p2.Id)).ToList();
                var elSql = $"SELECT * FROM [dbo].[{EL_TABLE}] WHERE PackageId IN @ids ORDER BY AddedAt";
                var elementsByPackage = (await _db.QueryAsync(elSql, new { ids }))
                    .GroupBy(r => ((Guid)r.PackageId).ToString())
                    .ToDictionary(g => g.Key, g => g.Select(r => MapElement((object)r)).ToList());

                foreach (var pkg in packages)
                {
                    pkg.Elements = elementsByPackage.TryGetValue(pkg.Id, out var els) ? els : new();
                }
            }

            return packages;
        }

        // ── Get ───────────────────────────────────────────────────────────────

        public async Task<PackageDto?> GetAsync(string id)
        {
            var row = await _db.QueryFirstOrDefaultAsync(
                $"SELECT * FROM [dbo].[{PKG_TABLE}] WHERE Id = @id",
                new { id = Guid.Parse(id) });

            if (row == null) return null;
            var pkg = MapRow(row);

            var elements = await _db.QueryAsync(
                $"SELECT * FROM [dbo].[{EL_TABLE}] WHERE PackageId = @packageId ORDER BY AddedAt",
                new { packageId = Guid.Parse(id) });
            pkg.Elements = elements.Select(MapElement).ToList();

            return pkg;
        }

        // ── Create ────────────────────────────────────────────────────────────

        public async Task<PackageDto> CreateAsync(CreatePackageRequest request)
        {
            var id = Guid.NewGuid();
            var safeName = SanitizeFolderName(request.Name);
            var folderPath = Path.Combine(_packagesDir, safeName);
            Directory.CreateDirectory(folderPath);
            Directory.CreateDirectory(Path.Combine(folderPath, "elements"));
            Directory.CreateDirectory(Path.Combine(folderPath, "assets"));

            var now = DateTime.UtcNow;
            var manifest = new PackageManifest
            {
                Id = id.ToString(),
                Name = request.Name,
                Description = request.Description,
                Version = "1.0.0",
                Author = request.Author ?? "Developer",
                CreatedAt = now,
                UpdatedAt = now,
                Elements = new(),
                Dependencies = new(),
            };
            WriteManifest(folderPath, manifest);

            await _db.ExecuteAsync(
                $"INSERT INTO [dbo].[{PKG_TABLE}] (Id, Name, Description, Version, Author, Status, FilePath, CreatedAt, UpdatedAt) " +
                "VALUES (@id, @name, @description, @version, @author, 'active', @filePath, @now, @now)",
                new { id, name = request.Name, description = request.Description, version = "1.0.0", author = request.Author ?? "Developer", filePath = folderPath, now });

            _logger.LogInformation("Package {Name} created at {Path}", request.Name, folderPath);
            return (await GetAsync(id.ToString()))!;
        }

        // ── Update ────────────────────────────────────────────────────────────

        public async Task<PackageDto> UpdateAsync(string id, UpdatePackageRequest request)
        {
            var pkg = await GetAsync(id) ?? throw new KeyNotFoundException($"Package {id} not found");

            var sets = new List<string>();
            var p = new DynamicParameters();
            p.Add("id", Guid.Parse(id));
            p.Add("now", DateTime.UtcNow);

            if (request.Name != null) { sets.Add("Name = @name"); p.Add("name", request.Name); }
            if (request.Description != null) { sets.Add("Description = @description"); p.Add("description", request.Description); }
            if (request.Version != null) { sets.Add("Version = @version"); p.Add("version", request.Version); }
            sets.Add("UpdatedAt = @now");

            await _db.ExecuteAsync(
                $"UPDATE [dbo].[{PKG_TABLE}] SET {string.Join(", ", sets)} WHERE Id = @id", p);

            // Sync manifest
            if (pkg.FilePath != null && Directory.Exists(pkg.FilePath))
            {
                var manifest = ReadManifest(pkg.FilePath);
                if (manifest != null)
                {
                    if (request.Name != null) manifest.Name = request.Name;
                    if (request.Description != null) manifest.Description = request.Description;
                    if (request.Version != null) manifest.Version = request.Version;
                    manifest.UpdatedAt = DateTime.UtcNow;
                    WriteManifest(pkg.FilePath, manifest);
                }
            }

            return (await GetAsync(id))!;
        }

        // ── Delete ────────────────────────────────────────────────────────────

        public async Task<bool> DeleteAsync(string id)
        {
            var pkg = await GetAsync(id);
            if (pkg == null) return false;

            await _db.ExecuteAsync($"DELETE FROM [dbo].[{EL_TABLE}] WHERE PackageId = @id", new { id = Guid.Parse(id) });
            await _db.ExecuteAsync($"DELETE FROM [dbo].[{PKG_TABLE}] WHERE Id = @id", new { id = Guid.Parse(id) });

            if (pkg.FilePath != null && Directory.Exists(pkg.FilePath))
                Directory.Delete(pkg.FilePath, recursive: true);

            _logger.LogInformation("Package {Id} deleted", id);
            return true;
        }

        // ── Status ────────────────────────────────────────────────────────────

        public async Task<PackageDto> SetStatusAsync(string id, string status)
        {
            await _db.ExecuteAsync(
                $"UPDATE [dbo].[{PKG_TABLE}] SET Status = @status, UpdatedAt = @now WHERE Id = @id",
                new { id = Guid.Parse(id), status, now = DateTime.UtcNow });
            return (await GetAsync(id))!;
        }

        // ── Elements ──────────────────────────────────────────────────────────

        public async Task<PackageDto> AddElementAsync(string id, AddElementRequest request)
        {
            var exists = await _db.ExecuteScalarAsync<int>(
                $"SELECT COUNT(1) FROM [dbo].[{EL_TABLE}] WHERE PackageId = @pkgId AND ElementId = @elId",
                new { pkgId = Guid.Parse(id), elId = request.ElementId });

            if (exists == 0)
            {
                await _db.ExecuteAsync(
                    $"INSERT INTO [dbo].[{EL_TABLE}] (PackageId, ElementId, ElementType, ElementName, AddedAt) " +
                    "VALUES (@pkgId, @elId, @elType, @elName, @now)",
                    new { pkgId = Guid.Parse(id), elId = request.ElementId, elType = request.ElementType, elName = request.ElementName, now = DateTime.UtcNow });
            }

            await BumpVersionAndSyncManifest(id);
            return (await GetAsync(id))!;
        }

        public async Task<PackageDto> RemoveElementAsync(string id, string elementId)
        {
            await _db.ExecuteAsync(
                $"DELETE FROM [dbo].[{EL_TABLE}] WHERE PackageId = @pkgId AND ElementId = @elId",
                new { pkgId = Guid.Parse(id), elId = elementId });

            await BumpVersionAndSyncManifest(id);
            return (await GetAsync(id))!;
        }

        // ── Export / Import ───────────────────────────────────────────────────

        public async Task<PackageExportBundle> ExportAsync(string id)
        {
            var pkg = await GetAsync(id) ?? throw new KeyNotFoundException($"Package {id} not found");

            var manifest = pkg.FilePath != null ? ReadManifest(pkg.FilePath) : null;
            manifest ??= new PackageManifest
            {
                Id = pkg.Id, Name = pkg.Name, Description = pkg.Description,
                Version = pkg.Version, Author = pkg.Author,
                CreatedAt = pkg.CreatedAt, UpdatedAt = pkg.UpdatedAt,
                Elements = pkg.Elements.Select(e => new ManifestElementRef { ElementId = e.ElementId, ElementType = e.ElementType, ElementName = e.ElementName }).ToList(),
                Dependencies = pkg.Dependencies,
            };

            _logger.LogInformation("Package {Id} exported", id);
            return new PackageExportBundle { Manifest = manifest };
        }

        public async Task<PackageDto> ImportAsync(PackageExportBundle bundle)
        {
            // Check if already exists
            var existing = await _db.QueryFirstOrDefaultAsync(
                $"SELECT Id FROM [dbo].[{PKG_TABLE}] WHERE Id = @id",
                new { id = Guid.Parse(bundle.Manifest.Id) });

            if (existing != null)
                await DeleteAsync(bundle.Manifest.Id);

            var request = new CreatePackageRequest
            {
                Name = bundle.Manifest.Name,
                Description = bundle.Manifest.Description,
                Author = bundle.Manifest.Author,
            };
            var pkg = await CreateAsync(request);

            foreach (var el in bundle.Manifest.Elements)
            {
                await AddElementAsync(pkg.Id, new AddElementRequest
                {
                    ElementId = el.ElementId,
                    ElementType = el.ElementType,
                    ElementName = el.ElementName,
                });
            }

            return (await GetAsync(pkg.Id))!;
        }

        // ── Helpers ───────────────────────────────────────────────────────────

        private async Task BumpVersionAndSyncManifest(string id)
        {
            var pkg = await GetAsync(id);
            if (pkg == null) return;

            // Bump patch version
            var parts = pkg.Version.Split('.');
            if (parts.Length == 3 && int.TryParse(parts[2], out var patch))
            {
                var newVersion = $"{parts[0]}.{parts[1]}.{patch + 1}";
                await _db.ExecuteAsync(
                    $"UPDATE [dbo].[{PKG_TABLE}] SET Version = @version, UpdatedAt = @now WHERE Id = @id",
                    new { id = Guid.Parse(id), version = newVersion, now = DateTime.UtcNow });
                pkg = await GetAsync(id);
            }

            if (pkg?.FilePath != null && Directory.Exists(pkg.FilePath))
            {
                var manifest = ReadManifest(pkg.FilePath) ?? new PackageManifest();
                manifest.Id = pkg.Id;
                manifest.Name = pkg.Name;
                manifest.Version = pkg.Version;
                manifest.UpdatedAt = DateTime.UtcNow;
                manifest.Elements = pkg.Elements.Select(e => new ManifestElementRef
                {
                    ElementId = e.ElementId,
                    ElementType = e.ElementType,
                    ElementName = e.ElementName,
                }).ToList();
                WriteManifest(pkg.FilePath, manifest);
            }
        }

        private static PackageDto MapRow(dynamic r) => new()
        {
            Id = r.Id.ToString(),
            Name = r.Name,
            Description = r.Description,
            Version = r.Version,
            Author = r.Author,
            Status = r.Status,
            FilePath = r.FilePath,
            CreatedAt = r.CreatedAt,
            UpdatedAt = r.UpdatedAt,
        };

        private static PackageElementDto MapElement(dynamic r) => new()
        {
            ElementId = r.ElementId,
            ElementType = r.ElementType,
            ElementName = r.ElementName,
            AddedAt = r.AddedAt,
        };

        private static string SanitizeFolderName(string name) =>
            string.Concat(name.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c))
                  .Replace(' ', '_')
                  .ToLowerInvariant();

        private void WriteManifest(string folderPath, PackageManifest manifest) =>
            File.WriteAllText(Path.Combine(folderPath, "manifest.json"),
                JsonSerializer.Serialize(manifest, _json));

        private PackageManifest? ReadManifest(string folderPath)
        {
            var path = Path.Combine(folderPath, "manifest.json");
            if (!File.Exists(path)) return null;
            return JsonSerializer.Deserialize<PackageManifest>(File.ReadAllText(path), _json);
        }
    }
}
