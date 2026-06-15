using CustomerRelationshipManagement.MetaORM.Builders;
using CustomerRelationshipManagement.MetaORM.Dialects;
using CustomerRelationshipManagement.Tests.Helpers;
using FluentAssertions;

namespace CustomerRelationshipManagement.Tests.Unit.MetaORM;

public class SqlQueryBuilderTests
{
    private readonly SqlQueryBuilder _builder = new(new SqlServerDialect("dbo"));

    // -----------------------------------------------------------------------
    // BuildCreateTable
    // -----------------------------------------------------------------------

    [Fact]
    public void BuildCreateTable_ContainsIdColumn()
    {
        var entity = TestEntityFactory.CreateProductEntity();
        var sql = _builder.BuildCreateTable(entity);
        sql.Should().Contain("[Id] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWID()");
    }

    [Fact]
    public void BuildCreateTable_ContainsAllUserFields()
    {
        var entity = TestEntityFactory.CreateProductEntity();
        var sql = _builder.BuildCreateTable(entity);
        sql.Should().Contain("[name]");
        sql.Should().Contain("[price]");
        sql.Should().Contain("[stock]");
    }

    [Fact]
    public void BuildCreateTable_WithSoftDelete_ContainsIsDeletedAndDeletedAt()
    {
        var entity = TestEntityFactory.CreateProductEntity(softDelete: true);
        var sql = _builder.BuildCreateTable(entity);
        sql.Should().Contain("[IsDeleted] BIT NOT NULL DEFAULT 0");
        sql.Should().Contain("[DeletedAt] DATETIME2 NULL");
    }

    [Fact]
    public void BuildCreateTable_WithoutSoftDelete_DoesNotContainIsDeleted()
    {
        var entity = TestEntityFactory.CreateProductEntity(softDelete: false);
        var sql = _builder.BuildCreateTable(entity);
        sql.Should().NotContain("[IsDeleted]");
        sql.Should().NotContain("[DeletedAt]");
    }

    [Fact]
    public void BuildCreateTable_WithAudit_ContainsAuditColumns()
    {
        var entity = TestEntityFactory.CreateProductEntity(audit: true);
        var sql = _builder.BuildCreateTable(entity);
        sql.Should().Contain("[CreatedAt]");
        sql.Should().Contain("[CreatedBy]");
        sql.Should().Contain("[UpdatedAt]");
        sql.Should().Contain("[UpdatedBy]");
    }

    [Fact]
    public void BuildCreateTable_WithoutAudit_DoesNotContainAuditColumns()
    {
        var entity = TestEntityFactory.CreateProductEntity(audit: false);
        var sql = _builder.BuildCreateTable(entity);
        sql.Should().NotContain("[CreatedAt]");
        sql.Should().NotContain("[UpdatedAt]");
    }

    [Fact]
    public void BuildCreateTable_ProducesValidSqlStructure()
    {
        var entity = TestEntityFactory.CreateProductEntity();
        var sql = _builder.BuildCreateTable(entity);
        sql.Should().StartWith("CREATE TABLE");
        sql.Should().Contain("[dbo].[products]");
        sql.Should().EndWith(";");
    }

    // -----------------------------------------------------------------------
    // BuildSelect
    // -----------------------------------------------------------------------

    [Fact]
    public void BuildSelect_Basic_SelectsAllFromTable()
    {
        var (sql, _) = _builder.BuildSelect("products");
        sql.Should().Be("SELECT * FROM [dbo].[products]");
    }

    [Fact]
    public void BuildSelect_WithFilter_AddsWhereClause()
    {
        var (sql, parameters) = _builder.BuildSelect("products",
            filters: new Dictionary<string, object> { { "Id", Guid.NewGuid() } });

        sql.Should().Contain("WHERE");
        sql.Should().Contain("[Id] = @p0");
        ((Dictionary<string, object>)parameters).Should().ContainKey("@p0");
    }

    [Fact]
    public void BuildSelect_WithSoftDelete_AddsIsDeletedFilter()
    {
        var (sql, _) = _builder.BuildSelect("products", enableSoftDelete: true);
        sql.Should().Contain("[IsDeleted] = 0");
    }

    [Fact]
    public void BuildSelect_WithoutSoftDelete_DoesNotAddIsDeletedFilter()
    {
        var (sql, _) = _builder.BuildSelect("products", enableSoftDelete: false);
        sql.Should().NotContain("IsDeleted");
    }

    [Fact]
    public void BuildSelect_WithPagination_ContainsOffsetFetch()
    {
        var (sql, _) = _builder.BuildSelect("products", limit: 20, offset: 40);
        sql.Should().Contain("OFFSET 40 ROWS FETCH NEXT 20 ROWS ONLY");
    }

    [Fact]
    public void BuildSelect_Pagination_AlwaysHasOrderBy()
    {
        // SQL Server requires ORDER BY when OFFSET/FETCH is used
        var (sql, _) = _builder.BuildSelect("products", limit: 10, offset: 0, orderBy: null);
        sql.Should().Contain("ORDER BY");
        sql.Should().Contain("OFFSET");
    }

    [Fact]
    public void BuildSelect_WithExplicitOrderBy_UsesThatOrderBy()
    {
        var (sql, _) = _builder.BuildSelect("products", orderBy: "name ASC", limit: 10, offset: 0);
        sql.Should().Contain("ORDER BY name ASC");
    }

    [Fact]
    public void BuildSelect_WithoutPagination_NoOffsetFetch()
    {
        var (sql, _) = _builder.BuildSelect("products");
        sql.Should().NotContain("OFFSET");
        sql.Should().NotContain("FETCH");
    }

    [Fact]
    public void BuildSelect_MultipleFilters_ConnectedWithAnd()
    {
        var (sql, _) = _builder.BuildSelect("products",
            filters: new Dictionary<string, object>
            {
                { "name", "Widget" },
                { "price", 9.99m }
            });

        sql.Should().Contain("AND");
    }

    // -----------------------------------------------------------------------
    // BuildInsert
    // -----------------------------------------------------------------------

    [Fact]
    public void BuildInsert_ContainsOutputClause()
    {
        var (sql, _) = _builder.BuildInsert("products",
            new Dictionary<string, object> { { "Id", Guid.NewGuid() }, { "name", "Widget" } });

        sql.Should().Contain("OUTPUT INSERTED.[Id]");
        sql.Should().NotContain("SCOPE_IDENTITY");
    }

    [Fact]
    public void BuildInsert_WithSoftDelete_AddsIsDeletedColumn()
    {
        var data = new Dictionary<string, object> { { "name", "Widget" } };
        var (sql, _) = _builder.BuildInsert("products", data, enableSoftDelete: true);
        sql.Should().Contain("[IsDeleted]");
    }

    [Fact]
    public void BuildInsert_WithoutSoftDelete_NoIsDeletedColumn()
    {
        var data = new Dictionary<string, object> { { "name", "Widget" } };
        var (sql, _) = _builder.BuildInsert("products", data, enableSoftDelete: false);
        sql.Should().NotContain("[IsDeleted]");
    }

    [Fact]
    public void BuildInsert_WithAudit_AddsCreatedAtColumn()
    {
        var data = new Dictionary<string, object> { { "name", "Widget" } };
        var (sql, _) = _builder.BuildInsert("products", data, enableAudit: true);
        sql.Should().Contain("[CreatedAt]");
        sql.Should().Contain("GETUTCDATE()");
    }

    [Fact]
    public void BuildInsert_WithoutAudit_NoCreatedAtColumn()
    {
        var data = new Dictionary<string, object> { { "name", "Widget" } };
        var (sql, _) = _builder.BuildInsert("products", data, enableAudit: false);
        sql.Should().NotContain("[CreatedAt]");
    }

    [Fact]
    public void BuildInsert_AllColumnsAndValuesParameterized()
    {
        var id = Guid.NewGuid();
        var (sql, parameters) = _builder.BuildInsert("products",
            new Dictionary<string, object> { { "Id", id }, { "name", "Widget" }, { "price", 9.99m } });

        var paramDict = (Dictionary<string, object>)parameters;
        paramDict.Should().ContainKey("@p0");
        paramDict.Should().ContainKey("@p1");
        paramDict.Should().ContainKey("@p2");
        sql.Should().Contain("@p0");
    }

    // -----------------------------------------------------------------------
    // BuildUpdate
    // -----------------------------------------------------------------------

    [Fact]
    public void BuildUpdate_ContainsWhereId()
    {
        var id = Guid.NewGuid();
        var (sql, _) = _builder.BuildUpdate(new CustomerRelationshipManagement.Core.Entities.MetaEntity() { TableName = "products" }, id,
            new Dictionary<string, object> { { "name", "Updated" } });

        sql.Should().Contain("WHERE [Id] = @Id");
    }

    [Fact]
    public void BuildUpdate_SetsUpdatedAt()
    {
        var (sql, _) = _builder.BuildUpdate(new CustomerRelationshipManagement.Core.Entities.MetaEntity() { TableName = "products" }, Guid.NewGuid(),
            new Dictionary<string, object> { { "name", "X" } });

        sql.Should().Contain("[UpdatedAt] = GETUTCDATE()");
    }

    [Fact]
    public void BuildUpdate_ParameterizesValues()
    {
        var id = Guid.NewGuid();
        var (sql, parameters) = _builder.BuildUpdate(new CustomerRelationshipManagement.Core.Entities.MetaEntity() { TableName = "products" }, id,
            new Dictionary<string, object> { { "name", "X" }, { "price", 1.0m } });

        var paramDict = (Dictionary<string, object>)parameters;
        paramDict.Should().ContainKey("@p0");
        paramDict.Should().ContainKey("@p1");
        paramDict["@Id"].Should().Be(id);
    }

    // -----------------------------------------------------------------------
    // BuildDelete
    // -----------------------------------------------------------------------

    [Fact]
    public void BuildDelete_SoftDelete_SetsIsDeletedFlag()
    {
        var id = Guid.NewGuid();
        var (sql, _) = _builder.BuildDelete("products", id, softDelete: true);

        sql.Should().Contain("[IsDeleted] = 1");
        sql.Should().Contain("[DeletedAt] = GETUTCDATE()");
        sql.Should().NotContain("DELETE FROM");
    }

    [Fact]
    public void BuildDelete_HardDelete_IssuesDeleteStatement()
    {
        var id = Guid.NewGuid();
        var (sql, _) = _builder.BuildDelete("products", id, softDelete: false);

        sql.Should().Contain("DELETE FROM");
        sql.Should().NotContain("[IsDeleted]");
    }
}
