using CustomerRelationshipManagement.CodeGenerator.Models;
using CustomerRelationshipManagement.CodeGenerator.Templates;
using CustomerRelationshipManagement.Core.Entities;
using CustomerRelationshipManagement.Core.Extensions;

namespace CustomerRelationshipManagement.CodeGenerator.Compilers
{
    /// <summary>
    /// Генератор C# классов во время выполнения
    /// </summary>
    public class RuntimeClassGenerator
    {
        private readonly DynamicAssemblyBuilder _assemblyBuilder;
        private readonly TypeCache _typeCache;

        public RuntimeClassGenerator()
        {
            _assemblyBuilder = new DynamicAssemblyBuilder();
            _typeCache = new TypeCache();
        }

        /// <summary>Сгенерировать класс из мета-сущности</summary>
        public async Task<GeneratedClass> GenerateClassAsync(MetaEntity entity)
        {
            // Проверяем кеш
            var cached = _typeCache.Get(entity.Id);
            if (cached != null)
                return cached;

            // Генерируем исходный код
            var sourceCode = ClassTemplate.Generate(entity);

            // Компилируем
            var compilationResult = await _assemblyBuilder.CompileAsync(sourceCode);

            if (!compilationResult.Success)
            {
                throw new InvalidOperationException(
                    $"Failed to generate class {entity.Name}: {string.Join(", ", compilationResult.Errors)}");
            }

            // Получаем тип
            var type = compilationResult.Assembly.GetType($"CustomerRelationshipManagement.DynamicEntities.{entity.Name}");

            var generatedClass = new GeneratedClass
            {
                ClassName = entity.Name,
                FullName = $"CustomerRelationshipManagement.DynamicEntities.{entity.Name}",
                Namespace = "CustomerRelationshipManagement.DynamicEntities",
                Type = type,
                SourceCode = sourceCode,
                Assembly = compilationResult.Assembly,
                GeneratedAt = DateTime.UtcNow,
                Properties = entity.Fields.Select(f => new GeneratedProperty
                {
                    Name = f.Name,
                    Type = f.Type.ToCSharpType(),
                    IsNullable = f.IsNullable,
                    Description = f.Description
                }).ToList()
            };

            // Кешируем
            _typeCache.Set(entity.Id, generatedClass);

            return generatedClass;
        }

        /// <summary>Создать экземпляр динамического класса</summary>
        public object CreateInstance(MetaEntity entity)
        {
            var generatedClass = GenerateClassAsync(entity).GetAwaiter().GetResult();
            return Activator.CreateInstance(generatedClass.Type);
        }

        /// <summary>Создать экземпляр с данными</summary>
        public object CreateInstanceWithData(MetaEntity entity, Dictionary<string, object> data)
        {
            var instance = CreateInstance(entity);
            var type = instance.GetType();

            foreach (var kvp in data)
            {
                var property = type.GetProperty(kvp.Key);
                if (property != null && property.CanWrite)
                {
                    var convertedValue = Convert.ChangeType(kvp.Value, property.PropertyType);
                    property.SetValue(instance, convertedValue);
                }
            }

            return instance;
        }

        /// <summary>Обновить существующий класс</summary>
        public async Task<GeneratedClass> UpdateClassAsync(MetaEntity entity)
        {
            // Удаляем из кеша
            _typeCache.Remove(entity.Id);

            // Генерируем заново
            return await GenerateClassAsync(entity);
        }

        /// <summary>Удалить класс из кеша</summary>
        public void RemoveClass(Guid entityId)
        {
            _typeCache.Remove(entityId);
        }

        /// <summary>Получить все сгенерированные классы</summary>
        public IEnumerable<GeneratedClass> GetAllGeneratedClasses()
        {
            return _typeCache.GetAll();
        }
    }
}
