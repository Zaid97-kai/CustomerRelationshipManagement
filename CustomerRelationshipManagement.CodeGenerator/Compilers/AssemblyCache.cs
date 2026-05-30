using System.Collections.Concurrent;
using System.Reflection;

namespace CustomerRelationshipManagement.CodeGenerator.Compilers
{
    /// <summary>
    /// Кеш сгенерированных сборок
    /// </summary>
    public class AssemblyCache
    {
        private readonly ConcurrentDictionary<string, Assembly> _assemblies = new();
        private readonly ConcurrentDictionary<string, DateTime> _assemblyTimestamps = new();

        public void Add(string key, Assembly assembly)
        {
            _assemblies[key] = assembly;
            _assemblyTimestamps[key] = DateTime.UtcNow;
        }

        public Assembly Get(string key)
        {
            _assemblies.TryGetValue(key, out var assembly);
            return assembly;
        }

        public bool Remove(string key)
        {
            _assemblyTimestamps.TryRemove(key, out _);
            return _assemblies.TryRemove(key, out _);
        }

        public void Clear()
        {
            _assemblies.Clear();
            _assemblyTimestamps.Clear();
        }

        public IEnumerable<Assembly> GetAll()
        {
            return _assemblies.Values;
        }

        public DateTime? GetTimestamp(string key)
        {
            return _assemblyTimestamps.TryGetValue(key, out var timestamp) ? timestamp : null;
        }
    }
}
