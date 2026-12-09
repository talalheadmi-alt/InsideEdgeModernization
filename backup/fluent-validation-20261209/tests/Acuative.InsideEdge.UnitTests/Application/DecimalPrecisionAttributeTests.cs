using System.ComponentModel.DataAnnotations;
using Acuative.InsideEdge.Application.Common.Validation;

namespace Acuative.InsideEdge.UnitTests.Application;

public sealed class DecimalPrecisionAttributeTests
{
    private readonly DecimalPrecisionAttribute _attribute = new(5, 2); // decimal(5,2)

    [Theory]
    [InlineData("123.45")]
    [InlineData("-123.45")]
    [InlineData("1.230")]   // trailing zero is not a significant digit
    [InlineData("0")]
    public void Values_that_fit_are_valid(string value) =>
        Assert.Null(_attribute.GetValidationResult(decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture), Context()));

    [Theory]
    [InlineData("1234.5")]  // four digits before the point
    [InlineData("1.234")]   // three digits after the point
    public void Values_that_do_not_fit_are_invalid(string value) =>
        Assert.NotNull(_attribute.GetValidationResult(decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture), Context()));

    private static ValidationContext Context() => new(new object()) { MemberName = "MarkupPct", DisplayName = "MarkupPct" };
}
