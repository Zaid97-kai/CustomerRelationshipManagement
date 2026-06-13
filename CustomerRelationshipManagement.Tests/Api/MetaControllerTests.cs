using CustomerRelationshipManagement.Api.Controllers;
using CustomerRelationshipManagement.Api.Models.Requests;
using Microsoft.Extensions.Configuration;
using CustomerRelationshipManagement.Api.Models.Responses;
using CustomerRelationshipManagement.CodeGenerator.Compilers;
using CustomerRelationshipManagement.Core.Entities;
using CustomerRelationshipManagement.Core.Enums;
using CustomerRelationshipManagement.Core.Exceptions;
using CustomerRelationshipManagement.Core.Interfaces;
using CustomerRelationshipManagement.Core.ValueObjects;
using CustomerRelationshipManagement.Tests.Helpers;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace CustomerRelationshipManagement.Tests.Api;

public class MetaControllerTests
{
    private readonly Mock<IEntityMetadataRepository> _metaRepoMock = new();
    private readonly Mock<ISchemaMigrator> _migratorMock = new();
    private readonly Mock<RuntimeClassGenerator> _codeGenMock;
    private readonly MetaController _controller;

    public MetaControllerTests()
    {
        // RuntimeClassGenerator has no interface — use a real instance pointed at temp dir
        var config = new Microsoft.Extensions.Configuration.ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["CodeGeneration:OutputPath"] = Path.Combine(Path.GetTempPath(), "MetaCtrlTests_" + Guid.NewGuid().ToString("N"))
            })
            .Build();

        var codeGen = new RuntimeClassGenerator(logger: null, configuration: config);

        _controller = new MetaController(
            _metaRepoMock.Object,
            _migratorMock.Object,
            codeGen,
            NullLogger<MetaController>.Instance);
    }

    // -----------------------------------------------------------------------
    // CreateEntity
    // -----------------------------------------------------------------------

    [Fact]
    public async Task CreateEntity_ValidRequest_Returns201WithEntity()
    {
        var entity = TestEntityFactory.CreateProductEntity();
        _metaRepoMock.Setup(r => r.CreateAsync(It.IsAny<MetaEntity>())).ReturnsAsync(entity);
        _migratorMock.Setup(m => m.CreateTableAsync(It.IsAny<MetaEntity>())).Returns(Task.CompletedTask);

        var request = new CreateEntityRequest
        {
            Name = "Product",
            TableName = "products",
            Fields = new List<CreateFieldRequest>
            {
                new() { Name = "Name", ColumnName = "name", Type = FieldType.String }
            }
        };

        var result = await _controller.CreateEntity(request);

        var created = result.Result.Should().BeOfType<CreatedAtActionResult>().Subject;
        created.StatusCode.Should().Be(201);
        created.Value.Should().BeOfType<EntityResponse>()
            .Which.Name.Should().Be("Product");
    }

    [Fact]
    public async Task CreateEntity_AutoAddsIdField_WhenNoPrimaryKeyProvided()
    {
        MetaEntity? captured = null;
        _metaRepoMock
            .Setup(r => r.CreateAsync(It.IsAny<MetaEntity>()))
            .Callback<MetaEntity>(e => captured = e)
            .ReturnsAsync((MetaEntity e) => e);
        _migratorMock.Setup(m => m.CreateTableAsync(It.IsAny<MetaEntity>())).Returns(Task.CompletedTask);

        var request = new CreateEntityRequest
        {
            Name = "Widget",
            TableName = "widgets",
            Fields = new List<CreateFieldRequest>
            {
                new() { Name = "Title", ColumnName = "title", Type = FieldType.String }
            }
        };

        await _controller.CreateEntity(request);

        captured!.Fields.Should().Contain(f => f.IsPrimaryKey && f.Name == "Id");
    }

    // -----------------------------------------------------------------------
    // GetAllEntities
    // -----------------------------------------------------------------------

    [Fact]
    public async Task GetAllEntities_ReturnsList()
    {
        var entities = new[] { TestEntityFactory.CreateProductEntity(), TestEntityFactory.CreateCustomerEntity() };
        _metaRepoMock.Setup(r => r.GetAllAsync(false)).ReturnsAsync(entities);

        var result = await _controller.GetAllEntities();

        var ok = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        ok.Value.Should().BeAssignableTo<IEnumerable<EntityResponse>>()
            .Which.Should().HaveCount(2);
    }

    // -----------------------------------------------------------------------
    // GetEntity
    // -----------------------------------------------------------------------

    [Fact]
    public async Task GetEntity_ExistingName_ReturnsEntity()
    {
        var entity = TestEntityFactory.CreateProductEntity();
        _metaRepoMock.Setup(r => r.GetByNameAsync("Product")).ReturnsAsync(entity);

        var result = await _controller.GetEntity("Product");

        result.Result.Should().BeOfType<OkObjectResult>()
            .Which.Value.Should().BeOfType<EntityResponse>()
            .Which.Name.Should().Be("Product");
    }

    [Fact]
    public async Task GetEntity_UnknownName_PropagatesEntityNotFoundException()
    {
        _metaRepoMock.Setup(r => r.GetByNameAsync("Ghost"))
            .ThrowsAsync(new EntityNotFoundException("Ghost"));

        var act = async () => await _controller.GetEntity("Ghost");
        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    // -----------------------------------------------------------------------
    // UpdateEntity
    // -----------------------------------------------------------------------

    [Fact]
    public async Task UpdateEntity_ValidRequest_CallsMigratorAndReturns200()
    {
        var entity = TestEntityFactory.CreateProductEntity();
        _metaRepoMock.Setup(r => r.GetByNameAsync("Product")).ReturnsAsync(entity);
        _metaRepoMock.Setup(r => r.UpdateAsync(It.IsAny<MetaEntity>())).ReturnsAsync(entity);
        _migratorMock.Setup(m => m.MigrateAsync(It.IsAny<MetaEntity>(), It.IsAny<MetaEntity>()))
            .ReturnsAsync(new MigrationResult { Success = true, Steps = new List<MigrationStep>() });

        var request = new UpdateEntityRequest
        {
            DisplayName = "Products Updated",
            EnableSoftDelete = true,
            EnableAudit = true
        };

        var result = await _controller.UpdateEntity("Product", request);

        result.Result.Should().BeOfType<OkObjectResult>();
        _migratorMock.Verify(m => m.MigrateAsync(It.IsAny<MetaEntity>(), It.IsAny<MetaEntity>()), Times.Once);
    }

    [Fact]
    public async Task UpdateEntity_MigrationFails_ReturnsBadRequest()
    {
        var entity = TestEntityFactory.CreateProductEntity();
        _metaRepoMock.Setup(r => r.GetByNameAsync("Product")).ReturnsAsync(entity);
        _metaRepoMock.Setup(r => r.UpdateAsync(It.IsAny<MetaEntity>())).ReturnsAsync(entity);
        _migratorMock.Setup(m => m.MigrateAsync(It.IsAny<MetaEntity>(), It.IsAny<MetaEntity>()))
            .ReturnsAsync(new MigrationResult
            {
                Success = false,
                Errors = new List<string> { "Column cannot be altered" },
                Steps = new List<MigrationStep>()
            });

        var result = await _controller.UpdateEntity("Product", new UpdateEntityRequest
        {
            EnableSoftDelete = true,
            EnableAudit = true
        });

        result.Result.Should().BeOfType<BadRequestObjectResult>();
    }

    // -----------------------------------------------------------------------
    // DeleteEntity
    // -----------------------------------------------------------------------

    [Fact]
    public async Task DeleteEntity_ExistingEntity_Returns204()
    {
        var entity = TestEntityFactory.CreateProductEntity();
        _metaRepoMock.Setup(r => r.GetByNameAsync("Product")).ReturnsAsync(entity);
        _migratorMock.Setup(m => m.DropTableAsync(entity.TableName)).Returns(Task.CompletedTask);
        _metaRepoMock.Setup(r => r.DeleteAsync(entity.Id)).Returns(Task.CompletedTask);

        var result = await _controller.DeleteEntity("Product");

        result.Should().BeOfType<NoContentResult>();
        _migratorMock.Verify(m => m.DropTableAsync("products"), Times.Once);
        _metaRepoMock.Verify(m => m.DeleteAsync(entity.Id), Times.Once);
    }

    // -----------------------------------------------------------------------
    // AddField
    // -----------------------------------------------------------------------

    [Fact]
    public async Task AddField_ValidField_Returns200WithFieldResponse()
    {
        var entity = TestEntityFactory.CreateProductEntity();
        var updatedEntity = TestEntityFactory.CreateProductEntity();
        _metaRepoMock.SetupSequence(r => r.GetByNameAsync("Product"))
            .ReturnsAsync(entity)
            .ReturnsAsync(updatedEntity);
        _metaRepoMock.Setup(r => r.AddFieldAsync(entity.Id, It.IsAny<MetaField>()))
            .ReturnsAsync(new MetaField { Id = Guid.NewGuid(), Name = "Weight" });

        var request = new CreateFieldRequest
        {
            Name = "Weight",
            ColumnName = "weight",
            Type = FieldType.Decimal,
            IsNullable = true
        };

        var result = await _controller.AddField("Product", request);

        result.Result.Should().BeOfType<OkObjectResult>()
            .Which.Value.Should().BeOfType<FieldResponse>()
            .Which.Name.Should().Be("Weight");
    }

    // -----------------------------------------------------------------------
    // RemoveField
    // -----------------------------------------------------------------------

    [Fact]
    public async Task RemoveField_PrimaryKeyField_ReturnsBadRequest()
    {
        var entity = TestEntityFactory.CreateProductEntity();
        var pkField = entity.Fields.First(f => f.IsPrimaryKey);
        _metaRepoMock.Setup(r => r.GetByNameAsync("Product")).ReturnsAsync(entity);

        var result = await _controller.RemoveField("Product", pkField.Id);

        result.Should().BeOfType<BadRequestObjectResult>();
    }

    [Fact]
    public async Task RemoveField_NonExistentFieldId_ReturnsNotFound()
    {
        var entity = TestEntityFactory.CreateProductEntity();
        _metaRepoMock.Setup(r => r.GetByNameAsync("Product")).ReturnsAsync(entity);

        var result = await _controller.RemoveField("Product", Guid.NewGuid());

        result.Should().BeOfType<NotFoundObjectResult>();
    }

    [Fact]
    public async Task RemoveField_ValidField_Returns204()
    {
        var entity = TestEntityFactory.CreateProductEntity();
        var field = entity.Fields.First(f => !f.IsPrimaryKey);
        var updatedEntity = TestEntityFactory.CreateProductEntity();
        _metaRepoMock.SetupSequence(r => r.GetByNameAsync("Product"))
            .ReturnsAsync(entity)
            .ReturnsAsync(updatedEntity);
        _metaRepoMock.Setup(r => r.RemoveFieldAsync(field.Id)).Returns(Task.CompletedTask);

        var result = await _controller.RemoveField("Product", field.Id);

        result.Should().BeOfType<NoContentResult>();
        _metaRepoMock.Verify(m => m.RemoveFieldAsync(field.Id), Times.Once);
    }
}
