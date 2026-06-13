using CustomerRelationshipManagement.CodeGenerator.Models;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using System.Collections.Concurrent;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace CustomerRelationshipManagement.CodeGenerator.Compilers
{
    /// <summary>
    /// Построитель динамических сборок с кешированием
    /// </summary>
    public class DynamicAssemblyBuilder
    {
        private readonly ConcurrentDictionary<string, Assembly> _assemblyCache = new();
        private readonly List<MetadataReference> _references;

        public DynamicAssemblyBuilder()
        {
            _references = LoadReferences();
        }

        private List<MetadataReference> LoadReferences()
        {
            var references = new List<MetadataReference>();

            // Получаем все необходимые сборки
            var requiredAssemblies = new[]
            {
            typeof(object).Assembly,                        // System.Runtime
            typeof(Console).Assembly,                       // System.Console
            typeof(IEnumerable<>).Assembly,                 // System.Collections
            typeof(Enumerable).Assembly,                    // System.Linq
            typeof(DynamicAttribute).Assembly,              // System.Runtime.CompilerServices
            typeof(System.ComponentModel.DataAnnotations.RequiredAttribute).Assembly, // System.ComponentModel.Annotations
            typeof(System.Text.Json.JsonSerializer).Assembly, // System.Text.Json
            Assembly.Load("System.Runtime"),
            Assembly.Load("System.Collections"),
            Assembly.Load("System.Private.CoreLib"),
            Assembly.Load("System.ComponentModel.Annotations")
        };

            foreach (var assembly in requiredAssemblies)
            {
                try
                {
                    if (!string.IsNullOrEmpty(assembly.Location))
                    {
                        references.Add(MetadataReference.CreateFromFile(assembly.Location));
                    }
                }
                catch
                {
                    // Пропускаем
                }
            }

            // Добавляем сборку CRM.Core
            var coreAssembly = typeof(Core.Entities.MetaEntity).Assembly;
            if (!string.IsNullOrEmpty(coreAssembly.Location))
            {
                references.Add(MetadataReference.CreateFromFile(coreAssembly.Location));
            }

            // Добавляем сборку с атрибутами
            var attributesAssembly = typeof(Attributes.DynamicEntityAttribute).Assembly;
            if (!string.IsNullOrEmpty(attributesAssembly.Location))
            {
                references.Add(MetadataReference.CreateFromFile(attributesAssembly.Location));
            }

            // Добавляем System.Private.CoreLib (важно!)
            var systemCore = Assembly.Load("System.Private.CoreLib");
            if (!string.IsNullOrEmpty(systemCore.Location))
            {
                references.Add(MetadataReference.CreateFromFile(systemCore.Location));
            }

            return references;
        }

        public async Task<CompilationResult> CompileAsync(string sourceCode, string assemblyName = null)
        {
            var result = new CompilationResult();
            var startTime = DateTime.UtcNow;

            if (string.IsNullOrEmpty(assemblyName))
            {
                assemblyName = $"DynamicAssembly_{Guid.NewGuid():N}";
            }

            // Проверяем кеш
            var cacheKey = $"{assemblyName}_{sourceCode.GetHashCode()}";
            if (_assemblyCache.TryGetValue(cacheKey, out var cachedAssembly))
            {
                result.Assembly = cachedAssembly;
                result.Success = true;
                result.CompilationTime = DateTime.UtcNow - startTime;
                return result;
            }

            // Настраиваем опции компиляции
            var parseOptions = CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.CSharp12);
            var syntaxTree = CSharpSyntaxTree.ParseText(sourceCode, parseOptions);

            var compilation = CSharpCompilation.Create(
                assemblyName,
                new[] { syntaxTree },
                _references,
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary)
                    .WithOptimizationLevel(OptimizationLevel.Release)
                    .WithNullableContextOptions(NullableContextOptions.Enable)
            );

            // Компилируем
            using var ms = new MemoryStream();
            var emitResult = await Task.Run(() => compilation.Emit(ms));

            result.CompilationTime = DateTime.UtcNow - startTime;

            if (emitResult.Success)
            {
                ms.Seek(0, SeekOrigin.Begin);
                var assembly = Assembly.Load(ms.ToArray());
                result.Assembly = assembly;
                result.Success = true;
                result.AssemblySize = ms.Length;

                _assemblyCache.TryAdd(cacheKey, assembly);
            }
            else
            {
                foreach (var diagnostic in emitResult.Diagnostics)
                {
                    if (diagnostic.Severity == DiagnosticSeverity.Error)
                    {
                        result.AddError(diagnostic.ToString());
                    }
                    else if (diagnostic.Severity == DiagnosticSeverity.Warning)
                    {
                        result.AddWarning(diagnostic.ToString());
                    }
                }
            }

            return result;
        }

        public void ClearCache()
        {
            _assemblyCache.Clear();
        }
    }
}
