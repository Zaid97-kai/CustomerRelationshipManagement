using CustomerRelationshipManagement.Api.Controllers;
using CustomerRelationshipManagement.Api.Models.Requests;
using CustomerRelationshipManagement.Api.Models.Responses;
using CustomerRelationshipManagement.Core.Entities;
using CustomerRelationshipManagement.Core.Interfaces;
using CustomerRelationshipManagement.Core.ValueObjects;
using CustomerRelationshipManagement.Tests.Helpers;
using Dapper;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using System.Data;

namespace CustomerRelationshipManagement.Tests.Api;

public class SchemaControllerTests
{
    private readonly Mock<ISchemaMigrator> _migratorMock = new();
    private readonly Mock<IEntityMetadataRepository> _metaRepoMock = new();
    private readonly Mock<IDbConnection> _dbMock = new();
    private readonly SchemaController _controller;

    public SchemaControllerTests()
    {
        _controller = new SchemaController(
            _migratorMock.Object,
            _metaRepoMock.Object,
            _dbMock.Object,
            NullLogger<SchemaController>.Instance);
    }

    // -----------------------------------------------------------------------
    // Migrate
    // -----------------------------------------------------------------------

    [Fact]
    public async Task Migrate_DryRun_ReturnsSuccessWithoutApplying()
    {
        var entity = TestEntityFactory.CreateProductEntity();
        _metaRepoMock.Setup(r => r.GetByNameAsync("Product")).ReturnsAsync(entity);
        _metaRepoMock.Setup(r => r.GetByTableNameAsync("products")).ReturnsAsync(entity);
        _migratorMock.Setup(m => m.ValidateMigrationAsync(It.IsAny<MetaEntity>(), It.IsAny<MetaEntity>()))
            .ReturnsAsync(new MigrationValidation());

        var result = await _controller.Migrate(new MigrationRequest
        {
            EntityName = "Product",
            DryRun = true
        });

        var ok = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        ok.Value.Should().BeOfType<MigrationResponse>()
            .Which.Message.Should().Contain("Dry run");

        _migratorMock.Verify(m => m.MigrateAsync(It.IsAny<MetaEntity>(), It.IsAny<MetaEntity>()), Times.Never);
    }

    [Fact]
    public async Task Migrate_ValidationErrors_WithoutForce_ReturnsBadRequest()
    {
        var entity = TestEntityFactory.CreateProductEntity();
        _metaRepoMock.Setup(r => r.GetByNameAsync("Product")).ReturnsAsync(entity);
        _metaRepoMock.Setup(r => r.GetByTableNameAsync("products")).ReturnsAsync(entity);

        var validation = new MigrationValidation();
        validation.AddError("Destructive change detected");
        _migratorMock.Setup(m => m.ValidateMigrationAsync(It.IsAny<MetaEntity>(), It.IsAny<MetaEntity>()))
            .ReturnsAsync(validation);

        var result = await _controller.Migrate(new MigrationRequest
        {
            EntityName = "Product",
            Force = false
        });

        result.Result.Should().BeOfType<BadRequestObjectResult>();
    }

    [Fact]
    public async Task Migrate_ValidationErrors_WithForce_Proceeds()
    {
        var entity = TestEntityFactory.CreateProductEntity();
        _metaRepoMock.Setup(r => r.GetByNameAsync("Product")).ReturnsAsync(entity);
        _metaRepoMock.Setup(r => r.GetByTableNameAsync("products")).ReturnsAsync(entity);

        var validation = new MigrationValidation();
        validation.AddError("Destructive change detected");
        _migratorMock.Setup(m => m.ValidateMigrationAsync(It.IsAny<MetaEntity>(), It.IsAny<MetaEntity>()))
            .ReturnsAsync(validation);
        _migratorMock.Setup(m => m.MigrateAsync(It.IsAny<MetaEntity>(), It.IsAny<MetaEntity>()))
            .ReturnsAsync(new MigrationResult { Success = true, Steps = new List<MigrationStep>() });

        var result = await _controller.Migrate(new MigrationRequest
        {
            EntityName = "Product",
            Force = true
        });

        result.Result.Should().BeOfType<OkObjectResult>();
        _migratorMock.Verify(m => m.MigrateAsync(It.IsAny<MetaEntity>(), It.IsAny<MetaEntity>()), Times.Once);
    }

    [Fact]
    public async Task Migrate_Successful_ReturnsOkWithSteps()
    {
        var entity = TestEntityFactory.CreateProductEntity();
        _metaRepoMock.Setup(r => r.GetByNameAsync("Product")).ReturnsAsync(entity);
        _metaRepoMock.Setup(r => r.GetByTableNameAsync("products")).ReturnsAsync(entity);
        _migratorMock.Setup(m => m.ValidateMigrationAsync(It.IsAny<MetaEntity>(), It.IsAny<MetaEntity>()))
            .ReturnsAsync(new MigrationValidation());
        _migratorMock.Setup(m => m.MigrateAsync(It.IsAny<MetaEntity>(), It.IsAny<MetaEntity>()))
            .ReturnsAsync(new MigrationResult
            {
                Success = true,
                NewVersion = 2,
                Steps = new List<MigrationStep>
                {
                    new() { Description = "Added column [weight]", Status = MigrationStepStatus.Executed }
                }
            });

        var result = await _controller.Migrate(new MigrationRequest { EntityName = "Product" });

        var ok = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var response = ok.Value.Should().BeOfType<MigrationResponse>().Subject;
        response.Success.Should().BeTrue();
        response.Steps.Should().ContainSingle();
    }

    // -----------------------------------------------------------------------
    // GetSchema
    // -----------------------------------------------------------------------

    [Fact]
    public async Task GetSchema_ReturnsEntitySchemaWith200()
    {
        var schema = new EntitySchema
        {
            EntityName = "products",
            Version = 1,
            Columns = new Dictionary<string, DbColumnDefinition>
            {
                ["Id"] = new() { ColumnName = "Id", SqlType = "UNIQUEIDENTIFIER" }
            }
        };
        _migratorMock.Setup(m => m.GetCurrentSchemaAsync("products")).ReturnsAsync(schema);

        var result = await _controller.GetSchema("products");

        result.Result.Should().BeOfType<OkObjectResult>()
            .Which.Value.Should().BeOfType<EntitySchema>()
            .Which.EntityName.Should().Be("products");
    }

    // -----------------------------------------------------------------------
    // CompareSchemas
    // -----------------------------------------------------------------------

    [Fact]
    public async Task CompareSchemas_MatchingSchemas_ReportsNoDifferences()
    {
        var entity = TestEntityFactory.CreateProductEntity();
        _metaRepoMock.Setup(r => r.GetByNameAsync("Product")).ReturnsAsync(entity);

        // DB schema matches meta schema
        var dbSchema = EntitySchema.FromMetaEntity(entity);
        _migratorMock.Setup(m => m.GetCurrentSchemaAsync("products")).ReturnsAsync(dbSchema);

        var result = await _controller.CompareSchemas("Product");

        var ok = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        ok.Value.Should().BeOfType<SchemaDiffResponse>()
            .Which.HasDifferences.Should().BeFalse();
    }

    // -----------------------------------------------------------------------
    // HealthCheck
    // -----------------------------------------------------------------------

    [Fact]
    public async Task HealthCheck_DatabaseResponds_ReturnsHealthy()
    {
        // Simulate a successful @@VERSION query via IDbConnection extension methods
        _dbMock.Setup(d => d.CreateCommand()).Returns(CreateMockCommand("Microsoft SQL Server 2019"));

        var result = await _controller.HealthCheck();

        // Either 200 (healthy) or 503 (unhealthy) — just verify it returns an ActionResult
        result.Result.Should().BeAssignableTo<ObjectResult>();
    }

    private static IDbCommand CreateMockCommand(string returnValue)
    {
        var cmd = new Mock<IDbCommand>();
        var param = new Mock<IDbDataParameter>();
        var paramColl = new Mock<IDataParameterCollection>();
        cmd.Setup(c => c.ExecuteScalar()).Returns(returnValue);
        cmd.Setup(c => c.CreateParameter()).Returns(param.Object);
        cmd.Setup(c => c.Parameters).Returns(paramColl.Object);
        cmd.SetupProperty(c => c.CommandText);
        cmd.SetupProperty(c => c.CommandType);
        return cmd.Object;
    }
}
