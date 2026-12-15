using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using UrlShortener.Api.Middleware;
using Xunit;

namespace UrlShortener.Tests;

public class GlobalExceptionMiddlewareTests
{
    [Fact]
    public async Task InvokeAsync_WhenRequestThrows_ReturnsProblemDetailsWithoutExceptionDetails()
    {
        using var services = new ServiceCollection().AddLogging().BuildServiceProvider();
        var context = new DefaultHttpContext { RequestServices = services };
        await using var body = new MemoryStream();
        context.Response.Body = body;
        var middleware = new GlobalExceptionMiddleware(
            _ => throw new InvalidOperationException("Sensitive exception details"),
            NullLogger<GlobalExceptionMiddleware>.Instance);

        await middleware.InvokeAsync(context);

        context.Response.StatusCode.Should().Be(StatusCodes.Status500InternalServerError);
        context.Response.ContentType.Should().StartWith("application/problem+json");
        body.Position = 0;
        using var response = await JsonDocument.ParseAsync(body);
        response.RootElement.GetProperty("status").GetInt32().Should().Be(500);
        response.RootElement.GetProperty("title").GetString().Should().NotBeNullOrWhiteSpace();
        response.RootElement.GetProperty("detail").GetString()
            .Should().Be("An unexpected error occurred. Please try again later.");
        response.RootElement.GetRawText().Should().NotContain("Sensitive exception details");
    }

    [Fact]
    public async Task InvokeAsync_WhenRequestSucceeds_PreservesResponse()
    {
        var context = new DefaultHttpContext();
        var middleware = new GlobalExceptionMiddleware(
            httpContext =>
            {
                httpContext.Response.StatusCode = StatusCodes.Status204NoContent;
                return Task.CompletedTask;
            },
            NullLogger<GlobalExceptionMiddleware>.Instance);

        await middleware.InvokeAsync(context);

        context.Response.StatusCode.Should().Be(StatusCodes.Status204NoContent);
    }
}
