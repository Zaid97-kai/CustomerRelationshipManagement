using CustomerRelationshipManagement.Core.Enums;
using CustomerRelationshipManagement.Core.Extensions;
using FluentAssertions;

namespace CustomerRelationshipManagement.Tests.Unit.Core;

public class FieldTypeExtensionsTests
{
    [Theory]
    [InlineData(FieldType.String,   "string")]
    [InlineData(FieldType.Int,      "int")]
    [InlineData(FieldType.Long,     "long")]
    [InlineData(FieldType.Decimal,  "decimal")]
    [InlineData(FieldType.Bool,     "bool")]
    [InlineData(FieldType.DateTime, "DateTime")]
    [InlineData(FieldType.Guid,     "Guid")]
    [InlineData(FieldType.Json,     "string")]
    [InlineData(FieldType.Money,    "decimal")]
    [InlineData(FieldType.Email,    "string")]
    [InlineData(FieldType.Phone,    "string")]
    public void ToCSharpType_ReturnsCorrectType(FieldType fieldType, string expected)
    {
        fieldType.ToCSharpType().Should().Be(expected);
    }

    [Theory]
    [InlineData(FieldType.Int,      "int?")]
    [InlineData(FieldType.Long,     "long?")]
    [InlineData(FieldType.Decimal,  "decimal?")]
    [InlineData(FieldType.Bool,     "bool?")]
    [InlineData(FieldType.Guid,     "Guid?")]
    [InlineData(FieldType.DateTime, "DateTime?")]
    public void ToCSharpType_NullableValueTypes_AppendsQuestionMark(FieldType fieldType, string expected)
    {
        fieldType.ToCSharpType(isNullable: true).Should().Be(expected);
    }

    [Fact]
    public void ToCSharpType_NullableString_DoesNotDoubleNullable()
    {
        // string is already a reference type — no ? suffix expected
        FieldType.String.ToCSharpType(isNullable: true).Should().Be("string");
    }

    [Theory]
    [InlineData(FieldType.String,   "NVARCHAR(MAX)")]
    [InlineData(FieldType.Int,      "INT")]
    [InlineData(FieldType.Long,     "BIGINT")]
    [InlineData(FieldType.Bool,     "BIT")]
    [InlineData(FieldType.DateTime, "DATETIME2")]
    [InlineData(FieldType.Guid,     "UNIQUEIDENTIFIER")]
    [InlineData(FieldType.Money,    "DECIMAL(19,4)")]
    public void ToDbType_SqlServer_ReturnsCorrectType(FieldType fieldType, string expected)
    {
        fieldType.ToDbType("SqlServer").Should().Be(expected);
    }

    [Fact]
    public void ToSystemType_Guid_ReturnsGuidType()
    {
        FieldType.Guid.ToSystemType().Should().Be(typeof(Guid));
    }

    [Fact]
    public void ToSystemType_Bool_ReturnsBoolType()
    {
        FieldType.Bool.ToSystemType().Should().Be(typeof(bool));
    }
}
