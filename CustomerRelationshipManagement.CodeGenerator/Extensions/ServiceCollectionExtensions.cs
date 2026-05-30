using CustomerRelationshipManagement.CodeGenerator.Compilers;
using Microsoft.Extensions.DependencyInjection;

namespace CustomerRelationshipManagement.CodeGenerator.Extensions
{
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddCodeGenerator(this IServiceCollection services)
        {
            // Синглтоны (кеширование)
            services.AddSingleton<TypeCache>();
            services.AddSingleton<AssemblyCache>();
            services.AddSingleton<DynamicAssemblyBuilder>();

            // Scoped сервисы
            services.AddScoped<RuntimeClassGenerator>();

            return services;
        }
    }
}
