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

            // Базовые сборки
            var assemblies = new[]
            {
            typeof(object).Assembly,                    // System.Runtime
            typeof(Console).Assembly,                   // System.Console
            typeof(IEnumerable<>).Assembly,             // System.Collections
            typeof(Enumerable).Assembly,                // System.Linq
            typeof(DynamicAttribute).Assembly,          // System.Runtime.CompilerServices
            Assembly.Load("System.Runtime"),
            Assembly.Load("System.Collections"),
            Assembly.Load("System.ComponentModel.Annotations"),
            Assembly.Load("System.Text.Json"),
            Assembly.Load("System.Private.CoreLib")
        };

            foreach (var assembly in assemblies)
            {
                try
                {
                    references.Add(MetadataReference.CreateFromFile(assembly.Location));
                }
                catch
                {
                    // Пропускаем недоступные сборки
                }
            }

            // Добавляем нашу сборку с атрибутами
            var currentAssembly = Assembly.GetExecutingAssembly();
            references.Add(MetadataReference.CreateFromFile(currentAssembly.Location));

            return references;
        }

        /// <summary>Скомпилировать исходный код в сборку</summary>
        public async Task<CompilationResult> CompileAsync(string sourceCode, string assemblyName = null)
        {
            var result = new CompilationResult();
            var startTime = DateTime.UtcNow;

            // Генерируем имя сборки
            if (string.IsNullOrEmpty(assemblyName))
            {
                assemblyName = $"DynamicAssembly_{Guid.NewGuid():N}";
            }

            // Проверяем кеш
            if (_assemblyCache.ContainsKey(sourceCode))
            {
                result.Assembly = _assemblyCache[sourceCode];
                result.Success = true;
                result.CompilationTime = DateTime.UtcNow - startTime;
                return result;
            }

            // Настраиваем компиляцию
            var syntaxTree = CSharpSyntaxTree.ParseText(sourceCode);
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

                // Кешируем
                _assemblyCache.TryAdd(sourceCode, assembly);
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

        /// <summary>Очистить кеш</summary>
        public void ClearCache()
        {
            _assemblyCache.Clear();
        }
    }
}
