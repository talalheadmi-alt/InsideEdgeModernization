using Acuative.InsideEdge.Application.Common.Resources;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.Application.Common.Validation;

/// <summary>Collects messages per field for rule checks that run after the validators (they need the database).</summary>
public sealed class FieldErrors
{
    private readonly Dictionary<string, List<string>> _errors = new(StringComparer.Ordinal);

    public bool HasErrors => _errors.Count > 0;

    public void Add(string field, string message)
    {
        if (!_errors.TryGetValue(field, out var messages))
        {
            messages = [];
            _errors[field] = messages;
        }

        if (!messages.Contains(message, StringComparer.Ordinal))
        {
            messages.Add(message);
        }
    }

    /// <summary>Null without errors; otherwise "validation.failed" with the same shape the validators produce.</summary>
    public Error? ToError() => _errors.Count == 0
        ? null
        : Error.Validation(
            "validation.failed",
            ErrorMessages.ValidationFailed,
            _errors.ToDictionary(e => e.Key, e => e.Value.ToArray(), StringComparer.Ordinal));
}
