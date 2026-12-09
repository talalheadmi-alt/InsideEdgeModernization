using FluentValidation;
using FluentValidation.Validators;

namespace Acuative.InsideEdge.Application.Common.Validation;

/// <summary>
/// The SQL decimal(precision, scale) digit rule, the same check as <see cref="DecimalPrecisionAttribute"/>. Null is valid.
/// Message arguments: {IntegerDigits} (precision - scale) and {Scale}.
/// </summary>
public sealed class DecimalPrecisionValidator<T>(int precision, int scale) : PropertyValidator<T, decimal?>
{
    public override string Name => "DecimalPrecisionValidator";

    public int Precision { get; } = precision;
    public int Scale { get; } = scale;

    public override bool IsValid(ValidationContext<T> context, decimal? value)
    {
        if (value is not { } number || DecimalDigits.Fits(number, Precision, Scale))
        {
            return true;
        }

        context.MessageFormatter
            .AppendArgument("IntegerDigits", Precision - Scale)
            .AppendArgument("Scale", Scale);
        return false;
    }

    protected override string GetDefaultMessageTemplate(string errorCode) => Localized(errorCode, Name);
}
