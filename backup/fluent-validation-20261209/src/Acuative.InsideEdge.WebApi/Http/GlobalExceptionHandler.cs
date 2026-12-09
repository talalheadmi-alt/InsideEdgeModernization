using System.ComponentModel.DataAnnotations;
using Acuative.InsideEdge.Application.Common.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Acuative.InsideEdge.WebApi.Http;

internal sealed class GlobalExceptionHandler(
    IProblemDetailsService problemDetails,
    IHostEnvironment environment,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    private const int ClientClosedRequest = 499;

    private static readonly HashSet<int> UnavailableSqlErrors =
        [-2, -1, 2, 20, 53, 64, 121, 233, 4060, 10053, 10054, 10060, 10061, 11001, 18456, 40613];

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is OperationCanceledException && httpContext.RequestAborted.IsCancellationRequested)
        {
            httpContext.Response.StatusCode = ClientClosedRequest;
            return true;
        }

        var (status, code, title) = Classify(exception);

        if (status >= StatusCodes.Status500InternalServerError)
        {
            logger.LogError(exception, "Request {Method} {Path} failed with {StatusCode}.", httpContext.Request.Method, httpContext.Request.Path, status);
        }
        else
        {
            logger.LogWarning("Request {Method} {Path} failed with {StatusCode}: {ExceptionType}.", httpContext.Request.Method, httpContext.Request.Path, status, exception.GetType().Name);
        }

        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = exception is ValidationException ? exception.Message : null
        };
        problem.Extensions["code"] = code;

        if (environment.IsDevelopment())
        {
            problem.Extensions["exception"] = new { type = exception.GetType().FullName, message = exception.Message };
        }

        httpContext.Response.StatusCode = status;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem,
            Exception = exception
        });
    }

    private static (int Status, string Code, string Title) Classify(Exception exception) => exception switch
    {
        BadHttpRequestException bad => (bad.StatusCode, "request.invalid", "The request is not valid."),
        ValidationException => (StatusCodes.Status400BadRequest, "validation.failed", "One or more fields are invalid."),
        KeyNotFoundException => (StatusCodes.Status404NotFound, "record.not_found", "The record was not found."),
        ConcurrencyConflictException or DbUpdateConcurrencyException =>
            (StatusCodes.Status409Conflict, "record.concurrency_conflict", "The record was changed by another user. Reload it and try again."),
        DuplicateKeyException => (StatusCodes.Status409Conflict, "record.duplicate", "A record with the same key already exists."),
        ReferenceConstraintException => (StatusCodes.Status409Conflict, "record.reference_conflict", "The change conflicts with related records."),
        UnauthorizedAccessException => (StatusCodes.Status403Forbidden, "auth.forbidden", "You do not have permission to do this."),
        _ when IsDatabaseUnavailable(exception) =>
            (StatusCodes.Status503ServiceUnavailable, "database.unavailable", "The database is not available. Try again later."),
        _ => (StatusCodes.Status500InternalServerError, "server.error", "An unexpected error occurred.")
    };

    private static bool IsDatabaseUnavailable(Exception exception) => exception switch
    {
        TimeoutException or RetryLimitExceededException => true,
        SqlException sql => UnavailableSqlErrors.Contains(sql.Number)
            || sql.Errors.Cast<SqlError>().Any(error => UnavailableSqlErrors.Contains(error.Number)),
        _ => exception.InnerException is { } inner && IsDatabaseUnavailable(inner)
    };
}
