using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Acuative.InsideEdge.Application;
using Acuative.InsideEdge.Application.Common.Validation;
using FluentValidation;
using DataAnnotationsContext = System.ComponentModel.DataAnnotations.ValidationContext;

namespace Acuative.InsideEdge.UnitTests.Application;

/// <summary>The DecimalPrecision and YesNoFlag rules accept exactly what the attributes on the setup requests accept.</summary>
public sealed class ValidationRuleTests
{
    public ValidationRuleTests() => DependencyInjection.ConfigureValidation();

    [Theory]
    [MemberData(nameof(DecimalPrecisionAttributeTests.ValuesThatFit), MemberType = typeof(DecimalPrecisionAttributeTests))]
    public void Decimals_the_attribute_accepts_pass_the_rule(string value)
    {
        var number = decimal.Parse(value, CultureInfo.InvariantCulture);

        Assert.True(AttributeAccepts(number, 5, 2));
        Assert.True(RuleAccepts(number, 5, 2));
    }

    [Theory]
    [MemberData(nameof(DecimalPrecisionAttributeTests.ValuesThatDoNotFit), MemberType = typeof(DecimalPrecisionAttributeTests))]
    public void Decimals_the_attribute_rejects_fail_the_rule(string value)
    {
        var number = decimal.Parse(value, CultureInfo.InvariantCulture);

        Assert.False(AttributeAccepts(number, 5, 2));
        Assert.False(RuleAccepts(number, 5, 2));
    }

    [Fact]
    public void An_empty_decimal_passes_the_rule() =>
        Assert.True(DecimalValidator(5, 2).Validate(new Amount()).IsValid);

    [Fact]
    public void The_decimal_message_names_the_digit_limits()
    {
        var result = DecimalValidator(9, 2).Validate(new Amount { Value = 12345678m });

        Assert.Equal(["Use at most 7 digits before and 2 after the decimal point."], result.Errors.Select(e => e.ErrorMessage));
    }

    [Theory]
    [InlineData("Y")]
    [InlineData("N")]
    [InlineData(null)]
    [InlineData("")]
    public void Y_N_and_empty_flags_pass(string? flag)
    {
        Assert.True(new RegularExpressionAttribute("^[YN]$").IsValid(flag));
        Assert.True(FlagValidator().Validate(new Flag { Value = flag }).IsValid);
    }

    [Theory]
    [InlineData("y")]
    [InlineData("X")]
    [InlineData("YN")]
    [InlineData("Y\n")]
    [InlineData(" ")]
    public void Other_flag_values_fail_with_the_flag_message(string flag)
    {
        Assert.False(new RegularExpressionAttribute("^[YN]$").IsValid(flag));
        var result = FlagValidator().Validate(new Flag { Value = flag });

        Assert.Equal(["Use Y or N."], result.Errors.Select(e => e.ErrorMessage));
    }

    private static bool AttributeAccepts(decimal value, int precision, int scale) =>
        new DecimalPrecisionAttribute(precision, scale).GetValidationResult(value, new DataAnnotationsContext(new object()) { MemberName = "Value" }) is null;

    private static bool RuleAccepts(decimal value, int precision, int scale) =>
        DecimalValidator(precision, scale).Validate(new Amount { Value = value }).IsValid;

    private static InlineValidator<Amount> DecimalValidator(int precision, int scale) =>
        new() { v => v.RuleFor(x => x.Value).DecimalPrecision(precision, scale) };

    private static InlineValidator<Flag> FlagValidator() => new() { v => v.RuleFor(x => x.Value).YesNoFlag() };

    private sealed class Amount
    {
        public decimal? Value { get; init; }
    }

    private sealed class Flag
    {
        public string? Value { get; init; }
    }
}
