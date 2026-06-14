using System.Data;
using System.Text.Json;
using CustomerRelationshipManagement.Api.Models.Packages;
using CustomerRelationshipManagement.Api.Models.Workspace;
using CustomerRelationshipManagement.Core.Entities;
using CustomerRelationshipManagement.Core.Interfaces;
using CustomerRelationshipManagement.MetaORM.Migrators;
using Dapper;

namespace CustomerRelationshipManagement.Api.Services
{
    public class PackageService : IPackageService
    {
        private readonly IDbConnection _db;
        private readonly string _packagesDir;
        private readonly ILogger<PackageService> _logger;
        private readonly IEntityMetadataRepository _metaRepo;
        private readonly ISchemaMigrator _migrator;
        private readonly IPageSchemaService _pageSchemas;
        private readonly IWorkspaceService _workspace;

        private const string PKG_TABLE = "__Packages";
        private const string EL_TABLE = "__PackageElements";
        private const string FORMAT_VERSION = "2.0";
        private const string SUPPORTED_MAJOR = "2";

        private static readonly JsonSerializerOptions _json = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
            WriteIndented = true,
            PropertyNameCaseInsensitive = true,
        };

        private static readonly JsonSerializerOptions _camel = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = false,
            PropertyNameCaseInsensitive = true,
        };

        public PackageService(
            IDbConnection db,
            IConfiguration configuration,
            IWebHostEnvironment env,
            ILogger<PackageService> logger,
            IEntityMetadataRepository metaRepo,
            ISchemaMigrator migrator,
            IPageSchemaService pageSchemas,
            IWorkspaceService workspace)
        {
            _db = db;
            _logger = logger;
            _metaRepo = metaRepo;
            _migrator = migrator;
            _pageSchemas = pageSchemas;
            _workspace = workspace;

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
                    pkg.Elements = elementsByPackage.TryGetValue(pkg.Id, out var els) ? els : new();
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
            // Cross-package uniqueness: reject if this element is already owned by another package.
            var claimedBy = await _db.QueryFirstOrDefaultAsync(
                $"SELECT p.Name FROM [dbo].[{EL_TABLE}] pe " +
                $"JOIN [dbo].[{PKG_TABLE}] p ON p.Id = pe.PackageId " +
                "WHERE pe.ElementId = @elId AND pe.PackageId != @pkgId",
                new { elId = request.ElementId, pkgId = Guid.Parse(id) });

            if (claimedBy != null)
                throw new InvalidOperationException(
                    $"The object is already included in another package and cannot be added again");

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

        public async Task<IReadOnlyDictionary<string, string>> GetClaimedElementsAsync(string? excludePackageId = null)
        {
            string sql = $"SELECT pe.ElementId, p.Name AS PackageName " +
                         $"FROM [dbo].[{EL_TABLE}] pe " +
                         $"JOIN [dbo].[{PKG_TABLE}] p ON p.Id = pe.PackageId";

            object? param = null;
            if (!string.IsNullOrWhiteSpace(excludePackageId) && Guid.TryParse(excludePackageId, out var excludeGuid))
            {
                sql += " WHERE pe.PackageId != @excludeId";
                param = new { excludeId = excludeGuid };
            }

            var rows = await _db.QueryAsync(sql, param);
            return rows.ToDictionary(
                r => (string)r.ElementId,
                r => (string)r.PackageName);
        }

        public async Task<PackageDto> RemoveElementAsync(string id, string elementId)
        {
            await _db.ExecuteAsync(
                $"DELETE FROM [dbo].[{EL_TABLE}] WHERE PackageId = @pkgId AND ElementId = @elId",
                new { pkgId = Guid.Parse(id), elId = elementId });

            await BumpVersionAndSyncManifest(id);
            return (await GetAsync(id))!;
        }

        // ── Export ────────────────────────────────────────────────────────────

        public async Task<ExportResult> ExportAsync(string id)
        {
            var pkg = await GetAsync(id) ?? throw new KeyNotFoundException($"Package {id} not found");

            var bundle = new PackageExportBundle
            {
                FormatVersion = FORMAT_VERSION,
                Manifest = new PackageManifest
                {
                    Id = pkg.Id,
                    Name = pkg.Name,
                    Description = pkg.Description,
                    Version = pkg.Version,
                    Author = pkg.Author,
                    CreatedAt = pkg.CreatedAt,
                    UpdatedAt = pkg.UpdatedAt,
                    Elements = new(),
                    Dependencies = pkg.Dependencies,
                },
                ElementData = new(),
            };

            var warnings = new List<ExportWarning>();

            foreach (var el in pkg.Elements)
            {
                var key = $"{el.ElementType}:{el.ElementName}";
                var data = await ResolveElementDataAsync(el.ElementType, el.ElementId, el.ElementName);

                if (data == null)
                {
                    warnings.Add(new ExportWarning
                    {
                        ElementType = el.ElementType,
                        ElementName = el.ElementName,
                        Reason = "Element not found in this environment",
                    });
                    continue;
                }

                bundle.Manifest.Elements.Add(new ManifestElementRef
                {
                    ElementType = el.ElementType,
                    ElementName = el.ElementName,
                });
                bundle.ElementData[key] = JsonSerializer.SerializeToElement(data, new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                    PropertyNameCaseInsensitive = true,
                });
            }

            _logger.LogInformation("Package {Id} exported ({Elements} elements, {Warnings} warnings)", id, bundle.ElementData.Count, warnings.Count);
            return new ExportResult { Bundle = bundle, Warnings = warnings };
        }

        // ── Import Preview ────────────────────────────────────────────────────

        public async Task<ImportPreviewResult> PreviewImportAsync(PackageExportBundle bundle)
        {
            ValidateBundle(bundle);

            var result = new ImportPreviewResult
            {
                PackageName = bundle.Manifest.Name,
                PackageVersion = bundle.Manifest.Version,
                FormatVersionCompatible = true,
            };

            foreach (var el in bundle.Manifest.Elements)
            {
                var key = $"{el.ElementType}:{el.ElementName}";
                var preview = new ImportPreviewElement
                {
                    ElementType = el.ElementType,
                    ElementName = el.ElementName,
                };

                if (!bundle.ElementData.TryGetValue(key, out var incoming) || incoming == null)
                {
                    preview.Status = "missing_source";
                    result.Elements.Add(preview);
                    continue;
                }

                preview.Incoming = incoming;

                var existing = await ResolveElementDataAsync(el.ElementType, null, el.ElementName);
                if (existing == null)
                {
                    preview.Status = "new";
                }
                else
                {
                    var existingJson = JsonSerializer.Serialize(existing, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
                    var incomingJson = incoming.Value.GetRawText();

                    if (NormalizeJson(existingJson) == NormalizeJson(incomingJson))
                    {
                        preview.Status = "identical";
                    }
                    else
                    {
                        preview.Status = "conflict";
                        preview.Existing = JsonSerializer.SerializeToElement(existing, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
                    }
                }

                result.Elements.Add(preview);
            }

            // Check dependencies
            foreach (var dep in bundle.Manifest.Dependencies)
            {
                var installed = await _db.ExecuteScalarAsync<int>(
                    $"SELECT COUNT(1) FROM [dbo].[{PKG_TABLE}] WHERE Name = @name AND Status = 'active'",
                    new { name = dep }) > 0;
                result.DependencyWarnings.Add(new DependencyWarning { PackageName = dep, Installed = installed });
            }

            return result;
        }

        // ── Import Apply ──────────────────────────────────────────────────────

        public async Task<ImportResult> ApplyImportAsync(PackageExportBundle bundle, Dictionary<string, string> resolutions)
        {
            ValidateBundle(bundle);

            var summary = new ImportSummary();
            var outcomes = new List<ImportElementOutcome>();
            var errors = new List<string>();

            // Write in dependency order: entities → page schemas → workspace
            var ordered = bundle.Manifest.Elements
                .OrderBy(e => e.ElementType switch { "entity" => 0, "page_schema" => 1, "workspace" => 2, _ => 3 })
                .ToList();

            foreach (var el in ordered)
            {
                var key = $"{el.ElementType}:{el.ElementName}";
                var outcome = new ImportElementOutcome { ElementType = el.ElementType, ElementName = el.ElementName };

                if (!bundle.ElementData.TryGetValue(key, out var incoming) || incoming == null)
                {
                    outcome.Outcome = "skipped";
                    summary.Skipped++;
                    outcomes.Add(outcome);
                    continue;
                }

                var existing = await ResolveElementDataAsync(el.ElementType, null, el.ElementName);
                bool isNew = existing == null;
                bool isConflict = !isNew;

                if (isConflict)
                {
                    var resolution = resolutions.TryGetValue(key, out var r) ? r : "skip";
                    if (resolution == "skip")
                    {
                        outcome.Outcome = "skipped";
                        summary.Skipped++;
                        outcomes.Add(outcome);
                        continue;
                    }
                }

                try
                {
                    await WriteElementAsync(el.ElementType, el.ElementName, incoming.Value, isNew);
                    outcome.Outcome = isNew ? "created" : "updated";
                    if (isNew) summary.Created++; else summary.Updated++;
                }
                catch (Exception ex)
                {
                    outcome.Outcome = "failed";
                    summary.Failed++;
                    errors.Add($"{key}: {ex.Message}");
                    _logger.LogError(ex, "Failed to import element {Key}", key);
                }

                outcomes.Add(outcome);
            }

            // Register package in DB
            var existingPkg = await _db.QueryFirstOrDefaultAsync(
                $"SELECT Id FROM [dbo].[{PKG_TABLE}] WHERE Name = @name", new { name = bundle.Manifest.Name });

            string pkgId;
            if (existingPkg != null)
            {
                pkgId = existingPkg.Id.ToString();
                await _db.ExecuteAsync(
                    $"UPDATE [dbo].[{PKG_TABLE}] SET Version = @version, Description = @desc, Author = @author, Status = 'active', UpdatedAt = @now WHERE Id = @id",
                    new { id = Guid.Parse(pkgId), version = bundle.Manifest.Version, desc = bundle.Manifest.Description, author = bundle.Manifest.Author, now = DateTime.UtcNow });
                await _db.ExecuteAsync($"DELETE FROM [dbo].[{EL_TABLE}] WHERE PackageId = @id", new { id = Guid.Parse(pkgId) });
            }
            else
            {
                pkgId = bundle.Manifest.Id;
                if (!Guid.TryParse(pkgId, out _)) pkgId = Guid.NewGuid().ToString();

                await _db.ExecuteAsync(
                    $"INSERT INTO [dbo].[{PKG_TABLE}] (Id, Name, Description, Version, Author, Status, FilePath, CreatedAt, UpdatedAt) " +
                    "VALUES (@id, @name, @desc, @version, @author, 'active', NULL, @now, @now)",
                    new { id = Guid.Parse(pkgId), name = bundle.Manifest.Name, desc = bundle.Manifest.Description, version = bundle.Manifest.Version, author = bundle.Manifest.Author, now = DateTime.UtcNow });
            }

            foreach (var el in bundle.Manifest.Elements)
            {
                var elOutcome = outcomes.FirstOrDefault(o => o.ElementType == el.ElementType && o.ElementName == el.ElementName);
                if (elOutcome?.Outcome == "failed" || elOutcome?.Outcome == "skipped") continue;

                await _db.ExecuteAsync(
                    $"IF NOT EXISTS (SELECT 1 FROM [dbo].[{EL_TABLE}] WHERE PackageId = @pkgId AND ElementId = @elId) " +
                    $"INSERT INTO [dbo].[{EL_TABLE}] (PackageId, ElementId, ElementType, ElementName, AddedAt) VALUES (@pkgId, @elId, @elType, @elName, @now)",
                    new { pkgId = Guid.Parse(pkgId), elId = $"{el.ElementType}:{el.ElementName}", elType = el.ElementType, elName = el.ElementName, now = DateTime.UtcNow });
            }

            // Dependency warnings
            var depWarnings = new List<DependencyWarning>();
            foreach (var dep in bundle.Manifest.Dependencies)
            {
                var installed = await _db.ExecuteScalarAsync<int>(
                    $"SELECT COUNT(1) FROM [dbo].[{PKG_TABLE}] WHERE Name = @name AND Status = 'active'", new { name = dep }) > 0;
                depWarnings.Add(new DependencyWarning { PackageName = dep, Installed = installed });
            }

            return new ImportResult
            {
                PackageId = pkgId,
                PackageName = bundle.Manifest.Name,
                PackageVersion = bundle.Manifest.Version,
                Summary = summary,
                Elements = outcomes,
                Errors = errors,
                DependencyWarnings = depWarnings,
            };
        }

        // ── Element resolvers (T004) ──────────────────────────────────────────

        private async Task<object?> ResolveElementDataAsync(string elementType, string? elementId, string elementName)
        {
            return elementType switch
            {
                "entity" => await GetEntityDataAsync(elementName),
                "page_schema" => GetPageSchemaData(elementId, elementName),
                "workspace" => GetWorkspaceSectionData(elementName),
                _ => null,
            };
        }

        private async Task<object?> GetEntityDataAsync(string entityName)
        {
            try { return await _metaRepo.GetByNameAsync(entityName); }
            catch { return null; }
        }

        private object? GetPageSchemaData(string? elementId, string elementName)
        {
            if (elementId != null)
            {
                var byId = _pageSchemas.Get(elementId);
                if (byId != null) return byId;
            }
            // Fall back to logical name match
            var meta = _pageSchemas.List().FirstOrDefault(s =>
                string.Equals(s.Name, elementName, StringComparison.OrdinalIgnoreCase));
            return meta != null ? _pageSchemas.Get(meta.Id) : null;
        }

        private object? GetWorkspaceSectionData(string sectionLabel)
        {
            var workspace = _workspace.Get();
            return workspace.Sections.FirstOrDefault(s =>
                string.Equals(s.Label, sectionLabel, StringComparison.OrdinalIgnoreCase));
        }

        // ── Element writers ───────────────────────────────────────────────────

        private async Task WriteElementAsync(string elementType, string elementName, JsonElement data, bool isNew)
        {
            switch (elementType)
            {
                case "entity":
                    await WriteEntityAsync(elementName, data, isNew);
                    break;
                case "page_schema":
                    WritePageSchema(elementName, data, isNew);
                    break;
                case "workspace":
                    WriteWorkspaceSection(elementName, data, isNew);
                    break;
                default:
                    throw new InvalidOperationException($"Unknown element type: {elementType}");
            }
        }

        private async Task WriteEntityAsync(string entityName, JsonElement data, bool isNew)
        {
            var entity = JsonSerializer.Deserialize<MetaEntity>(data.GetRawText(), new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
            }) ?? throw new InvalidOperationException($"Failed to deserialize entity '{entityName}'");

            entity.Name = entityName;
            if (string.IsNullOrWhiteSpace(entity.TableName))
                entity.TableName = $"__{entityName}";

            if (isNew)
            {
                entity.Id = Guid.NewGuid();
                foreach (var f in entity.Fields) { f.Id = Guid.NewGuid(); f.EntityId = entity.Id; }
                await _metaRepo.CreateAsync(entity);
                await _migrator.CreateTableAsync(entity);
            }
            else
            {
                var existing = await _metaRepo.GetByNameAsync(entityName);
                entity.Id = existing.Id;
                foreach (var f in entity.Fields) { f.EntityId = entity.Id; }
                await _metaRepo.UpdateAsync(entity);
                await _migrator.MigrateAsync(existing, entity);
            }
        }

        private void WritePageSchema(string schemaName, JsonElement data, bool isNew)
        {
            var schema = JsonSerializer.Deserialize<Api.Models.PageSchema.PageSchemaDto>(data.GetRawText(), new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
            }) ?? throw new InvalidOperationException($"Failed to deserialize page schema '{schemaName}'");

            schema.Name = schemaName;

            if (isNew)
            {
                schema.Id = string.Empty;
                _pageSchemas.Create(schema);
            }
            else
            {
                var existing = _pageSchemas.List().FirstOrDefault(s =>
                    string.Equals(s.Name, schemaName, StringComparison.OrdinalIgnoreCase));
                if (existing != null)
                    _pageSchemas.Update(existing.Id, schema);
                else
                    _pageSchemas.Create(schema);
            }
        }

        private void WriteWorkspaceSection(string sectionLabel, JsonElement data, bool isNew)
        {
            var section = JsonSerializer.Deserialize<WorkspaceSectionDto>(data.GetRawText(), new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
            }) ?? throw new InvalidOperationException($"Failed to deserialize workspace section '{sectionLabel}'");

            section.Label = sectionLabel;

            var workspace = _workspace.Get();
            if (isNew)
            {
                section.Id = Guid.NewGuid().ToString();
                section.Order = workspace.Sections.Count;
                workspace.Sections.Add(section);
            }
            else
            {
                var idx = workspace.Sections.FindIndex(s =>
                    string.Equals(s.Label, sectionLabel, StringComparison.OrdinalIgnoreCase));
                if (idx >= 0)
                {
                    section.Id = workspace.Sections[idx].Id;
                    section.Order = workspace.Sections[idx].Order;
                    workspace.Sections[idx] = section;
                }
                else
                {
                    section.Id = Guid.NewGuid().ToString();
                    section.Order = workspace.Sections.Count;
                    workspace.Sections.Add(section);
                }
            }
            _workspace.Save(workspace);
        }

        // ── Validation ────────────────────────────────────────────────────────

        private static void ValidateBundle(PackageExportBundle bundle)
        {
            if (bundle.Manifest == null)
                throw new InvalidOperationException("Bundle manifest is missing.");

            var major = bundle.FormatVersion?.Split('.').FirstOrDefault();
            if (major != SUPPORTED_MAJOR)
                throw new InvalidOperationException(
                    $"Bundle format version '{bundle.FormatVersion}' is not compatible. Supported major version: {SUPPORTED_MAJOR}.");
        }

        // ── Helpers ───────────────────────────────────────────────────────────

        private async Task BumpVersionAndSyncManifest(string id)
        {
            var pkg = await GetAsync(id);
            if (pkg == null) return;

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
                    ElementType = e.ElementType,
                    ElementName = e.ElementName,
                }).ToList();
                WriteManifest(pkg.FilePath, manifest);
            }
        }

        private static string NormalizeJson(string json)
        {
            try
            {
                var doc = JsonDocument.Parse(json);
                return JsonSerializer.Serialize(doc, new JsonSerializerOptions { WriteIndented = false });
            }
            catch { return json; }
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
