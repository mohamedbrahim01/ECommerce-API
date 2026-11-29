using System.Text.Json;
using ECommerce.Core.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Api.Middleware;

/// <summary>
/// Converts every unhandled exception into an RFC 7807 ProblemDetails response with the right HTTP status.
/// Internal details are logged but never returned to the client.
/// </summary>
public sealed class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
    {
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is OperationCanceledException && httpContext.RequestAborted.IsCancellationRequested)
        {
            httpContext.Response.StatusCode = 499; // client closed request
            return true;
        }

        var (status, title, detail, errors) = Map(exception);

        if (status >= StatusCodes.Status500InternalServerError)
            _logger.LogError(exception, "Unhandled exception while processing {Method} {Path}", httpContext.Request.Method, httpContext.Request.Path);
        else
            _logger.LogWarning("Request {Method} {Path} failed with {Status}: {Message}", httpContext.Request.Method, httpContext.Request.Path, status, exception.Message);

        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = detail,
            Instance = httpContext.Request.Path
        };
        problem.Extensions["traceId"] = httpContext.TraceIdentifier;
        if (errors is not null)
            problem.Extensions["errors"] = errors;

        httpContext.Response.StatusCode = status;
        await httpContext.Response.WriteAsJsonAsync(problem, (JsonSerializerOptions?)null, "application/problem+json", cancellationToken);
        return true;
    }

    private static (int Status, string Title, string Detail, IReadOnlyDictionary<string, string[]>? Errors) Map(Exception exception) =>
        exception switch
        {
            ValidationException ex => (StatusCodes.Status400BadRequest, "Validation failed", ex.Message, ex.Errors),
            BusinessRuleException ex => (StatusCodes.Status400BadRequest, "Business rule violation", ex.Message, null),
            AuthenticationFailedException ex => (StatusCodes.Status401Unauthorized, "Authentication failed", ex.Message, null),
            NotFoundException ex => (StatusCodes.Status404NotFound, "Resource not found", ex.Message, null),
            ConflictException ex => (StatusCodes.Status409Conflict, "Conflict", ex.Message, null),
            DbUpdateConcurrencyException => (StatusCodes.Status409Conflict, "Concurrency conflict",
                "The data was modified by another request (for example, stock changed). Please reload and try again.", null),
            DbUpdateException => (StatusCodes.Status409Conflict, "Conflict",
                "The change could not be saved because it conflicts with existing data.", null),
            _ => (StatusCodes.Status500InternalServerError, "An unexpected error occurred",
                "An internal server error occurred. Please try again later.", null)
        };
}
