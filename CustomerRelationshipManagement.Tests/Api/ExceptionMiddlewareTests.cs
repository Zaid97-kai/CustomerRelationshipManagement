using CustomerRelationshipManagement.Api.Middleware;
using CustomerRelationshipManagement.Core.Exceptions;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using System.Text.Json;

namespace CustomerRelationshipManagement.Tests.Api;

public class ExceptionMiddlewareTests
{
    private static (ExceptionHandlingMiddleware middleware, DefaultHttpContext context) Build(Exception toThrow)
    {
        var middleware = new ExceptionHandlingMiddleware(
            _ => throw toThrow,
            NullLogger<ExceptionHandlingMiddleware>.Instance);

        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();
        return (middleware, context);
    }

    private static async Task<(int StatusCode, string Body)> InvokeAsync(Exception ex)
    {
        var (mw, ctx) = Build(ex);
        await mw.InvokeAsync(ctx);
        ctx.Response.Body.Seek(0, SeekOrigin.Begin);
        var body = await new StreamReader(ctx.Response.Body).ReadToEndAsync();
        return (ctx.Response.StatusCode, body);
    }

    [Fact]
    public async Task EntityNotFoundException_Returns404()
    {
        var (status, body) = await InvokeAsync(new EntityNotFoundException("Widget"));
        status.Should().Be(404);
        body.Should().Contain("EntityNotFound");
        body.Should().Contain("Widget");
    }

    [Fact]
    public async Task DuplicateEntityException_Returns409()
    {
        var (status, body) = await InvokeAsync(new DuplicateEntityException("Widget"));
        status.Should().Be(409);
        body.Should().Contain("DuplicateEntity");
    }

    [Fact]
    public async Task SchemaValidationException_Returns400WithErrors()
    {
        var errors = new List<string> { "Name is required", "TableName is required" };
        var (status, body) = await InvokeAsync(new SchemaValidationException(errors));
        status.Should().Be(400);
        body.Should().Contain("ValidationError");
        body.Should().Contain("Name is required");
    }

    [Fact]
    public async Task UnauthorizedAccessException_Returns401()
    {
        var (status, body) = await InvokeAsync(new UnauthorizedAccessException("Forbidden"));
        status.Should().Be(401);
        body.Should().Contain("Unauthorized");
    }

    [Fact]
    public async Task UnhandledException_Returns500WithGenericMessage()
    {
        var (status, body) = await InvokeAsync(new InvalidOperationException("Something broke"));
        status.Should().Be(500);
        // Should NOT leak internal details
        body.Should().Contain("Internal server error");
        body.Should().NotContain("Something broke");
    }

    [Fact]
    public async Task ResponseBody_IsValidJson()
    {
        var (_, body) = await InvokeAsync(new EntityNotFoundException("X"));
        var act = () => JsonDocument.Parse(body);
        act.Should().NotThrow("response body must be valid JSON");
    }

    [Fact]
    public async Task ResponseContentType_IsApplicationJson()
    {
        var (mw, ctx) = Build(new EntityNotFoundException("X"));
        await mw.InvokeAsync(ctx);
        ctx.Response.ContentType.Should().Be("application/json");
    }

    [Fact]
    public async Task NextMiddleware_NoException_PassesThrough()
    {
        var called = false;
        var mw = new ExceptionHandlingMiddleware(
            _ => { called = true; return Task.CompletedTask; },
            NullLogger<ExceptionHandlingMiddleware>.Instance);

        var ctx = new DefaultHttpContext();
        ctx.Response.Body = new MemoryStream();
        await mw.InvokeAsync(ctx);

        called.Should().BeTrue();
        ctx.Response.StatusCode.Should().Be(200); // default
    }
}
