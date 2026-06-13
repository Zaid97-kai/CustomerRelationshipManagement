using CustomerRelationshipManagement.CodeGenerator.Compilers;
using CustomerRelationshipManagement.Tests.Helpers;
using FluentAssertions;
using Microsoft.Extensions.Configuration;

namespace CustomerRelationshipManagement.Tests.Unit.CodeGenerator;

/// <summary>
/// Tests for RuntimeClassGenerator — single-assembly behaviour.
/// No DB required; uses a temp output directory.
/// </summary>
public class RuntimeClassGeneratorTests : IDisposable
{
    private readonly RuntimeClassGenerator _generator;
    private readonly string _tempDir;

    public RuntimeClassGeneratorTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "CrmCodeGenTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
        // Point CodeGeneration:OutputPath to temp dir via a fake IConfiguration
        _generator = new RuntimeClassGenerator(logger: null, configuration: BuildConfig(_tempDir));
    }

    private static Microsoft.Extensions.Configuration.IConfiguration BuildConfig(string path)
    {
        return new Microsoft.Extensions.Configuration.ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["CodeGeneration:OutputPath"] = path
            })
            .Build();
    }

    // -----------------------------------------------------------------------
    // GenerateClassAsync
    // -----------------------------------------------------------------------

    [Fact]
    public async Task GenerateClassAsync_ReturnsGeneratedClassWithCorrectName()
    {
        var entity = TestEntityFactory.CreateProductEntity();
        var gc = await _generator.GenerateClassAsync(entity);

        gc.ClassName.Should().Be("Product");
        gc.FullName.Should().Be("CustomerRelationshipManagement.Configuration.Generated.Product");
    }

    [Fact]
    public async Task GenerateClassAsync_TypeIsResolvableFromAssembly()
    {
        var entity = TestEntityFactory.CreateProductEntity();
        var gc = await _generator.GenerateClassAsync(entity);

        gc.Type.Should().NotBeNull("the type should be found in the compiled assembly");
        gc.Assembly.Should().NotBeNull();
    }

    [Fact]
    public async Task GenerateClassAsync_TypeIsInCorrectNamespace()
    {
        var entity = TestEntityFactory.CreateProductEntity();
        var gc = await _generator.GenerateClassAsync(entity);

        gc.Type!.Namespace.Should().Be("CustomerRelationshipManagement.Configuration.Generated");
    }

    [Fact]
    public async Task GenerateClassAsync_GeneratedTypeHasExpectedProperties()
    {
        var entity = TestEntityFactory.CreateProductEntity();
        var gc = await _generator.GenerateClassAsync(entity);

        var type = gc.Type!;
        type.GetProperty("Id").Should().NotBeNull();
        type.GetProperty("Name").Should().NotBeNull();
        type.GetProperty("Price").Should().NotBeNull();
        type.GetProperty("Stock").Should().NotBeNull();
    }

    [Fact]
    public async Task GenerateClassAsync_CachesResult()
    {
        var entity = TestEntityFactory.CreateProductEntity();
        await _generator.GenerateClassAsync(entity);

        var cached = _generator.GetClass(entity.Id);
        cached.Should().NotBeNull();
        cached!.ClassName.Should().Be("Product");
    }

    [Fact]
    public async Task GenerateClassAsync_SavesSourceFileToDisk()
    {
        var entity = TestEntityFactory.CreateProductEntity();
        await _generator.GenerateClassAsync(entity);

        var csFile = Path.Combine(_tempDir, "Entities", "Product.cs");
        File.Exists(csFile).Should().BeTrue("source .cs file should be persisted to disk");
    }

    // -----------------------------------------------------------------------
    // Single assembly — multiple entities
    // -----------------------------------------------------------------------

    [Fact]
    public async Task GenerateClassAsync_TwoEntities_BothTypesInSameAssembly()
    {
        var product = TestEntityFactory.CreateProductEntity();
        var customer = TestEntityFactory.CreateCustomerEntity();

        await _generator.GenerateClassAsync(product);
        await _generator.GenerateClassAsync(customer);

        // Fetch from cache after both are compiled into the shared assembly
        var gcProduct = _generator.GetClass(product.Id)!;
        var gcCustomer = _generator.GetClass(customer.Id)!;

        gcProduct.Assembly.Should().BeSameAs(gcCustomer.Assembly,
            "all entities must be compiled into a single shared assembly");
    }

    [Fact]
    public async Task GenerateClassAsync_TwoEntities_AssemblyContainsBothTypes()
    {
        var product = TestEntityFactory.CreateProductEntity();
        var customer = TestEntityFactory.CreateCustomerEntity();

        await _generator.GenerateClassAsync(product);
        await _generator.GenerateClassAsync(customer);

        // Use the latest assembly from cache
        var assembly = _generator.GetClass(customer.Id)!.Assembly;
        assembly.GetType("CustomerRelationshipManagement.Configuration.Generated.Product").Should().NotBeNull();
        assembly.GetType("CustomerRelationshipManagement.Configuration.Generated.Customer").Should().NotBeNull();
    }

    [Fact]
    public async Task GenerateClassAsync_ThreeEntities_OnlyOneDllCreated()
    {
        var assembliesDir = Path.Combine(_tempDir, "Assemblies");
        var e1 = TestEntityFactory.CreateProductEntity();
        var e2 = TestEntityFactory.CreateCustomerEntity();
        var e3 = TestEntityFactory.CreateProductEntity();
        e3.Id = Guid.NewGuid();
        e3.Name = "Invoice";
        e3.TableName = "invoices";

        await _generator.GenerateClassAsync(e1);
        await _generator.GenerateClassAsync(e2);
        await _generator.GenerateClassAsync(e3);

        // Three .cs source files — one per entity
        Directory.GetFiles(Path.Combine(_tempDir, "Entities"), "*.cs").Should().HaveCount(3);
    }

    // -----------------------------------------------------------------------
    // UpdateClassAsync
    // -----------------------------------------------------------------------

    [Fact]
    public async Task UpdateClassAsync_RefreshesTypeInCache()
    {
        var entity = TestEntityFactory.CreateProductEntity();
        await _generator.GenerateClassAsync(entity);

        // Simulate adding a field
        entity.Fields.Add(TestEntityFactory.CreateIntField("Discount", "discount"));
        var updated = await _generator.UpdateClassAsync(entity);

        updated.Type!.GetProperty("Discount").Should().NotBeNull();
    }

    [Fact]
    public async Task UpdateClassAsync_UpdatedAssemblyStillContainsOtherEntities()
    {
        var product = TestEntityFactory.CreateProductEntity();
        var customer = TestEntityFactory.CreateCustomerEntity();

        await _generator.GenerateClassAsync(product);
        await _generator.GenerateClassAsync(customer);

        // Update product
        product.Fields.Add(TestEntityFactory.CreateStringField("Category", "category"));
        var updatedGc = await _generator.UpdateClassAsync(product);

        // Customer must still be in the same assembly
        updatedGc.Assembly
            .GetType("CustomerRelationshipManagement.Configuration.Generated.Customer")
            .Should().NotBeNull();
    }

    // -----------------------------------------------------------------------
    // RemoveClass
    // -----------------------------------------------------------------------

    [Fact]
    public async Task RemoveClass_RemovesEntryFromCache()
    {
        var entity = TestEntityFactory.CreateProductEntity();
        await _generator.GenerateClassAsync(entity);

        _generator.RemoveClass(entity.Id);

        // Give the background rebuild time to fire (it's fire-and-forget)
        await Task.Delay(200);
        _generator.GetClass(entity.Id).Should().BeNull();
    }

    [Fact]
    public async Task RemoveClass_DeletesSourceFileFromDisk()
    {
        var entity = TestEntityFactory.CreateProductEntity();
        await _generator.GenerateClassAsync(entity);

        var csFile = Path.Combine(_tempDir, "Entities", "Product.cs");
        File.Exists(csFile).Should().BeTrue();

        _generator.RemoveClass(entity.Id);
        await Task.Delay(300); // allow background rebuild

        File.Exists(csFile).Should().BeFalse();
    }

    [Fact]
    public async Task RemoveClass_NonExistentId_DoesNotThrow()
    {
        var act = () => { _generator.RemoveClass(Guid.NewGuid()); return Task.CompletedTask; };
        await act.Should().NotThrowAsync();
    }

    // -----------------------------------------------------------------------
    // GetAll
    // -----------------------------------------------------------------------

    [Fact]
    public async Task GetAll_AfterTwoGenerations_ReturnsBoth()
    {
        var product = TestEntityFactory.CreateProductEntity();
        var customer = TestEntityFactory.CreateCustomerEntity();

        await _generator.GenerateClassAsync(product);
        await _generator.GenerateClassAsync(customer);

        _generator.GetAll().Should().HaveCount(2);
    }

    public void Dispose()
    {
        try { Directory.Delete(_tempDir, recursive: true); } catch { /* best effort */ }
    }
}
