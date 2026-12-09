using System.ComponentModel.DataAnnotations;
using Acuative.InsideEdge.Application.Common.Resources;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.Application.Common.Validation;

public static class ObjectValidator
{
    public static Error? Validate(object instance)
    {
        ArgumentNullException.ThrowIfNull(instance);

        var results = new List<ValidationResult>();
        if (Validator.TryValidateObject(instance, new ValidationContext(instance), results, validateAllProperties: true))
        {
            return null;
        }

        var errors = results
            .SelectMany(r => (r.MemberNames.Any() ? r.MemberNames : [string.Empty])
                .Select(member => (Member: member, Message: r.ErrorMessage ?? "The value is invalid.")))
            .GroupBy(x => x.Member, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.Select(x => x.Message).Distinct().ToArray(), StringComparer.Ordinal);

        return Error.Validation("validation.failed", ErrorMessages.ValidationFailed, errors);
    }

    public static Error Field(string member, string message) =>
        Error.Validation("validation.failed", message, new Dictionary<string, string[]> { [member] = [message] });
}
