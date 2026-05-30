using System.Reflection;

namespace CustomerRelationshipManagement.CodeGenerator.Models
{
    /// <summary>
    /// Информация о сгенерированном классе
    /// </summary>
    public class GeneratedClass
    {
        /// <summary>Имя класса</summary>
        public string ClassName { get; set; }

        /// <summary>Полное имя с пространством имен</summary>
        public string FullName { get; set; }

        /// <summary>Пространство имен</summary>
        public string Namespace { get; set; }

        /// <summary>Сгенерированный тип</summary>
        public Type Type { get; set; }

        /// <summary>Исходный код</summary>
        public string SourceCode { get; set; }

        /// <summary>Сборка, содержащая тип</summary>
        public Assembly Assembly { get; set; }

        /// <summary>Время генерации</summary>
        public DateTime GeneratedAt { get; set; }

        /// <summary>Свойства класса</summary>
        public List<GeneratedProperty> Properties { get; set; } = new();

        /// <summary>Атрибуты класса</summary>
        public List<string> Attributes { get; set; } = new();
    }
}
