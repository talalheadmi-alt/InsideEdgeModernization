using System.Text.Json;
using Acuative.InsideEdge.SharedKernel.Results;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Acuative.InsideEdge.WebApi.Http;

internal static class ApiResults
{
    private const string CodeExtension = "code";

    public static Results<Ok<T>, ProblemHttpResult> ToOk<T>(this Result<T> result)
    {
        ArgumentNullException.ThrowIfNull(result);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error.ToProblem();
    }

    public static Results<CreatedAtRoute<T>, ProblemHttpResult> ToCreated<T>(this Result<T> result, string routeName, Func<T, object> routeValues)
    {
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(routeValues);

        return result.IsSuccess
            ? TypedResults.CreatedAtRoute(result.Value, routeName, routeValues(result.Value))
            : result.Error.ToProblem();
    }

    public static Results<NoContent, ProblemHttpResult> ToNoContent(this Result result)
    {
        ArgumentNullException.ThrowIfNull(result);
        return result.IsSuccess ? TypedResults.NoContent() : result.Error.ToProblem();
    }

    public static Results<Accepted, ProblemHttpResult> ToAccepted(this Result result)
    {
        ArgumentNullException.ThrowIfNull(result);
        return result.IsSuccess ? TypedResults.Accepted((string?)null) : result.Error.ToProblem();
    }

    public static ProblemHttpResult ToProblem(this Error error)
    {
        ArgumentNullException.ThrowIfNull(error);

        if (error.Type == ErrorType.Validation)
        {
            return TypedResults.Problem(new HttpValidationProblemDetails(ToFieldErrors(error))
            {
                Status = StatusCodes.Status400BadRequest,
                Detail = error.Message,
                Extensions = { [CodeExtension] = error.Code }
            });
        }

        var status = error.Type switch
        {
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
            ErrorType.Forbidden => StatusCodes.Status403Forbidden,
            ErrorType.TooManyRequests => StatusCodes.Status429TooManyRequests,
            ErrorType.Unavailable => StatusCodes.Status503ServiceUnavailable,
            _ => StatusCodes.Status500InternalServerError
        };

        return TypedResults.Problem(
            detail: error.Message,
            statusCode: status,
            extensions: new Dictionary<string, object?> { [CodeExtension] = error.Code });
    }

    private static Dictionary<string, string[]> ToFieldErrors(Error error)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.Ordinal);
        foreach (var (field, messages) in error.ValidationErrors ?? new Dictionary<string, string[]>())
        {
            var name = string.IsNullOrEmpty(field) ? field : JsonNamingPolicy.CamelCase.ConvertName(field);
            errors[name] = errors.TryGetValue(name, out var existing) ? existing.Concat(messages).ToArray() : messages;
        }

        if (errors.Count == 0)
        {
            errors[string.Empty] = [error.Message];
        }

        return errors;
    }
}
