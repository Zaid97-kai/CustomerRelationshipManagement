using CustomerRelationshipManagement.CodeGenerator.Models;
using System.Collections.Concurrent;

namespace CustomerRelationshipManagement.CodeGenerator.Compilers
{
    /// <summary>
    /// Кеш сгенерированных типов
    /// </summary>
    public class TypeCache
    {
        private readonly ConcurrentDictionary<Guid, GeneratedClass> _cache = new();
        private readonly ConcurrentDictionary<string, GeneratedClass> _nameCache = new();

        public GeneratedClass Get(Guid entityId)
        {
            _cache.TryGetValue(entityId, out var generatedClass);
            return generatedClass;
        }

        public GeneratedClass GetByName(string className)
        {
            _nameCache.TryGetValue(className, out var generatedClass);
            return generatedClass;
        }

        public void Set(Guid entityId, GeneratedClass generatedClass)
        {
            _cache[entityId] = generatedClass;
            _nameCache[generatedClass.ClassName] = generatedClass;
        }

        public void Remove(Guid entityId)
        {
            if (_cache.TryRemove(entityId, out var generatedClass))
            {
                _nameCache.TryRemove(generatedClass.ClassName, out _);
            }
        }

        public IEnumerable<GeneratedClass> GetAll()
        {
            return _cache.Values;
        }

        public void Clear()
        {
            _cache.Clear();
            _nameCache.Clear();
        }

        public bool Exists(Guid entityId)
        {
            return _cache.ContainsKey(entityId);
        }
    }
}
