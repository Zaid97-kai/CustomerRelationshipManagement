using CustomerRelationshipManagement.Api.Middleware;
using CustomerRelationshipManagement.CodeGenerator.Extensions;
using CustomerRelationshipManagement.MetaORM.Extensions;
using CustomerRelationshipManagement.MetaORM.Connection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.OpenApi.Models;
using Microsoft.Data.SqlClient;
using System.Data;

var builder = WebApplication.CreateBuilder(args);

// Add services
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

// Swagger configuration
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Dynamic CRM API",
        Version = "v1",
        Description = "API for dynamic entity management with automatic schema generation",
        Contact = new OpenApiContact
        {
            Name = "CRM Team",
            Email = "support@crm.com"
        }
    });

    c.AddServer(new OpenApiServer { Url = "/", Description = "Main server" });
});

// Регистрация IDbConnection
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? builder.Configuration["Database:MetadataConnectionString"];

// Program.cs
// Не используйте фабрику, которая закрывает подключение
builder.Services.AddScoped<IDbConnection>(sp =>
{
    var connection = new SqlConnection(connectionString);
    connection.Open(); // Сразу открываем подключение
    return connection;
});

// Add CRM components
builder.Services.AddMetaORM(builder.Configuration);
builder.Services.AddCodeGenerator();

// API configuration
builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.SuppressModelStateInvalidFilter = false;
});

// CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

var app = builder.Build();

// Configure pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors("AllowAll");
app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseAuthorization();
app.MapControllers();

// Ensure metadata tables exist
using (var scope = app.Services.CreateScope())
{
    var connectionFactory = scope.ServiceProvider.GetRequiredService<DbConnectionFactory>();
    var connection = await connectionFactory.GetMetadataConnectionAsync();
    // Tables will be created on first repository usage
}

app.Run();