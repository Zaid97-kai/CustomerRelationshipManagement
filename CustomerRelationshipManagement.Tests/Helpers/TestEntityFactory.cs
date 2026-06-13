using CustomerRelationshipManagement.Core.Entities;
using CustomerRelationshipManagement.Core.Enums;

namespace CustomerRelationshipManagement.Tests.Helpers;

/// <summary>
/// Factory methods for building test MetaEntity / MetaField objects.
/// </summary>
public static class TestEntityFactory
{
    public static MetaEntity CreateProductEntity(bool softDelete = true, bool audit = true)
    {
        var id = Guid.NewGuid();
        return new MetaEntity
        {
            Id = id,
            Name = "Product",
            TableName = "products",
            DisplayName = "Products",
            Description = "Product catalogue",
            EnableSoftDelete = softDelete,
            EnableAudit = audit,
            SchemaVersion = 1,
            CreatedAt = DateTime.UtcNow,
            Fields = new List<MetaField>
            {
                new()
                {
                    Id = Guid.NewGuid(), EntityId = id,
                    Name = "Id", ColumnName = "Id",
                    Type = FieldType.Guid, IsPrimaryKey = true, IsNullable = false,
                    DisplayName = "ID", DisplayOrder = 0
                },
                new()
                {
                    Id = Guid.NewGuid(), EntityId = id,
                    Name = "Name", ColumnName = "name",
                    Type = FieldType.String, MaxLength = 200,
                    IsNullable = false, DisplayName = "Name", DisplayOrder = 1
                },
                new()
                {
                    Id = Guid.NewGuid(), EntityId = id,
                    Name = "Price", ColumnName = "price",
                    Type = FieldType.Money,
                    IsNullable = false, DisplayName = "Price", DisplayOrder = 2
                },
                new()
                {
                    Id = Guid.NewGuid(), EntityId = id,
                    Name = "Stock", ColumnName = "stock",
                    Type = FieldType.Int,
                    IsNullable = true, DisplayName = "Stock", DisplayOrder = 3
                }
            }
        };
    }

    public static MetaEntity CreateCustomerEntity()
    {
        var id = Guid.NewGuid();
        return new MetaEntity
        {
            Id = id,
            Name = "Customer",
            TableName = "customers",
            DisplayName = "Customers",
            EnableSoftDelete = true,
            EnableAudit = true,
            SchemaVersion = 1,
            Fields = new List<MetaField>
            {
                new()
                {
                    Id = Guid.NewGuid(), EntityId = id,
                    Name = "Id", ColumnName = "Id",
                    Type = FieldType.Guid, IsPrimaryKey = true, IsNullable = false,
                    DisplayName = "ID", DisplayOrder = 0
                },
                new()
                {
                    Id = Guid.NewGuid(), EntityId = id,
                    Name = "FullName", ColumnName = "full_name",
                    Type = FieldType.String, MaxLength = 300,
                    IsNullable = false, DisplayName = "Full Name", DisplayOrder = 1
                },
                new()
                {
                    Id = Guid.NewGuid(), EntityId = id,
                    Name = "Email", ColumnName = "email",
                    Type = FieldType.Email, MaxLength = 200,
                    IsNullable = false, IsUnique = true, DisplayName = "Email", DisplayOrder = 2
                }
            }
        };
    }

    public static MetaField CreateStringField(string name, string columnName,
        int? maxLength = 255, bool nullable = true)
    {
        return new MetaField
        {
            Id = Guid.NewGuid(),
            Name = name,
            ColumnName = columnName,
            Type = FieldType.String,
            MaxLength = maxLength,
            IsNullable = nullable,
            DisplayName = name,
            DisplayOrder = 0
        };
    }

    public static MetaField CreateIntField(string name, string columnName, bool nullable = true)
    {
        return new MetaField
        {
            Id = Guid.NewGuid(),
            Name = name,
            ColumnName = columnName,
            Type = FieldType.Int,
            IsNullable = nullable,
            DisplayName = name,
            DisplayOrder = 0
        };
    }

    public static MetaField CreateDecimalField(string name, string columnName,
        int precision = 18, int scale = 2)
    {
        return new MetaField
        {
            Id = Guid.NewGuid(),
            Name = name,
            ColumnName = columnName,
            Type = FieldType.Decimal,
            Precision = precision,
            Scale = scale,
            IsNullable = true,
            DisplayName = name,
            DisplayOrder = 0
        };
    }
}
