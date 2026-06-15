using CustomerRelationshipManagement.Core.Interfaces;
using CustomerRelationshipManagement.Core.Settings;
using CustomerRelationshipManagement.MetaORM.Builders;
using CustomerRelationshipManagement.MetaORM.Connection;
using CustomerRelationshipManagement.MetaORM.Dialects;
using CustomerRelationshipManagement.MetaORM.Mappers;
using CustomerRelationshipManagement.MetaORM.Migrators;
using CustomerRelationshipManagement.MetaORM.Repositories;
using CustomerRelationshipManagement.MetaORM.Validators;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System.Data;

namespace CustomerRelationshipManagement.MetaORM.Extensions
{
    public static class ServiceCollectionExtensions
    {
        /// <summary>
        /// Registers MetaORM services.  Reads Database:DatabaseType from configuration
        /// ("SqlServer" or "PostgreSql") and wires the right dialect, connection and builders.
        /// IDbConnection (Scoped) is also registered here so Program.cs needs no DB-specific code.
        /// </summary>
        public static IServiceCollection AddMetaORM(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            // ── Settings ─────────────────────────────────────────────────────
            var dbSettings = new DatabaseSettings
            {
                MetadataConnectionString =
                    configuration.GetConnectionString("MetadataConnection")
                    ?? configuration["Database:MetadataConnectionString"],
                DataConnectionString =
                    configuration.GetConnectionString("DataConnection")
                    ?? configuration["Database:DataConnectionString"],
                DatabaseType  = configuration["Database:DatabaseType"] ?? "SqlServer",
                DefaultSchema = configuration["Database:DefaultSchema"] ?? "dbo",
                MetadataTablePrefix = configuration["Database:MetadataTablePrefix"] ?? "__Meta",
                AutoMigrate   = bool.TryParse(configuration["Database:AutoMigrate"], out var am) && am,
                LogSqlQueries = !bool.TryParse(configuration["Database:LogSqlQueries"], out var ls) || ls,
                CommandTimeout = int.TryParse(configuration["Database:CommandTimeout"], out var ct) ? ct : 30
            };

            services.AddSingleton(dbSettings);

            // ── Dialect (Singleton) ───────────────────────────────────────────
            var isPostgres = dbSettings.DatabaseType.Equals("postgresql", StringComparison.OrdinalIgnoreCase)
                          || dbSettings.DatabaseType.Equals("postgres",    StringComparison.OrdinalIgnoreCase);

            // PostgreSQL default schema is "public"; SQL Server uses whatever is configured (default "dbo")
            var schema = isPostgres && dbSettings.DefaultSchema == "dbo"
                ? "public"
                : dbSettings.DefaultSchema;

            IDbDialect dialect = isPostgres
                ? new PostgreSqlDialect(schema)
                : new SqlServerDialect(schema);

            services.AddSingleton(dialect);

            // ── Connection factory (Singleton) ────────────────────────────────
            services.AddSingleton<DbConnectionFactory>();

            // ── Scoped IDbConnection: one per HTTP request ────────────────────
            services.AddScoped<IDbConnection>(sp =>
                sp.GetRequiredService<DbConnectionFactory>().CreateOpenedConnection());

            // ── Builders (Scoped, receive dialect via DI) ─────────────────────
            services.AddScoped<SqlQueryBuilder>();
            services.AddScoped<AlterTableBuilder>();

            // ── Repositories ──────────────────────────────────────────────────
            services.AddScoped<IEntityMetadataRepository, EntityMetadataRepository>();
            services.AddScoped<IDynamicRepository, DynamicDataRepository>();

            // ── Migrators ─────────────────────────────────────────────────────
            services.AddScoped<ISchemaMigrator, SchemaMigrator>();

            // ── Mappers ───────────────────────────────────────────────────────
            services.AddSingleton<TypeMapper>();
            services.AddScoped<DataMapper>();

            // ── Validators ────────────────────────────────────────────────────
            services.AddScoped<EntityValidator>();
            services.AddScoped<FieldValidator>();

            return services;
        }
    }
}
