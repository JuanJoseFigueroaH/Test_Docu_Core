using System.Text.Json;
using DocuCore.Domain.Exceptions;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace DocuCore.Api.Middleware;

public sealed partial class GlobalExceptionMiddleware(
    RequestDelegate next,
    ILogger<GlobalExceptionMiddleware> logger)
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var problemDetails = exception switch
        {
            ValidationException validationEx => CreateValidationProblemDetails(validationEx, context),
            EntityNotFoundException notFoundEx => CreateProblemDetails(
                StatusCodes.Status404NotFound,
                "Resource Not Found",
                notFoundEx.Message,
                notFoundEx.Code,
                context),
            BusinessRuleViolationException businessEx => CreateProblemDetails(
                StatusCodes.Status422UnprocessableEntity,
                "Business Rule Violation",
                businessEx.Message,
                businessEx.Code,
                context),
            ConcurrencyException concurrencyEx => CreateProblemDetails(
                StatusCodes.Status409Conflict,
                "Concurrency Conflict",
                concurrencyEx.Message,
                concurrencyEx.Code,
                context),
            DomainException domainEx => CreateProblemDetails(
                StatusCodes.Status400BadRequest,
                "Domain Error",
                domainEx.Message,
                domainEx.Code,
                context),
            _ => CreateInternalErrorProblemDetails(context)
        };

        if (context.Items.TryGetValue("CorrelationId", out var correlationId))
            problemDetails.Extensions["correlationId"] = correlationId;
        var traceId = System.Diagnostics.Activity.Current?.TraceId.ToString();
        if (!string.IsNullOrEmpty(traceId))
            problemDetails.Extensions["traceId"] = traceId;

        if (problemDetails.Status >= 500)
        {
            LogUnhandledException(logger, exception.Message, exception);
        }
        else
        {
            LogHandledException(logger, exception.GetType().Name, exception.Message);
        }

        context.Response.StatusCode = problemDetails.Status ?? StatusCodes.Status500InternalServerError;
        context.Response.ContentType = "application/problem+json";
        await context.Response.WriteAsync(JsonSerializer.Serialize(problemDetails, problemDetails.GetType(), JsonOptions));
    }

    private static ProblemDetails CreateProblemDetails(
        int statusCode,
        string title,
        string detail,
        string errorCode,
        HttpContext context)
    {
        return new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = context.Request.Path,
            Type = $"https://httpstatuses.com/{statusCode}",
            Extensions = { ["errorCode"] = errorCode }
        };
    }

    private static ValidationProblemDetails CreateValidationProblemDetails(
        ValidationException exception,
        HttpContext context)
    {
        var errors = exception.Errors
            .GroupBy(e => e.PropertyName)
            .ToDictionary(
                g => g.Key,
                g => g.Select(e => e.ErrorMessage).ToArray());

        return new ValidationProblemDetails(errors)
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "Validation Failed",
            Detail = "One or more validation errors occurred.",
            Instance = context.Request.Path,
            Type = "https://httpstatuses.com/400"
        };
    }

    private static ProblemDetails CreateInternalErrorProblemDetails(HttpContext context)
    {
        return new ProblemDetails
        {
            Status = StatusCodes.Status500InternalServerError,
            Title = "Internal Server Error",
            Detail = "An unexpected error occurred. Please try again later.",
            Instance = context.Request.Path,
            Type = "https://httpstatuses.com/500"
        };
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Unhandled exception: {ExceptionMessage}")]
    private static partial void LogUnhandledException(ILogger logger, string exceptionMessage, Exception ex);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Handled exception: {ExceptionType} - {ExceptionMessage}")]
    private static partial void LogHandledException(ILogger logger, string exceptionType, string exceptionMessage);
}
