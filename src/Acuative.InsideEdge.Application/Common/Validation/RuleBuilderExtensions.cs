using FluentValidation;

namespace Acuative.InsideEdge.Application.Common.Validation;

/// <summary>The legacy column rules the setup validators use besides FluentValidation's own.</summary>
public static class RuleBuilderExtensions
{
    /// <summary>At most precision - scale digits before and scale digits after the decimal point (SQL decimal(p, s)).</summary>
    public static IRuleBuilderOptions<T, decimal?> DecimalPrecision<T>(this IRuleBuilder<T, decimal?> ruleBuilder, int precision, int scale)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        return ruleBuilder.SetValidator(new DecimalPrecisionValidator<T>(precision, scale));
    }

    /// <summary>"Y" or "N"; an empty value is allowed.</summary>
    public static IRuleBuilderOptions<T, string?> YesNoFlag<T>(this IRuleBuilder<T, string?> ruleBuilder)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        return ruleBuilder.SetValidator(new YesNoFlagValidator<T>());
    }
}
