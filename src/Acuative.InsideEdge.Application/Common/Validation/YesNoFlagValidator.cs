using Acuative.InsideEdge.Domain.Common;
using FluentValidation;
using FluentValidation.Validators;

namespace Acuative.InsideEdge.Application.Common.Validation;

/// <summary>
/// A Y/N flag: exactly "Y" or "N". Null and "" are valid, as with [RegularExpression("^[YN]$")]; use NotEmpty to require a value.
/// </summary>
public sealed class YesNoFlagValidator<T> : PropertyValidator<T, string?>
{
    public override string Name => "YesNoFlagValidator";

    public override bool IsValid(ValidationContext<T> context, string? value) =>
        string.IsNullOrEmpty(value) || value is ActiveFlag.Yes or ActiveFlag.No;

    protected override string GetDefaultMessageTemplate(string errorCode) => Localized(errorCode, Name);
}
