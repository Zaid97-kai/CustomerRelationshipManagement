using CustomerRelationshipManagement.Core.Interfaces;
using CustomerRelationshipManagement.Core.Settings;
using CustomerRelationshipManagement.MetaORM.Builders;
using CustomerRelationshipManagement.MetaORM.Connection;
using CustomerRelationshipManagement.MetaORM.Mappers;
using CustomerRelationshipManagement.MetaORM.Migrators;
using CustomerRelationshipManagement.MetaORM.Repositories;
using CustomerRelationshipManagement.MetaORM.Validators;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CustomerRelationshipManagement.MetaORM.Extensions
{
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddMetaORM(this IServiceCollection services, IConfiguration configuration)
        {
            // Ручное создание DatabaseSettings без использования Get<T>()
            var dbSettings = new DatabaseSettings
            {
                MetadataConnectionString = configuration.GetConnectionString("MetadataConnection")
                    ?? configuration["Database:MetadataConnectionString"],
                DataConnectionString = configuration.GetConnectionString("DataConnection")
                    ?? configuration["Database:DataConnectionString"],
                DatabaseType = configuration["Database:DatabaseType"] ?? "SqlServer",
                MetadataTablePrefix = configuration["Database:MetadataTablePrefix"] ?? "__Meta",
                DefaultSchema = configuration["Database:DefaultSchema"] ?? "dbo",
                AutoMigrate = bool.TryParse(configuration["Database:AutoMigrate"], out var autoMigrate) && autoMigrate,
                LogSqlQueries = bool.TryParse(configuration["Database:LogSqlQueries"], out var logSql) ? logSql : true,
                CommandTimeout = int.TryParse(configuration["Database:CommandTimeout"], out var timeout) ? timeout : 30
            };

            // Фабрика подключений (синглтон)
            services.AddSingleton(dbSettings);
            services.AddSingleton<DbConnectionFactory>();

            // Репозитории
            services.AddScoped<IEntityMetadataRepository, EntityMetadataRepository>();
            services.AddScoped<IDynamicRepository, DynamicDataRepository>();

            // Миграторы и билдеры
            services.AddScoped<ISchemaMigrator, SchemaMigrator>();
            services.AddScoped<CreateTableBuilder>();
            services.AddScoped<AlterTableBuilder>();
            services.AddScoped<SqlQueryBuilder>();

            // Мапперы
            services.AddSingleton<TypeMapper>();
            services.AddScoped<DataMapper>();

            // Валидаторы
            services.AddScoped<EntityValidator>();
            services.AddScoped<FieldValidator>();

            return services;
        }

        public static IServiceCollection AddMetaORMWithPostgreSQL(this IServiceCollection services, IConfiguration configuration)
        {
            // Для PostgreSQL используем NpgsqlConnection
            // Аналогичная регистрация, но с другим типом connection
            return services;
        }
    }
}