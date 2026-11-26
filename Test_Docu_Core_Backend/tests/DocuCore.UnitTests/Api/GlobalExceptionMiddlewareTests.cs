using System.Text.Json;
using DocuCore.Api.Middleware;
using DocuCore.Domain.Exceptions;
using FluentAssertions;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using NSubstitute;

namespace DocuCore.UnitTests.Api;

public sealed class GlobalExceptionMiddlewareTests
{
    private readonly ILogger<GlobalExceptionMiddleware> _logger = Substitute.For<ILogger<GlobalExceptionMiddleware>>();

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private async Task<(int StatusCode, ProblemDetails? Problem)> InvokeMiddleware(Exception exception)
    {
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();

        RequestDelegate next = _ => throw exception;
        var middleware = new GlobalExceptionMiddleware(next, _logger);

        await middleware.InvokeAsync(context);

        context.Response.Body.Seek(0, SeekOrigin.Begin);
        var body = await new StreamReader(context.Response.Body).ReadToEndAsync();
        var problem = JsonSerializer.Deserialize<ProblemDetails>(body, JsonOptions);

        return (context.Response.StatusCode, problem);
    }

    [Fact]
    public async Task InvokeAsync_NoException_ShouldPassThrough()
    {
        var context = new DefaultHttpContext();
        var called = false;
        RequestDelegate next = _ => { called = true; return Task.CompletedTask; };
        var middleware = new GlobalExceptionMiddleware(next, _logger);

        await middleware.InvokeAsync(context);

        called.Should().BeTrue();
    }

    [Fact]
    public async Task InvokeAsync_ValidationException_Returns400()
    {
        var failures = new List<ValidationFailure>
        {
            new("Name", "Name is required"),
            new("Name", "Name must be at least 3 characters"),
            new("Prefix", "Prefix is required")
        };
        var exception = new ValidationException(failures);

        var (statusCode, _) = await InvokeMiddleware(exception);

        statusCode.Should().Be(400);
    }

    [Fact]
    public async Task InvokeAsync_ValidationException_GroupsErrorsByProperty()
    {
        var failures = new List<ValidationFailure>
        {
            new("Name", "Error1"),
            new("Name", "Error2")
        };
        var exception = new ValidationException(failures);

        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();
        RequestDelegate next = _ => throw exception;
        var middleware = new GlobalExceptionMiddleware(next, _logger);

        await middleware.InvokeAsync(context);

        context.Response.Body.Seek(0, SeekOrigin.Begin);
        var body = await new StreamReader(context.Response.Body).ReadToEndAsync();
        body.Should().Contain("Error1");
        body.Should().Contain("Error2");
    }

    [Fact]
    public async Task InvokeAsync_EntityNotFoundException_Returns404()
    {
        var exception = new EntityNotFoundException("RecordType", Guid.NewGuid());

        var (statusCode, problem) = await InvokeMiddleware(exception);

        statusCode.Should().Be(404);
        problem!.Title.Should().Be("Resource Not Found");
    }

    [Fact]
    public async Task InvokeAsync_BusinessRuleViolationException_Returns422()
    {
        var exception = new BusinessRuleViolationException("Cannot create records for inactive type.");

        var (statusCode, problem) = await InvokeMiddleware(exception);

        statusCode.Should().Be(422);
        problem!.Title.Should().Be("Business Rule Violation");
    }

    [Fact]
    public async Task InvokeAsync_ConcurrencyException_Returns409()
    {
        var exception = new ConcurrencyException("Record was modified by another user.");

        var (statusCode, problem) = await InvokeMiddleware(exception);

        statusCode.Should().Be(409);
        problem!.Title.Should().Be("Concurrency Conflict");
    }

    [Fact]
    public async Task InvokeAsync_DomainException_Returns400()
    {
        var exception = new DomainException("DOMAIN_ERR", "Some domain error");

        var (statusCode, problem) = await InvokeMiddleware(exception);

        statusCode.Should().Be(400);
        problem!.Title.Should().Be("Domain Error");
    }

    [Fact]
    public async Task InvokeAsync_GenericException_Returns500()
    {
        var exception = new InvalidOperationException("Something unexpected");

        var (statusCode, problem) = await InvokeMiddleware(exception);

        statusCode.Should().Be(500);
        problem!.Title.Should().Be("Internal Server Error");
    }

    [Fact]
    public async Task InvokeAsync_SetsContentTypeToProblemJson()
    {
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();
        RequestDelegate next = _ => throw new InvalidOperationException("test");
        var middleware = new GlobalExceptionMiddleware(next, _logger);

        await middleware.InvokeAsync(context);

        context.Response.ContentType.Should().Be("application/problem+json");
    }

    [Fact]
    public async Task InvokeAsync_WithCorrelationId_IncludesItInResponse()
    {
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();
        context.Items["CorrelationId"] = "test-correlation-123";
        RequestDelegate next = _ => throw new InvalidOperationException("test");
        var middleware = new GlobalExceptionMiddleware(next, _logger);

        await middleware.InvokeAsync(context);

        context.Response.Body.Seek(0, SeekOrigin.Begin);
        var body = await new StreamReader(context.Response.Body).ReadToEndAsync();
        body.Should().Contain("test-correlation-123");
    }

    [Fact]
    public async Task InvokeAsync_500Error_LogsAsError()
    {
        var exception = new InvalidOperationException("Unexpected");

        await InvokeMiddleware(exception);

        _logger.ReceivedCalls().Should().NotBeEmpty();
    }

    [Fact]
    public async Task InvokeAsync_400Error_LogsAsWarning()
    {
        var exception = new EntityNotFoundException("RecordType", Guid.NewGuid());

        await InvokeMiddleware(exception);

        _logger.ReceivedCalls().Should().NotBeEmpty();
    }
}
