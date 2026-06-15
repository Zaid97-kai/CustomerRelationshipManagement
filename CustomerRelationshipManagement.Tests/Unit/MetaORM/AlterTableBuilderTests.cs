using CustomerRelationshipManagement.Core.Entities;
using CustomerRelationshipManagement.Core.Enums;
using CustomerRelationshipManagement.MetaORM.Builders;
using CustomerRelationshipManagement.MetaORM.Dialects;
using CustomerRelationshipManagement.Tests.Helpers;
using FluentAssertions;

namespace CustomerRelationshipManagement.Tests.Unit.MetaORM;

public class AlterTableBuilderTests
{
    private readonly AlterTableBuilder _builder = new(new SqlServerDialect("dbo"));

    [Fact]
    public void BuildAddColumn_String_ProducesCorrectSql()
    {
        var field = TestEntityFactory.CreateStringField("Description", "description", maxLength: 500);
        var sql = _builder.BuildAddColumn("products", field);

        sql.Should().Contain("ALTER TABLE [dbo].[products] ADD");
        sql.Should().Contain("[description]");
        sql.Should().Contain("NVARCHAR(500)");
    }

    [Fact]
    public void BuildAddColumn_Int_ProducesCorrectSql()
    {
        var field = TestEntityFactory.CreateIntField("Quantity", "quantity", nullable: false);
        var sql = _builder.BuildAddColumn("products", field);

        sql.Should().Contain("[quantity] INT NOT NULL");
    }

    [Fact]
    public void BuildAddColumn_Nullable_ContainsNull()
    {
        var field = TestEntityFactory.CreateStringField("Note", "note", nullable: true);
        var sql = _builder.BuildAddColumn("products", field);
        sql.Should().Contain("NULL");
    }

    [Fact]
    public void BuildDropColumn_ProducesDropStatement()
    {
        var sql = _builder.BuildDropColumnIfExists("products", "old_column");
        sql.Should().Contain("ALTER TABLE [dbo].[products] DROP COLUMN [old_column]");
    }

    [Fact]
    public void BuildDropColumnIfExists_WrapsInExistenceCheck()
    {
        var sql = _builder.BuildDropColumnIfExists("products", "old_column");
        sql.Should().Contain("IF EXISTS");
        sql.Should().Contain("INFORMATION_SCHEMA.COLUMNS");
        sql.Should().Contain("ALTER TABLE [dbo].[products] DROP COLUMN [old_column]");
    }

    [Fact]
    public void BuildAlterColumn_ChangesTypeAndNullability()
    {
        var field = TestEntityFactory.CreateStringField("Name", "name", maxLength: 400, nullable: false);
        var sql = _builder.BuildAlterColumn("products", field);

        sql.Should().Contain("ALTER TABLE [dbo].[products] ALTER COLUMN");
        sql.Should().Contain("[name]");
        sql.Should().Contain("NVARCHAR(400)");
        sql.Should().Contain("NOT NULL");
    }

    [Fact]
    public void BuildRenameColumn_NoExtraSpaceInSpRename()
    {
        var sql = _builder.BuildRenameColumn("products", "old_name", "new_name");
        // Bug was '[ schema]' — ensure no space between [ and schema name
        sql.Should().Contain("'[dbo].[products].[old_name]'");
        sql.Should().NotContain("'[ dbo]");
    }

    [Fact]
    public void BuildAddIndex_Unique_ContainsUniqueKeyword()
    {
        var sql = _builder.BuildAddIndex("products", "UX_products_name", new List<string> { "name" }, isUnique: true);
        sql.Should().Contain("CREATE UNIQUE INDEX");
        sql.Should().Contain("[UX_products_name]");
        sql.Should().Contain("[dbo].[products]");
    }

    [Fact]
    public void BuildAddIndex_NonUnique_DoesNotContainUniqueKeyword()
    {
        var sql = _builder.BuildAddIndex("products", "IX_products_price", new List<string> { "price" }, isUnique: false);
        sql.Should().NotContain("UNIQUE");
        sql.Should().MatchRegex(@"CREATE\s+INDEX");
    }

    [Fact]
    public void BuildDropIndex_ProducesDropStatement()
    {
        var sql = _builder.BuildDropIndex("products", "IX_products_price");
        sql.Should().Contain("DROP INDEX");
        sql.Should().Contain("[IX_products_price]");
        sql.Should().Contain("[dbo].[products]");
    }

    [Fact]
    public void BuildAddColumns_MultipleCols_OneStatementPerColumn()
    {
        var fields = new List<MetaField>
        {
            TestEntityFactory.CreateIntField("A", "a"),
            TestEntityFactory.CreateIntField("B", "b"),
        };
        var sqls = fields.Select(f => _builder.BuildAddColumn("products", f)).ToList();
        var combined = string.Join("\n", sqls);
        combined.Should().Contain("[a]").And.Contain("[b]");
        // Two separate ALTER TABLE statements
        combined.Split("ALTER TABLE").Length.Should().Be(3); // includes empty before first match
    }
}
