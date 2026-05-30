using System.Reflection;

namespace CustomerRelationshipManagement.CodeGenerator.Models
{
    /// <summary>
    /// Результат компиляции
    /// </summary>
    public class CompilationResult
    {
        /// <summary>Успешность компиляции</summary>
        public bool Success { get; set; }

        /// <summary>Сгенерированная сборка</summary>
        public Assembly Assembly { get; set; }

        /// <summary>Список ошибок</summary>
        public List<string> Errors { get; set; } = new();

        /// <summary>Список предупреждений</summary>
        public List<string> Warnings { get; set; } = new();

        /// <summary>Время компиляции</summary>
        public TimeSpan CompilationTime { get; set; }

        /// <summary>Размер сборки в байтах</summary>
        public long AssemblySize { get; set; }

        public void AddError(string error)
        {
            Errors.Add(error);
            Success = false;
        }

        public void AddWarning(string warning)
        {
            Warnings.Add(warning);
        }
    }
}
