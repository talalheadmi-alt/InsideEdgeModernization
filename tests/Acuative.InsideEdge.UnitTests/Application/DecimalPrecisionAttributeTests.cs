using System.ComponentModel.DataAnnotations;
using Acuative.InsideEdge.Application.Common.Validation;

namespace Acuative.InsideEdge.UnitTests.Application;

public sealed class DecimalPrecisionAttributeTests
{
    /// <summary>Values that fit decimal(5,2). Shared with ValidationRuleTests so the FluentValidation rule is checked on the same cases.</summary>
    public static TheoryData<string> ValuesThatFit { get; } =
    [
        "123.45",
        "-123.45",
        "1.230",    // trailing zero is not a significant digit
        "0",
    ];

    /// <summary>Values that do not fit decimal(5,2).</summary>
    public static TheoryData<string> ValuesThatDoNotFit { get; } =
    [
        "1234.5",   // four digits before the point
        "1.234",    // three digits after the point
    ];

    private readonly DecimalPrecisionAttribute _attribute = new(5, 2); // decimal(5,2)

    [Theory]
    [MemberData(nameof(ValuesThatFit))]
    public void Values_that_fit_are_valid(string value) =>
        Assert.Null(_attribute.GetValidationResult(decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture), Context()));

    [Theory]
    [MemberData(nameof(ValuesThatDoNotFit))]
    public void Values_that_do_not_fit_are_invalid(string value) =>
        Assert.NotNull(_attribute.GetValidationResult(decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture), Context()));

    private static ValidationContext Context() => new(new object()) { MemberName = "MarkupPct", DisplayName = "MarkupPct" };
}
