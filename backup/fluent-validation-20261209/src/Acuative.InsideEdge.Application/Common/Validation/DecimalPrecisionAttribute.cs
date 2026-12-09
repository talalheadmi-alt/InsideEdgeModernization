using System.ComponentModel.DataAnnotations;
using System.Globalization;

namespace Acuative.InsideEdge.Application.Common.Validation;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class DecimalPrecisionAttribute(int precision, int scale) : ValidationAttribute
{
    public int Precision { get; } = precision;
    public int Scale { get; } = scale;

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is null)
        {
            return ValidationResult.Success;
        }

        var number = Math.Abs(Convert.ToDecimal(value, CultureInfo.InvariantCulture));
        var text = number.ToString(CultureInfo.InvariantCulture);
        var separator = text.IndexOf('.', StringComparison.Ordinal);
        var integerPart = separator < 0 ? text : text[..separator];
        var fractionPart = separator < 0 ? string.Empty : text[(separator + 1)..].TrimEnd('0');
        var integerDigits = integerPart.TrimStart('0').Length;

        if (integerDigits <= Precision - Scale && fractionPart.Length <= Scale)
        {
            return ValidationResult.Success;
        }

        var member = validationContext.MemberName ?? validationContext.DisplayName;
        return new ValidationResult(
            ErrorMessage ?? $"{validationContext.DisplayName} allows at most {Precision - Scale} digits before and {Scale} after the decimal point.",
            member is null ? null : [member]);
    }
}
