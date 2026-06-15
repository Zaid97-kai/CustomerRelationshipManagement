using CustomerRelationshipManagement.Api.Controllers;
using CustomerRelationshipManagement.Api.Models.Requests;
using CustomerRelationshipManagement.Api.Models.Responses;
using CustomerRelationshipManagement.Core.Interfaces;
using CustomerRelationshipManagement.Tests.Helpers;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using System.Data;

namespace CustomerRelationshipManagement.Tests.Api;

public class DataControllerTests
{
    private readonly Mock<IDynamicRepository> _dataRepoMock = new();
    private readonly Mock<IEntityMetadataRepository> _metaRepoMock = new();
    private readonly Mock<IDbConnection> _dbConnectionMock = new();
    private readonly DataController _controller;

    public DataControllerTests()
    {
        _controller = new DataController(
            _dataRepoMock.Object,
            _metaRepoMock.Object,
            _dbConnectionMock.Object,
            new CustomerRelationshipManagement.MetaORM.Dialects.SqlServerDialect(),
            NullLogger<DataController>.Instance);
    }

    // -----------------------------------------------------------------------
    // GetAll
    // -----------------------------------------------------------------------

    [Fact]
    public async Task GetAll_NoSearch_ReturnsPaged200()
    {
        var entity = TestEntityFactory.CreateProductEntity();
        _metaRepoMock.Setup(r => r.GetByNameAsync("Product")).ReturnsAsync(entity);
        _dataRepoMock.Setup(r => r.GetPagedAsync("Product", 1, 20, null, null))
            .ReturnsAsync(new PagedResult<object>
            {
                Page = 1, PageSize = 20, TotalCount = 2,
                Items = new List<object> { new { Id = Guid.NewGuid() }, new { Id = Guid.NewGuid() } }
            });

        var result = await _controller.GetAll("Product");

        var ok = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        ok.Value.Should().BeOfType<DataResponse<object>>()
            .Which.TotalCount.Should().Be(2);
    }

    [Fact]
    public async Task GetAll_PageParameters_PassedToRepository()
    {
        var entity = TestEntityFactory.CreateProductEntity();
        _metaRepoMock.Setup(r => r.GetByNameAsync("Product")).ReturnsAsync(entity);
        _dataRepoMock.Setup(r => r.GetPagedAsync("Product", 3, 5, null, null))
            .ReturnsAsync(new PagedResult<object> { Page = 3, PageSize = 5, TotalCount = 50, Items = new() });

        await _controller.GetAll("Product", page: 3, pageSize: 5);

        _dataRepoMock.Verify(r => r.GetPagedAsync("Product", 3, 5, null, null), Times.Once);
    }

    // -----------------------------------------------------------------------
    // Query (POST)
    // -----------------------------------------------------------------------

    [Fact]
    public async Task Query_PostWithFilters_DelegatesToRepository()
    {
        _dataRepoMock.Setup(r => r.GetPagedAsync("Product", 1, 10, It.IsAny<Dictionary<string, object>>(), null))
            .ReturnsAsync(new PagedResult<object> { Page = 1, PageSize = 10, TotalCount = 0, Items = new() });

        var request = new QueryRequest
        {
            Page = 1,
            PageSize = 10,
            Filters = new Dictionary<string, object> { { "name", "Widget" } }
        };

        var result = await _controller.Query("Product", request);

        result.Result.Should().BeOfType<OkObjectResult>();
        _dataRepoMock.Verify(r =>
            r.GetPagedAsync("Product", 1, 10, It.Is<Dictionary<string, object>>(d => d.ContainsKey("name")), null),
            Times.Once);
    }

    [Fact]
    public async Task Query_EmptyFilters_PassesNullToRepository()
    {
        _dataRepoMock.Setup(r => r.GetPagedAsync("Product", 1, 20, null, null))
            .ReturnsAsync(new PagedResult<object> { Page = 1, PageSize = 20, TotalCount = 0, Items = new() });

        var result = await _controller.Query("Product", new QueryRequest { Page = 1, PageSize = 20 });

        result.Result.Should().BeOfType<OkObjectResult>();
    }

    // -----------------------------------------------------------------------
    // GetById
    // -----------------------------------------------------------------------

    [Fact]
    public async Task GetById_ExistingId_Returns200()
    {
        var id = Guid.NewGuid();
        _dataRepoMock.Setup(r => r.GetByIdAsync("Product", id))
            .ReturnsAsync(new { Id = id, name = "Widget" });

        var result = await _controller.GetById("Product", id);

        result.Result.Should().BeOfType<OkObjectResult>();
    }

    [Fact]
    public async Task GetById_MissingId_Returns404()
    {
        var id = Guid.NewGuid();
        _dataRepoMock.Setup(r => r.GetByIdAsync("Product", id))
            .ReturnsAsync((object?)null);

        var result = await _controller.GetById("Product", id);

        result.Result.Should().BeOfType<NotFoundObjectResult>();
    }

    // -----------------------------------------------------------------------
    // Create
    // -----------------------------------------------------------------------

    [Fact]
    public async Task Create_ValidData_Returns201WithId()
    {
        var newId = Guid.NewGuid();
        _dataRepoMock.Setup(r => r.InsertAsync("Product", It.IsAny<Dictionary<string, object>>()))
            .ReturnsAsync(newId);

        var data = new Dictionary<string, object> { { "name", "Widget" }, { "price", 9.99 } };
        var result = await _controller.Create("Product", data);

        var created = result.Result.Should().BeOfType<CreatedAtActionResult>().Subject;
        created.StatusCode.Should().Be(201);
        created.Value.Should().BeOfType<InsertResponse>()
            .Which.Id.Should().Be(newId);
    }

    // -----------------------------------------------------------------------
    // Update
    // -----------------------------------------------------------------------

    [Fact]
    public async Task Update_ExistingRecord_Returns200()
    {
        var id = Guid.NewGuid();
        _dataRepoMock.Setup(r => r.UpdateAsync("Product", id, It.IsAny<Dictionary<string, object>>()))
            .ReturnsAsync(1);

        var result = await _controller.Update("Product", id, new Dictionary<string, object> { { "name", "Updated" } });

        result.Result.Should().BeOfType<OkObjectResult>()
            .Which.Value.Should().BeOfType<UpdateResponse>()
            .Which.RowsAffected.Should().Be(1);
    }

    [Fact]
    public async Task Update_MissingRecord_Returns404()
    {
        var id = Guid.NewGuid();
        _dataRepoMock.Setup(r => r.UpdateAsync("Product", id, It.IsAny<Dictionary<string, object>>()))
            .ReturnsAsync(0);

        var result = await _controller.Update("Product", id, new Dictionary<string, object>());

        result.Result.Should().BeOfType<NotFoundObjectResult>();
    }

    // -----------------------------------------------------------------------
    // Delete
    // -----------------------------------------------------------------------

    [Fact]
    public async Task Delete_SoftDelete_Returns200()
    {
        var id = Guid.NewGuid();
        _dataRepoMock.Setup(r => r.DeleteAsync("Product", id, true)).ReturnsAsync(1);

        var result = await _controller.Delete("Product", id, hardDelete: false);

        result.Should().BeOfType<OkObjectResult>();
        _dataRepoMock.Verify(r => r.DeleteAsync("Product", id, true), Times.Once);
    }

    [Fact]
    public async Task Delete_HardDelete_PassesFalseAsSoftDelete()
    {
        var id = Guid.NewGuid();
        _dataRepoMock.Setup(r => r.DeleteAsync("Product", id, false)).ReturnsAsync(1);

        await _controller.Delete("Product", id, hardDelete: true);

        _dataRepoMock.Verify(r => r.DeleteAsync("Product", id, false), Times.Once);
    }

    [Fact]
    public async Task Delete_MissingRecord_Returns404()
    {
        var id = Guid.NewGuid();
        _dataRepoMock.Setup(r => r.DeleteAsync("Product", id, It.IsAny<bool>())).ReturnsAsync(0);

        var result = await _controller.Delete("Product", id);

        result.Should().BeOfType<NotFoundObjectResult>();
    }

    // -----------------------------------------------------------------------
    // Count
    // -----------------------------------------------------------------------

    [Fact]
    public async Task GetCount_Returns200WithCount()
    {
        _dataRepoMock.Setup(r => r.CountAsync("Product", null)).ReturnsAsync(42);

        var result = await _controller.GetCount("Product");

        result.Result.Should().BeOfType<OkObjectResult>();
    }

    // -----------------------------------------------------------------------
    // Exists
    // -----------------------------------------------------------------------

    [Fact]
    public async Task Exists_ExistingId_ReturnsTrueIn200()
    {
        var id = Guid.NewGuid();
        _dataRepoMock.Setup(r => r.ExistsAsync("Product", id)).ReturnsAsync(true);

        var result = await _controller.Exists("Product", id);

        result.Result.Should().BeOfType<OkObjectResult>();
    }

    // -----------------------------------------------------------------------
    // RawQuery
    // -----------------------------------------------------------------------

    [Fact]
    public async Task RawQuery_SelectQuery_Returns200()
    {
        _dataRepoMock.Setup(r => r.QueryAsync(It.IsAny<string>(), null))
            .ReturnsAsync(new List<object>());

        var result = await _controller.RawQuery("Product", "SELECT * FROM [dbo].[products]");

        result.Result.Should().BeOfType<OkObjectResult>();
    }

    [Theory]
    [InlineData("DELETE FROM products")]
    [InlineData("UPDATE products SET name='x'")]
    [InlineData("INSERT INTO products(name) VALUES('x')")]
    [InlineData("DROP TABLE products")]
    public async Task RawQuery_NonSelectQuery_Returns400(string sql)
    {
        var result = await _controller.RawQuery("Product", sql);

        result.Result.Should().BeOfType<BadRequestObjectResult>();
    }

    [Fact]
    public async Task RawQuery_EmptySql_Returns400()
    {
        var result = await _controller.RawQuery("Product", "");

        result.Result.Should().BeOfType<BadRequestObjectResult>();
    }
}
