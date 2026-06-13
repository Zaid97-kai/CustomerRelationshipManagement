using CustomerRelationshipManagement.Core.Entities;
using CustomerRelationshipManagement.Core.Enums;
using CustomerRelationshipManagement.Tests.Helpers;
using FluentAssertions;

namespace CustomerRelationshipManagement.Tests.Unit.Core;

public class MetaEntityTests
{
    [Fact]
    public void Clone_ProducesDeepCopy_NotSameReference()
    {
        var entity = TestEntityFactory.CreateProductEntity();

        var clone = entity.Clone();

        clone.Should().NotBeSameAs(entity);
        clone.Fields.Should().NotBeSameAs(entity.Fields);
    }

    [Fact]
    public void Clone_CopiesAllScalarProperties()
    {
        var entity = TestEntityFactory.CreateProductEntity();

        var clone = entity.Clone();

        clone.Id.Should().Be(entity.Id);
        clone.Name.Should().Be(entity.Name);
        clone.TableName.Should().Be(entity.TableName);
        clone.DisplayName.Should().Be(entity.DisplayName);
        clone.Description.Should().Be(entity.Description);
        clone.SchemaVersion.Should().Be(entity.SchemaVersion);
        clone.EnableSoftDelete.Should().Be(entity.EnableSoftDelete);
        clone.EnableAudit.Should().Be(entity.EnableAudit);
    }

    [Fact]
    public void Clone_FieldMutationDoesNotAffectOriginal()
    {
        var entity = TestEntityFactory.CreateProductEntity();
        var clone = entity.Clone();

        clone.Fields[0].Name = "CHANGED";

        entity.Fields[0].Name.Should().NotBe("CHANGED");
    }

    [Fact]
    public void Clone_CopiesAllFields()
    {
        var entity = TestEntityFactory.CreateProductEntity();

        var clone = entity.Clone();

        clone.Fields.Should().HaveCount(entity.Fields.Count);
        clone.Fields.Select(f => f.Name).Should()
            .BeEquivalentTo(entity.Fields.Select(f => f.Name));
    }

    [Theory]
    [InlineData("__MetaEntities", true)]
    [InlineData("__MetaFields",   true)]
    [InlineData("__Custom",       true)]
    [InlineData("Product",        false)]
    [InlineData("Customer",       false)]
    public void IsSystemEntity_DetectsDoubleUnderscorePrefix(string name, bool expected)
    {
        var entity = new MetaEntity { Name = name };
        entity.IsSystemEntity.Should().Be(expected);
    }

    [Fact]
    public void MetaField_Clone_ProducesIndependentCopy()
    {
        var field = TestEntityFactory.CreateStringField("Title", "title", maxLength: 100);
        var clone = field.Clone();

        clone.Name = "MUTATED";
        clone.MaxLength = 999;

        field.Name.Should().Be("Title");
        field.MaxLength.Should().Be(100);
    }

    [Fact]
    public void MetaField_Clone_CopiesAllowedValues_AsSeparateList()
    {
        var field = new MetaField
        {
            Id = Guid.NewGuid(),
            Name = "Status",
            ColumnName = "status",
            Type = FieldType.Enum,
            AllowedValues = new List<string> { "Active", "Inactive", "Pending" }
        };

        var clone = field.Clone();
        clone.AllowedValues!.Add("Archived");

        field.AllowedValues.Should().HaveCount(3);
    }
}
