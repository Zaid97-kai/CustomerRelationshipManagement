using CustomerRelationshipManagement.Core.Entities;
using CustomerRelationshipManagement.Core.Enums;
using CustomerRelationshipManagement.Core.Exceptions;
using CustomerRelationshipManagement.MetaORM.Validators;
using CustomerRelationshipManagement.Tests.Helpers;
using FluentAssertions;

namespace CustomerRelationshipManagement.Tests.Unit.MetaORM;

public class EntityValidatorTests
{
    private readonly EntityValidator _validator = new();

    [Fact]
    public void Validate_ValidEntity_DoesNotThrow()
    {
        var entity = TestEntityFactory.CreateProductEntity();
        var act = () => _validator.Validate(entity);
        act.Should().NotThrow();
    }

    [Fact]
    public void Validate_NullName_ThrowsSchemaValidationException()
    {
        var entity = TestEntityFactory.CreateProductEntity();
        entity.Name = null!;

        var act = () => _validator.Validate(entity);
        act.Should().Throw<SchemaValidationException>();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_EmptyOrWhitespaceName_Throws(string name)
    {
        var entity = TestEntityFactory.CreateProductEntity();
        entity.Name = name;

        var act = () => _validator.Validate(entity);
        act.Should().Throw<SchemaValidationException>();
    }

    [Theory]
    [InlineData("1Product")]   // starts with digit
    [InlineData("my-entity")]  // contains dash
    [InlineData("my entity")]  // contains space
    public void Validate_InvalidNameFormat_Throws(string name)
    {
        var entity = TestEntityFactory.CreateProductEntity();
        entity.Name = name;

        var act = () => _validator.Validate(entity);
        act.Should().Throw<SchemaValidationException>();
    }

    [Fact]
    public void Validate_EmptyTableName_Throws()
    {
        var entity = TestEntityFactory.CreateProductEntity();
        entity.TableName = "";

        var act = () => _validator.Validate(entity);
        act.Should().Throw<SchemaValidationException>();
    }

    [Fact]
    public void Validate_NoFields_Throws()
    {
        var entity = TestEntityFactory.CreateProductEntity();
        entity.Fields.Clear();

        var act = () => _validator.Validate(entity);
        act.Should().Throw<SchemaValidationException>();
    }

    [Fact]
    public void Validate_DuplicateFieldNames_Throws()
    {
        var entity = TestEntityFactory.CreateProductEntity();
        entity.Fields.Add(new MetaField
        {
            Id = Guid.NewGuid(),
            Name = entity.Fields[1].Name, // duplicate of "Name"
            ColumnName = "dup_col",
            Type = FieldType.String
        });

        var act = () => _validator.Validate(entity);
        act.Should().Throw<SchemaValidationException>()
            .Which.ValidationErrors.Should().Contain(e => e.Contains("Дубликат"));
    }

    [Fact]
    public void Validate_StringFieldWithNegativeMaxLength_Throws()
    {
        var entity = TestEntityFactory.CreateProductEntity();
        entity.Fields.Add(new MetaField
        {
            Id = Guid.NewGuid(),
            Name = "BadField",
            ColumnName = "bad_field",
            Type = FieldType.String,
            MaxLength = -1
        });

        var act = () => _validator.Validate(entity);
        act.Should().Throw<SchemaValidationException>();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(39)]
    public void Validate_DecimalWithInvalidPrecision_Throws(int precision)
    {
        var entity = TestEntityFactory.CreateProductEntity();
        entity.Fields.Add(new MetaField
        {
            Id = Guid.NewGuid(),
            Name = "Amount",
            ColumnName = "amount",
            Type = FieldType.Decimal,
            Precision = precision,
            Scale = 2
        });

        var act = () => _validator.Validate(entity);
        act.Should().Throw<SchemaValidationException>();
    }
}
