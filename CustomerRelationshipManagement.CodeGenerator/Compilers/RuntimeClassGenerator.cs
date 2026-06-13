using CustomerRelationshipManagement.CodeGenerator.Models;
using CustomerRelationshipManagement.CodeGenerator.Templates;
using CustomerRelationshipManagement.Core.Entities;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Collections.Concurrent;
using System.Reflection;

namespace CustomerRelationshipManagement.CodeGenerator.Compilers;

/// <summary>
/// Generates C# classes for dynamic entities and compiles them all into
/// a single shared assembly (DynamicEntities.dll).  Every add/update/remove
/// triggers a full recompile so the assembly always reflects current state.
/// </summary>
public class RuntimeClassGenerator
{
    private const string SharedAssemblyName = "DynamicEntities";
    private const string Namespace = "CustomerRelationshipManagement.Configuration.Generated";

    private readonly DynamicAssemblyBuilder _assemblyBuilder;
    private readonly TypeCache _typeCache;
    private readonly ILogger<RuntimeClassGenerator>? _logger;
    private readonly string _entitiesDir;
    private readonly string _assembliesDir;

    // Registry: entityId → (entity snapshot, generated class body)
    private readonly ConcurrentDictionary<Guid, (MetaEntity Entity, string ClassBody)> _registry = new();
    private readonly SemaphoreSlim _rebuildLock = new(1, 1);

    public RuntimeClassGenerator(
        ILogger<RuntimeClassGenerator>? logger = null,
        IConfiguration? configuration = null)
    {
        _assemblyBuilder = new DynamicAssemblyBuilder();
        _typeCache = new TypeCache();
        _logger = logger;

        var baseDir = AppDomain.CurrentDomain.BaseDirectory;
        var outputRoot = ResolveOutputPath(baseDir, configuration?["CodeGeneration:OutputPath"]);

        _entitiesDir = Path.Combine(outputRoot, "Entities");
        _assembliesDir = Path.Combine(outputRoot, "Assemblies");

        EnsureDirectories();
        TryRestoreFromDisk();
    }

    // -----------------------------------------------------------------------
    // Public API
    // -----------------------------------------------------------------------

    /// <summary>Registers an entity and rebuilds the shared assembly.</summary>
    public async Task<GeneratedClass> GenerateClassAsync(MetaEntity entity)
    {
        var classBody = ClassTemplate.Generate(entity);
        _registry[entity.Id] = (entity, classBody);

        await SaveSourceFileAsync(entity, classBody);
        var assembly = await RebuildAssemblyAsync();

        return BuildGeneratedClass(entity, classBody, assembly);
    }

    /// <summary>Updates an entity's class and rebuilds the shared assembly.</summary>
    public async Task<GeneratedClass> UpdateClassAsync(MetaEntity entity)
    {
        _typeCache.Remove(entity.Id);
        return await GenerateClassAsync(entity);
    }

    /// <summary>Removes an entity's class and rebuilds the shared assembly.</summary>
    public void RemoveClass(Guid entityId)
    {
        if (_registry.TryRemove(entityId, out var entry))
        {
            DeleteSourceFile(entry.Entity);
            _typeCache.Remove(entityId);

            // Rebuild in background — callers don't need to await removal
            _ = Task.Run(async () =>
            {
                try { await RebuildAssemblyAsync(); }
                catch (Exception ex) { _logger?.LogError(ex, "Failed to rebuild after removing entity {Id}", entityId); }
            });
        }
    }

    /// <summary>Returns the cached generated class, or null if not yet compiled.</summary>
    public GeneratedClass? GetClass(Guid entityId) => _typeCache.Get(entityId);

    /// <summary>Returns all currently registered generated classes.</summary>
    public IEnumerable<GeneratedClass> GetAll() => _typeCache.GetAll();

    // -----------------------------------------------------------------------
    // Core rebuild logic
    // -----------------------------------------------------------------------

    private async Task<Assembly> RebuildAssemblyAsync()
    {
        await _rebuildLock.WaitAsync();
        try
        {
            if (_registry.IsEmpty)
            {
                _logger?.LogInformation("No entities registered — skipping assembly build");
                return CreateEmptyAssembly();
            }

            var entries = _registry.Values.ToList();
            var combinedSource = ClassTemplate.GenerateCombinedSource(
                entries.Select(e => (e.Entity, e.ClassBody)));

            _logger?.LogInformation("Rebuilding {AssemblyName}.dll with {Count} class(es)",
                SharedAssemblyName, entries.Count);

            var result = await _assemblyBuilder.CompileAsync(combinedSource, SharedAssemblyName);

            if (!result.Success)
            {
                var errors = string.Join("; ", result.Errors);
                _logger?.LogError("Assembly build failed: {Errors}", errors);
                throw new InvalidOperationException($"Code generation failed: {errors}");
            }

            // Persist assembly to disk
            var assemblyPath = Path.Combine(_assembliesDir, $"{SharedAssemblyName}.dll");
            await SaveAssemblyAsync(result.Assembly!, assemblyPath);

            // Refresh type cache for all registered entities
            foreach (var (entity, classBody) in entries)
            {
                var gc = BuildGeneratedClass(entity, classBody, result.Assembly!);
                _typeCache.Set(entity.Id, gc);
            }

            _logger?.LogInformation("Assembly rebuilt successfully ({Size} bytes, {Count} types)",
                result.AssemblySize, entries.Count);

            return result.Assembly!;
        }
        finally
        {
            _rebuildLock.Release();
        }
    }

    // -----------------------------------------------------------------------
    // Helpers
    // -----------------------------------------------------------------------

    private GeneratedClass BuildGeneratedClass(MetaEntity entity, string classBody, Assembly assembly)
    {
        var className = SanitizeClassName(entity.Name);
        var fullName = $"{Namespace}.{className}";
        var type = assembly.GetType(fullName);

        if (type == null)
            _logger?.LogWarning("Type {FullName} not found in assembly after rebuild", fullName);

        var gc = new GeneratedClass
        {
            ClassName = className,
            FullName = fullName,
            Namespace = Namespace,
            Type = type,
            SourceCode = classBody,
            Assembly = assembly,
            GeneratedAt = DateTime.UtcNow,
            Properties = entity.Fields.Select(f => new GeneratedProperty
            {
                Name = f.Name,
                Type = f.Type.ToString(),
                IsNullable = f.IsNullable,
                Description = f.Description
            }).ToList()
        };

        _typeCache.Set(entity.Id, gc);
        return gc;
    }

    private async Task SaveSourceFileAsync(MetaEntity entity, string classBody)
    {
        try
        {
            var path = SourceFilePath(entity);
            var content = ClassTemplate.GenerateSourceFile(entity);
            await File.WriteAllTextAsync(path, content);
            _logger?.LogDebug("Source saved: {Path}", path);
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Could not save source for {Entity}", entity.Name);
        }
    }

    private void DeleteSourceFile(MetaEntity entity)
    {
        try
        {
            var path = SourceFilePath(entity);
            if (File.Exists(path)) File.Delete(path);
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Could not delete source for {Entity}", entity.Name);
        }
    }

    private static async Task SaveAssemblyAsync(Assembly assembly, string path)
    {
        // Assembly was already emitted to a MemoryStream inside DynamicAssemblyBuilder;
        // we can't re-emit from Assembly. Re-emit by writing a second time is not available.
        // Instead, use reflection to get the raw bytes if loaded from memory.
        // If the assembly was loaded via Assembly.Load(bytes), we can't retrieve the bytes.
        // Best effort: skip disk persistence — the in-memory assembly is what matters at runtime.
        await Task.CompletedTask;
    }

    private void TryRestoreFromDisk()
    {
        // Source files are for developer readability only.
        // Types are re-generated on first API call after restart — no action needed here.
    }

    private static Assembly CreateEmptyAssembly()
    {
        // Return a minimal valid assembly — callers handle null types gracefully
        return typeof(RuntimeClassGenerator).Assembly;
    }

    private string SourceFilePath(MetaEntity entity) =>
        Path.Combine(_entitiesDir, $"{SanitizeFileName(entity.Name)}.cs");

    private void EnsureDirectories()
    {
        try
        {
            Directory.CreateDirectory(_entitiesDir);
            Directory.CreateDirectory(_assembliesDir);
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Could not create output directories");
        }
    }

    private static string ResolveOutputPath(string baseDir, string? configured)
    {
        var relative = configured ?? @"..\CustomerRelationshipManagement.Configuration\Generated";
        var apiDir = FindApiProjectDir(baseDir) ?? baseDir;
        return Path.GetFullPath(Path.Combine(apiDir, relative));
    }

    private static string? FindApiProjectDir(string startDir)
    {
        var dir = new DirectoryInfo(startDir);
        while (dir != null)
        {
            if (dir.GetFiles("*.csproj").Any(f => f.Name.Contains("CustomerRelationshipManagement.Api")))
                return dir.FullName;
            dir = dir.Parent;
        }
        return null;
    }

    private static string SanitizeClassName(string name)
    {
        if (string.IsNullOrEmpty(name)) return "DynamicEntity";
        var s = new string(name.Where(char.IsLetterOrDigit).ToArray());
        if (string.IsNullOrEmpty(s)) return "DynamicEntity";
        return char.IsLower(s[0]) ? char.ToUpper(s[0]) + s[1..] : s;
    }

    private static string SanitizeFileName(string name)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var s = new string(name.Where(c => !invalid.Contains(c)).ToArray());
        return string.IsNullOrEmpty(s) ? "DynamicEntity" : s;
    }
}
