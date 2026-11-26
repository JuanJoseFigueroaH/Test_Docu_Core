using DocuCore.Api.Middleware;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using NSubstitute;

namespace DocuCore.UnitTests.Api;

public sealed class SecurityTests
{

    [Fact]
    public async Task CorrelationId_ShouldGenerateNewId_WhenNotProvided()
    {
        var context = new DefaultHttpContext();
        var nextCalled = false;
        var middleware = new CorrelationIdMiddleware(_ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });

        await middleware.InvokeAsync(context);

        nextCalled.Should().BeTrue();
        context.Items["CorrelationId"].Should().NotBeNull();
        context.Items["CorrelationId"]!.ToString().Should().HaveLength(32); // Guid.ToString("N")
    }

    [Fact]
    public async Task CorrelationId_ShouldPreserveExistingId_WhenProvided()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers[CorrelationIdMiddleware.HeaderName] = "test-correlation-123";
        var middleware = new CorrelationIdMiddleware(_ => Task.CompletedTask);

        await middleware.InvokeAsync(context);

        context.Items["CorrelationId"].Should().Be("test-correlation-123");
    }

    [Fact]
    public async Task CorrelationId_ShouldIgnoreEmptyHeader()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers[CorrelationIdMiddleware.HeaderName] = "   ";
        var middleware = new CorrelationIdMiddleware(_ => Task.CompletedTask);

        await middleware.InvokeAsync(context);

        context.Items["CorrelationId"]!.ToString().Should().HaveLength(32);
    }

    [Fact]
    public async Task SecurityHeaders_ShouldRegisterOnStartingCallback()
    {
        var context = new DefaultHttpContext();
        bool nextCalled = false;
        var middleware = new SecurityHeadersMiddleware(_ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });

        await middleware.InvokeAsync(context);

        nextCalled.Should().BeTrue();
    }

    [Fact]
    public async Task GlobalException_ShouldIncludeCorrelationId_WhenAvailable()
    {
        var logger = Substitute.For<ILogger<GlobalExceptionMiddleware>>();
        var middleware = new GlobalExceptionMiddleware(_ =>
            throw new InvalidOperationException("test error"), logger);

        var context = new DefaultHttpContext();
        context.Items["CorrelationId"] = "corr-abc-123";
        context.Response.Body = new MemoryStream();

        await middleware.InvokeAsync(context);

        context.Response.Body.Seek(0, SeekOrigin.Begin);
        var body = await new StreamReader(context.Response.Body).ReadToEndAsync();
        body.Should().Contain("corr-abc-123");
        context.Response.StatusCode.Should().Be(500);
    }

    [Fact]
    public async Task GlobalException_ShouldReturn500_ForUnhandledExceptions()
    {
        var logger = Substitute.For<ILogger<GlobalExceptionMiddleware>>();
        var middleware = new GlobalExceptionMiddleware(_ =>
            throw new InvalidOperationException("unexpected"), logger);

        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();

        await middleware.InvokeAsync(context);

        context.Response.StatusCode.Should().Be(500);
        context.Response.ContentType.Should().Be("application/problem+json");
    }

    [Fact]
    public async Task GlobalException_ShouldNotLeakInternalDetails_ForUnhandledExceptions()
    {
        var logger = Substitute.For<ILogger<GlobalExceptionMiddleware>>();
        var middleware = new GlobalExceptionMiddleware(_ =>
            throw new InvalidOperationException("internal DB password leak"), logger);

        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();

        await middleware.InvokeAsync(context);

        context.Response.Body.Seek(0, SeekOrigin.Begin);
        var body = await new StreamReader(context.Response.Body).ReadToEndAsync();
        body.Should().NotContain("internal DB password leak");
        body.Should().Contain("An unexpected error occurred");
    }
}
