using CustomerRelationshipManagement.Core.ValueObjects;
using CustomerRelationshipManagement.MetaORM.Migrators;
using CustomerRelationshipManagement.Tests.Helpers;
using FluentAssertions;

namespace CustomerRelationshipManagement.Tests.Unit.MetaORM;

public class SchemaComparerTests
{
    private static EntitySchema SchemaFrom(params (string name, string sqlType, bool nullable)[] cols)
    {
        var schema = new EntitySchema
        {
            EntityName = "test_table",
            Columns = new Dictionary<string, DbColumnDefinition>(),
            Indexes = new Dictionary<string, List<string>>()
        };
        foreach (var (name, sqlType, nullable) in cols)
        {
            schema.Columns[name] = new DbColumnDefinition
            {
                ColumnName = name,
                SqlType = sqlType,
                IsNullable = nullable
            };
        }
        return schema;
    }

    [Fact]
    public void Compare_IdenticalSchemas_ReturnsNoDiff()
    {
        var schema = SchemaFrom(("name", "NVARCHAR(200)", false), ("price", "DECIMAL(18,2)", false));
        var diff = SchemaComparer.Compare(schema, schema);

        diff.HasChanges.Should().BeFalse();
        diff.AddedColumns.Should().BeEmpty();
        diff.RemovedColumns.Should().BeEmpty();
        diff.ModifiedColumns.Should().BeEmpty();
    }

    [Fact]
    public void Compare_NewColumnInNew_DetectsAddedColumn()
    {
        var old = SchemaFrom(("name", "NVARCHAR(200)", false));
        var newSchema = SchemaFrom(("name", "NVARCHAR(200)", false), ("description", "NVARCHAR(MAX)", true));

        var diff = SchemaComparer.Compare(old, newSchema);

        diff.AddedColumns.Should().ContainSingle(c => c.ColumnName == "description");
        diff.RemovedColumns.Should().BeEmpty();
    }

    [Fact]
    public void Compare_MissingColumnInNew_DetectsRemovedColumn()
    {
        var old = SchemaFrom(("name", "NVARCHAR(200)", false), ("sku", "NVARCHAR(50)", true));
        var newSchema = SchemaFrom(("name", "NVARCHAR(200)", false));

        var diff = SchemaComparer.Compare(old, newSchema);

        diff.RemovedColumns.Should().ContainSingle(c => c.ColumnName == "sku");
        diff.AddedColumns.Should().BeEmpty();
    }

    [Fact]
    public void Compare_TypeChange_DetectsModifiedColumn()
    {
        var old = SchemaFrom(("price", "INT", false));
        var newSchema = SchemaFrom(("price", "DECIMAL(18,2)", false));

        var diff = SchemaComparer.Compare(old, newSchema);

        diff.ModifiedColumns.Should().ContainSingle()
            .Which.TypeChanged.Should().BeTrue();
    }

    [Fact]
    public void Compare_NullableChange_DetectsModifiedColumn()
    {
        var old = SchemaFrom(("name", "NVARCHAR(200)", true));
        var newSchema = SchemaFrom(("name", "NVARCHAR(200)", false));

        var diff = SchemaComparer.Compare(old, newSchema);

        diff.ModifiedColumns.Should().ContainSingle()
            .Which.NullableChanged.Should().BeTrue();
    }

    [Fact]
    public void Compare_NullableChangeMakingNonNullable_FlagsMayCauseDataLoss()
    {
        var old = SchemaFrom(("email", "NVARCHAR(200)", true));
        var newSchema = SchemaFrom(("email", "NVARCHAR(200)", false));

        var diff = SchemaComparer.Compare(old, newSchema);

        diff.ModifiedColumns.Single().MayCauseDataLoss.Should().BeTrue();
    }

    [Fact]
    public void Compare_AddedAndRemovedIndexes_Detected()
    {
        var old = new EntitySchema
        {
            EntityName = "t",
            Columns = new Dictionary<string, DbColumnDefinition>(),
            Indexes = new Dictionary<string, List<string>> { ["IX_old"] = new() { "col1" } }
        };
        var newSchema = new EntitySchema
        {
            EntityName = "t",
            Columns = new Dictionary<string, DbColumnDefinition>(),
            Indexes = new Dictionary<string, List<string>> { ["IX_new"] = new() { "col2" } }
        };

        var diff = SchemaComparer.Compare(old, newSchema);

        diff.AddedIndexes.Should().Contain("IX_new");
        diff.RemovedIndexes.Should().Contain("IX_old");
    }

    [Fact]
    public void Compare_TotalChanges_ReflectsAllChanges()
    {
        var old = SchemaFrom(("a", "INT", false), ("b", "INT", false));
        var newSchema = SchemaFrom(("a", "BIGINT", false), ("c", "INT", false));
        // a modified (1), b removed (1), c added (1) = 3

        var diff = SchemaComparer.Compare(old, newSchema);

        diff.TotalChanges.Should().Be(3);
    }

    [Fact]
    public void ColumnChange_ToString_DescribesChanges()
    {
        var change = new ColumnChange
        {
            OldColumn = new DbColumnDefinition { ColumnName = "price", SqlType = "INT", IsNullable = false },
            NewColumn = new DbColumnDefinition { ColumnName = "price", SqlType = "DECIMAL(18,2)", IsNullable = true },
            TypeChanged = true,
            NullableChanged = true,
            HasChanges = true
        };

        var text = change.ToString();
        text.Should().Contain("price");
        text.Should().Contain("INT");
        text.Should().Contain("DECIMAL(18,2)");
    }
}
