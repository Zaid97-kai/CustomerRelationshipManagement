using CustomerRelationshipManagement.Api.Middleware;
using CustomerRelationshipManagement.Api.Services;
using CustomerRelationshipManagement.Api.Models.Workspace;
using CustomerRelationshipManagement.CodeGenerator.Extensions;
using CustomerRelationshipManagement.MetaORM.Extensions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Configuration
    .AddJsonFile("appsettings.Connections.json", optional: true, reloadOnChange: false);

builder.Services.AddControllers()
    .AddJsonOptions(o =>
        o.JsonSerializerOptions.Converters.Add(
            new System.Text.Json.Serialization.JsonStringEnumConverter()));
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Dynamic CRM API",
        Version = "v1",
        Description = "Low-code CRM — define entities, auto-generate DB tables and C# classes at runtime",
        Contact = new OpenApiContact { Name = "CRM Team", Email = "support@crm.com" }
    });
    c.AddServer(new OpenApiServer { Url = "/", Description = "Main server" });
});

// AddMetaORM reads Database:DatabaseType ("SqlServer" or "PostgreSql") and
// registers IDbDialect, IDbConnection, repositories, migrators and builders.
builder.Services.AddMetaORM(builder.Configuration);
builder.Services.AddCodeGenerator();
builder.Services.AddSingleton<IPageSchemaService, PageSchemaService>();
builder.Services.AddSingleton<IWorkspaceService, WorkspaceService>();
builder.Services.AddScoped<IPackageService, PackageService>();

builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.SuppressModelStateInvalidFilter = false;
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
        policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Dynamic CRM API v1");
        c.RoutePrefix = string.Empty;
    });
}

using (var scope = app.Services.CreateScope())
{
    var pkgSvc = scope.ServiceProvider.GetRequiredService<IPackageService>();
    await pkgSvc.EnsureTablesAsync();
}

app.UseHttpsRedirection();
app.UseCors("AllowAll");
app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseAuthorization();
app.MapControllers();

app.Run();

public partial class Program { }
