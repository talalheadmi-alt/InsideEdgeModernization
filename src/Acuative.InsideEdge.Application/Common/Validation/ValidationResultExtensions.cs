using Acuative.InsideEdge.Application.Common.Resources;
using Acuative.InsideEdge.SharedKernel.Results;
using FluentValidation.Results;

namespace Acuative.InsideEdge.Application.Common.Validation;

public static class ValidationResultExtensions
{
    /// <summary>
    /// Null when the result is valid; otherwise the "validation.failed" error with the messages grouped by property,
    /// the same shape <see cref="ObjectValidator"/> returns (the API turns it into a 400 with an errors map).
    /// </summary>
    public static Error? ToError(this ValidationResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        if (result.IsValid)
        {
            return null;
        }

        var errors = result.Errors
            .GroupBy(failure => failure.PropertyName ?? string.Empty, StringComparer.Ordinal)
            .ToDictionary(
                group => group.Key,
                group => group.Select(failure => failure.ErrorMessage).Distinct(StringComparer.Ordinal).ToArray(),
                StringComparer.Ordinal);

        return Error.Validation("validation.failed", ErrorMessages.ValidationFailed, errors);
    }
}
