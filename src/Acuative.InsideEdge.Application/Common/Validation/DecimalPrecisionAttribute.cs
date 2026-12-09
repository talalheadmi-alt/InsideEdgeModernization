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
        if (value is null || DecimalDigits.Fits(Convert.ToDecimal(value, CultureInfo.InvariantCulture), Precision, Scale))
        {
            return ValidationResult.Success;
        }

        var member = validationContext.MemberName ?? validationContext.DisplayName;
        return new ValidationResult(
            ErrorMessage ?? $"{validationContext.DisplayName} allows at most {Precision - Scale} digits before and {Scale} after the decimal point.",
            member is null ? null : [member]);
    }
}
