using CustomerRelationshipManagement.CodeGenerator.Models;
using CustomerRelationshipManagement.CodeGenerator.Templates;
using CustomerRelationshipManagement.Core.Entities;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.ComponentModel.DataAnnotations;
using System.Reflection;
using System.Text.Json;

namespace CustomerRelationshipManagement.CodeGenerator.Compilers;

public class RuntimeClassGenerator
{
    private readonly DynamicAssemblyBuilder _assemblyBuilder;
    private readonly TypeCache _typeCache;
    private readonly ILogger<RuntimeClassGenerator> _logger;
    private readonly string _projectPath;
    private readonly string _outputPath;
    private readonly IConfiguration _configuration;

    public RuntimeClassGenerator(ILogger<RuntimeClassGenerator> logger = null, IConfiguration configuration = null)
    {
        _assemblyBuilder = new DynamicAssemblyBuilder();
        _typeCache = new TypeCache();
        _logger = logger;
        _configuration = configuration;

        // Определяем пути относительно текущей сборки
        var currentDir = AppDomain.CurrentDomain.BaseDirectory;
        var apiProjectDir = GetApiProjectDirectory(currentDir);

        // Получаем путь из конфигурации или используем относительный путь по умолчанию
        var configuredPath = _configuration?["CodeGeneration:OutputPath"] ?? "..\\CustomerRelationshipManagement.Configuration\\Generated";

        // Преобразуем относительный путь в абсолютный
        _outputPath = Path.GetFullPath(Path.Combine(apiProjectDir, configuredPath));
        _projectPath = Path.GetFullPath(Path.Combine(apiProjectDir, "..", "CustomerRelationshipManagement.Configuration"));

        // Создаем директории
        try
        {
            if (!Directory.Exists(_outputPath))
            {
                Directory.CreateDirectory(_outputPath);
            }

            // Создаем вложенные папки
            Directory.CreateDirectory(Path.Combine(_outputPath, "Entities"));
            Directory.CreateDirectory(Path.Combine(_outputPath, "Assemblies"));

            _logger?.LogInformation("Output path: {OutputPath}", _outputPath);
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Failed to create output directory");
        }
    }

    private string GetApiProjectDirectory(string currentDir)
    {
        // Ищем директорию API проекта
        var directory = new DirectoryInfo(currentDir);

        while (directory != null)
        {
            if (directory.GetFiles("*.csproj").Any(f => f.Name.Contains("CustomerRelationshipManagement.Api")))
            {
                return directory.FullName;
            }
            directory = directory.Parent;
        }

        // Если не нашли, возвращаем текущую директорию
        return currentDir;
    }

    public async Task<GeneratedClass> GenerateClassAsync(MetaEntity entity)
    {
        // Проверяем кеш
        var cached = _typeCache.Get(entity.Id);
        if (cached != null)
            return cached;

        // Генерируем исходный код
        var sourceCode = ClassTemplate.Generate(entity);
        var className = SanitizeClassName(entity.Name);

        // Сохраняем исходный код в проект Configuration
        await SaveSourceCodeToProjectAsync(entity, sourceCode);

        // Компилируем в сборку
        var compilationResult = await CompileToAssemblyAsync(sourceCode, className);

        if (!compilationResult.Success)
        {
            var errors = string.Join(", ", compilationResult.Errors);
            _logger?.LogError("Failed to generate class {ClassName}: {Errors}", className, errors);
            throw new InvalidOperationException($"Failed to generate class {className}: {errors}");
        }

        // Сохраняем сборку
        await SaveAssemblyToProjectAsync(compilationResult.Assembly, className);

        // Загружаем сборку
        var assemblyPath = Path.Combine(_outputPath, "Assemblies", $"{className}.dll");
        var assembly = Assembly.LoadFrom(assemblyPath);
        var type = assembly.GetType($"CustomerRelationshipManagement.Configuration.Generated.{className}");

        var generatedClass = new GeneratedClass
        {
            ClassName = className,
            FullName = $"CustomerRelationshipManagement.Configuration.Generated.{className}",
            Namespace = "CustomerRelationshipManagement.Configuration.Generated",
            Type = type,
            SourceCode = sourceCode,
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

        // Кешируем
        _typeCache.Set(entity.Id, generatedClass);

        // Обновляем файл проекта, чтобы включить сгенерированные файлы
        await UpdateProjectFileAsync();

        return generatedClass;
    }

    private async Task SaveSourceCodeToProjectAsync(MetaEntity entity, string sourceCode)
    {
        try
        {
            var entitiesDir = Path.Combine(_outputPath, "Entities");
            var fileName = $"{SanitizeFileName(entity.Name)}.cs";
            var filePath = Path.Combine(entitiesDir, fileName);

            // Добавляем заголовок
            var header = $$"""
                // ------------------------------------------------------------
                // Auto-generated by CRM CodeGenerator
                // Entity: {{entity.Name}}
                // Table: {{entity.TableName}}
                // Generated at: {{DateTime.Now:yyyy-MM-dd HH:mm:ss}}
                // Version: {{entity.SchemaVersion}}
                // ------------------------------------------------------------
                
                namespace CustomerRelationshipManagement.Configuration.Generated;
                
                """;

            var fullSourceCode = header + sourceCode;
            await File.WriteAllTextAsync(filePath, fullSourceCode);

            _logger?.LogInformation("Source code saved to {FilePath}", filePath);
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Failed to save source code for {EntityName}", entity.Name);
            throw;
        }
    }

    private async Task<CompilationResult> CompileToAssemblyAsync(string sourceCode, string className)
    {
        var result = new CompilationResult();

        // Добавляем необходимые using
        var fullSource = $$"""
            using System;
            using System.Collections.Generic;
            using System.ComponentModel.DataAnnotations;
            using System.ComponentModel.DataAnnotations.Schema;
            using System.Text.Json.Serialization;
            
            {{sourceCode}}
            """;

        // Настраиваем компиляцию
        var syntaxTree = CSharpSyntaxTree.ParseText(fullSource);

        // Ссылки на сборки
        var references = new List<MetadataReference>
        {
            MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
            MetadataReference.CreateFromFile(typeof(Enumerable).Assembly.Location),
            MetadataReference.CreateFromFile(typeof(RequiredAttribute).Assembly.Location),
            MetadataReference.CreateFromFile(typeof(JsonSerializer).Assembly.Location),
            MetadataReference.CreateFromFile(Assembly.Load("System.Runtime").Location),
            MetadataReference.CreateFromFile(Assembly.Load("System.Collections").Location),
            MetadataReference.CreateFromFile(Assembly.Load("System.ComponentModel.Annotations").Location),
            MetadataReference.CreateFromFile(Assembly.Load("System.Text.Json").Location),
            MetadataReference.CreateFromFile(typeof(Core.Entities.MetaEntity).Assembly.Location),
            MetadataReference.CreateFromFile(typeof(Attributes.DynamicEntityAttribute).Assembly.Location)
        };

        var compilation = CSharpCompilation.Create(
            $"{className}.dll",
            new[] { syntaxTree },
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary)
                .WithOptimizationLevel(OptimizationLevel.Release)
        );

        var assemblyPath = Path.Combine(_outputPath, "Assemblies", $"{className}.dll");

        using var fs = new FileStream(assemblyPath, FileMode.Create);
        var emitResult = await Task.Run(() => compilation.Emit(fs));

        if (emitResult.Success)
        {
            result.Success = true;
            result.Assembly = Assembly.LoadFrom(assemblyPath);
            result.AssemblySize = fs.Length;
        }
        else
        {
            foreach (var diagnostic in emitResult.Diagnostics)
            {
                if (diagnostic.Severity == DiagnosticSeverity.Error)
                {
                    result.AddError(diagnostic.ToString());
                }
            }
        }

        return result;
    }

    private async Task SaveAssemblyToProjectAsync(Assembly assembly, string className)
    {
        try
        {
            var assemblyPath = Path.Combine(_outputPath, "Assemblies", $"{className}.dll");

            if (File.Exists(assemblyPath))
            {
                _logger?.LogInformation("Assembly saved to {AssemblyPath}", assemblyPath);
            }
            else
            {
                _logger?.LogWarning("Assembly not found at {AssemblyPath}", assemblyPath);
            }
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Failed to save assembly for {ClassName}", className);
        }
    }

    private async Task UpdateProjectFileAsync()
    {
        try
        {
            var csprojPath = Path.Combine(_projectPath, "CustomerRelationshipManagement.Configuration.csproj");

            if (!File.Exists(csprojPath))
            {
                _logger?.LogWarning("Project file not found at {CsprojPath}", csprojPath);
                return;
            }

            var csprojContent = await File.ReadAllTextAsync(csprojPath);

            // Проверяем, есть ли уже включение Generated папки
            if (!csprojContent.Contains("<Compile Include=\"Generated\\**\\*.cs\""))
            {
                // Добавляем wildcard include в csproj
                var newContent = csprojContent.Replace(
                    "</Project>",
                    @"  <ItemGroup>
        <Compile Include=""Generated\**\*.cs"" Condition=""Exists('Generated\**\*.cs')"" />
    </ItemGroup>
</Project>");

                await File.WriteAllTextAsync(csprojPath, newContent);
                _logger?.LogInformation("Updated project file to include generated files");
            }
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Failed to update project file");
        }
    }

    public async Task<GeneratedClass> UpdateClassAsync(MetaEntity entity)
    {
        _typeCache.Remove(entity.Id);
        return await GenerateClassAsync(entity);
    }

    public void RemoveClass(Guid entityId)
    {
        var generatedClass = _typeCache.Get(entityId);
        if (generatedClass != null)
        {
            // Удаляем файлы из проекта
            var csPath = Path.Combine(_outputPath, "Entities", $"{generatedClass.ClassName}.cs");
            if (File.Exists(csPath))
            {
                File.Delete(csPath);
                _logger?.LogInformation("Deleted source file: {CsPath}", csPath);
            }

            var dllPath = Path.Combine(_outputPath, "Assemblies", $"{generatedClass.ClassName}.dll");
            if (File.Exists(dllPath))
            {
                File.Delete(dllPath);
                _logger?.LogInformation("Deleted assembly: {DllPath}", dllPath);
            }
        }

        _typeCache.Remove(entityId);
    }

    private string SanitizeClassName(string name)
    {
        if (string.IsNullOrEmpty(name))
            return "DynamicEntity";

        var sanitized = new string(name.Where(c => char.IsLetterOrDigit(c)).ToArray());

        if (string.IsNullOrEmpty(sanitized))
            return "DynamicEntity";

        if (char.IsLower(sanitized[0]))
            sanitized = char.ToUpper(sanitized[0]) + sanitized.Substring(1);

        return sanitized;
    }

    private string SanitizeFileName(string name)
    {
        var invalidChars = Path.GetInvalidFileNameChars();
        var sanitized = new string(name.Where(c => !invalidChars.Contains(c)).ToArray());
        return string.IsNullOrEmpty(sanitized) ? "DynamicEntity" : sanitized;
    }
}