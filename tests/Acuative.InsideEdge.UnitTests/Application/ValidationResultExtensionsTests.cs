using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.SharedKernel.Results;
using FluentValidation.Results;

namespace Acuative.InsideEdge.UnitTests.Application;

public sealed class ValidationResultExtensionsTests
{
    [Fact]
    public void A_valid_result_is_no_error() =>
        Assert.Null(new ValidationResult().ToError());

    [Fact]
    public void Failures_become_the_validation_error_grouped_by_field_without_repeats()
    {
        var result = new ValidationResult(
        [
            new ValidationFailure("CarrierName", "Carrier Name is required."),
            new ValidationFailure("CarrierName", "Carrier Name is required."),
            new ValidationFailure("CarrierName", "Use at most 30 characters."),
            new ValidationFailure("CarrierCountry", "Carrier Country is required."),
        ]);

        var error = result.ToError();

        Assert.NotNull(error);
        Assert.Equal("validation.failed", error.Code);
        Assert.Equal(ErrorType.Validation, error.Type);
        Assert.Equal("One or more fields are invalid.", error.Message);
        Assert.NotNull(error.ValidationErrors);
        Assert.Equal(["CarrierCountry", "CarrierName"], error.ValidationErrors.Keys.Order(StringComparer.Ordinal));
        Assert.Equal(["Carrier Name is required.", "Use at most 30 characters."], error.ValidationErrors["CarrierName"]);
        Assert.Equal(["Carrier Country is required."], error.ValidationErrors["CarrierCountry"]);
    }
}
