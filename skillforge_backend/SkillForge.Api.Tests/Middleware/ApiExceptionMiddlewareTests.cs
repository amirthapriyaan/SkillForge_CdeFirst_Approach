using System.Text.Json;
using SkillForge.Api.Exceptions;
using SkillForge.Api.Middleware;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace SkillForge.Api.Tests.Middleware;

public sealed class ApiExceptionMiddlewareTests
{
    [Fact]
    public async Task InvokeAsync_MapsApiExceptionToItsStatusAndProblemDetails()
    {
        var middleware = new ApiExceptionMiddleware(
            _ => throw new ApiException(403, "Forbidden", "Approval is required."),
            NullLogger<ApiExceptionMiddleware>.Instance);
        var context = CreateContext();

        await middleware.InvokeAsync(context);

        Assert.Equal(403, context.Response.StatusCode);
        Assert.Equal("application/problem+json", context.Response.ContentType);
        using var json = await ReadResponseAsync(context);
        Assert.Equal("Forbidden", json.RootElement.GetProperty("title").GetString());
        Assert.Equal("Approval is required.", json.RootElement.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task InvokeAsync_MapsArgumentExceptionToBadRequest()
    {
        var middleware = new ApiExceptionMiddleware(
            _ => throw new ArgumentException("Course ID must be positive."),
            NullLogger<ApiExceptionMiddleware>.Instance);
        var context = CreateContext();

        await middleware.InvokeAsync(context);

        Assert.Equal(400, context.Response.StatusCode);
        using var json = await ReadResponseAsync(context);
        Assert.Equal("Invalid request", json.RootElement.GetProperty("title").GetString());
    }

    [Fact]
    public async Task InvokeAsync_HidesUnexpectedExceptionDetailsAndReturns500()
    {
        var middleware = new ApiExceptionMiddleware(
            _ => throw new Exception("Sensitive internal database detail."),
            NullLogger<ApiExceptionMiddleware>.Instance);
        var context = CreateContext();

        await middleware.InvokeAsync(context);

        Assert.Equal(500, context.Response.StatusCode);
        using var json = await ReadResponseAsync(context);
        Assert.Equal("Internal server error", json.RootElement.GetProperty("title").GetString());
        Assert.DoesNotContain("Sensitive internal database detail.", json.RootElement.GetProperty("detail").GetString());
    }


    [Fact]
    public async Task InvokeAsync_MapsConflictExceptionTo409()
    {
        var middleware = new ApiExceptionMiddleware(
            _ => throw new ConflictException("Duplicate course code."),
            NullLogger<ApiExceptionMiddleware>.Instance);
        var context = CreateContext();

        await middleware.InvokeAsync(context);

        Assert.Equal(409, context.Response.StatusCode);
    }

    [Fact]
    public async Task InvokeAsync_MapsUnexpectedInvalidOperationExceptionTo500()
    {
        var middleware = new ApiExceptionMiddleware(
            _ => throw new InvalidOperationException("Unexpected application state."),
            NullLogger<ApiExceptionMiddleware>.Instance);
        var context = CreateContext();

        await middleware.InvokeAsync(context);

        Assert.Equal(500, context.Response.StatusCode);
        using var json = await ReadResponseAsync(context);
        Assert.DoesNotContain("Unexpected application state.", json.RootElement.GetProperty("detail").GetString());
    }

    private static DefaultHttpContext CreateContext()
    {
        var context = new DefaultHttpContext();
        context.Request.Path = "/api/test";
        context.Response.Body = new MemoryStream();
        return context;
    }

    private static async Task<JsonDocument> ReadResponseAsync(HttpContext context)
    {
        context.Response.Body.Position = 0;
        return await JsonDocument.ParseAsync(context.Response.Body);
    }
}
