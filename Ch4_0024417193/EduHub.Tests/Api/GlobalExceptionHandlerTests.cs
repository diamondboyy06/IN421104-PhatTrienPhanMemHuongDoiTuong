using System.Text.Json;
using EduHub.API.Middleware;
using EduHub.Application.Common;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;

namespace EduHub.Tests.Api;

public class GlobalExceptionHandlerTests
{
    private sealed class FakeHostEnvironment(string environmentName) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = environmentName;
        public string ApplicationName { get; set; } = "EduHub.API";
        public string ContentRootPath { get; set; } = "/";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    [Theory]
    [InlineData(typeof(NotFoundException), 404)]
    [InlineData(typeof(ConflictException), 409)]
    [InlineData(typeof(BusinessRuleException), 400)]
    public async Task TryHandleAsync_AppExceptions_ReturnsExpectedProblemDetails(Type exType, int expectedStatus)
    {
        // Arrange
        var handler = new GlobalExceptionHandler(
            NullLogger<GlobalExceptionHandler>.Instance,
            new FakeHostEnvironment(Environments.Production));
        var ctx = new DefaultHttpContext();
        ctx.Request.Path = "/api/test";
        ctx.Response.Body = new MemoryStream();
        var ex = (Exception)Activator.CreateInstance(exType, "Chi tiết lỗi")!;

        // Act
        var handled = await handler.TryHandleAsync(ctx, ex, CancellationToken.None);

        // Assert
        Assert.True(handled);
        Assert.Equal(expectedStatus, ctx.Response.StatusCode);
        Assert.StartsWith("application/problem+json", ctx.Response.ContentType);

        ctx.Response.Body.Position = 0;
        using var doc = await JsonDocument.ParseAsync(ctx.Response.Body);
        Assert.Equal(expectedStatus, doc.RootElement.GetProperty("status").GetInt32());
        Assert.Equal("Chi tiết lỗi", doc.RootElement.GetProperty("detail").GetString());
        Assert.True(doc.RootElement.TryGetProperty("traceId", out _));
    }

    [Fact]
    public async Task TryHandleAsync_UnhandledExceptionInProduction_HidesExceptionMessage()
    {
        // Arrange
        var handler = new GlobalExceptionHandler(
            NullLogger<GlobalExceptionHandler>.Instance,
            new FakeHostEnvironment(Environments.Production));
        var ctx = new DefaultHttpContext();
        ctx.Request.Path = "/api/boom";
        ctx.Response.Body = new MemoryStream();

        // Act
        var handled = await handler.TryHandleAsync(ctx, new InvalidOperationException("Sensitive DB secret"), CancellationToken.None);

        // Assert
        Assert.True(handled);
        Assert.Equal(500, ctx.Response.StatusCode);
        ctx.Response.Body.Position = 0;
        using var doc = await JsonDocument.ParseAsync(ctx.Response.Body);
        Assert.DoesNotContain("Sensitive DB secret", doc.RootElement.GetProperty("detail").GetString());
    }
}
