using System.Globalization;
using Acuative.InsideEdge.Application;
using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Setup.Geography.Contracts;
using Acuative.InsideEdge.Application.Setup.Geography.Validators;
using Acuative.InsideEdge.Application.Setup.ReferenceCodes.Contracts;
using Acuative.InsideEdge.Application.Setup.ReferenceCodes.Validators;
using Acuative.InsideEdge.Application.Setup.Shipping.Contracts;
using Acuative.InsideEdge.Application.Setup.Shipping.Validators;
using Acuative.InsideEdge.Application.Setup.Telecom.Contracts;
using Acuative.InsideEdge.Application.Setup.Telecom.Validators;
using FluentValidation;
using FluentValidation.Resources;
using FluentValidation.Results;

namespace Acuative.InsideEdge.UnitTests.Application;

/// <summary>
/// The generated validators return the messages of ErrorMessages.resx and name the field by the label the setup form shows.
/// </summary>
public sealed class SetupValidationMessagesTests
{
    private static readonly CultureInfo English = CultureInfo.GetCultureInfo("en");

    public SetupValidationMessagesTests() => DependencyInjection.ConfigureValidation();

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public void A_missing_or_blank_required_text_names_the_field(string? name)
    {
        var result = new CreateCarrierRequestValidator().Validate(new CreateCarrierRequest { CarrierName = name, CarrierCountry = "USA" });

        Assert.Equal(["Carrier Name is required."], Messages(result, nameof(CreateCarrierRequest.CarrierName)));
        Assert.Single(result.Errors);
    }

    [Fact]
    public void Text_longer_than_the_column_gets_the_length_message()
    {
        var result = new CreateCarrierRequestValidator().Validate(new CreateCarrierRequest { CarrierName = new string('A', 31), CarrierCountry = "USA" });

        Assert.Equal(["Use at most 30 characters."], Messages(result, nameof(CreateCarrierRequest.CarrierName)));
        Assert.Single(result.Errors);
    }

    [Fact]
    public void A_field_gets_only_its_first_message()
    {
        var result = new CreateCarrierRequestValidator().Validate(new CreateCarrierRequest { CarrierName = new string(' ', 31), CarrierCountry = "USA" });

        Assert.Equal(["Carrier Name is required."], Messages(result, nameof(CreateCarrierRequest.CarrierName)));
    }

    [Fact]
    public void Every_failed_field_is_reported()
    {
        var result = new CreateCarrierRequestValidator().Validate(new CreateCarrierRequest());

        Assert.Equal(["Carrier Name is required."], Messages(result, nameof(CreateCarrierRequest.CarrierName)));
        Assert.Equal(["Carrier Country is required."], Messages(result, nameof(CreateCarrierRequest.CarrierCountry)));
        Assert.Equal(2, result.Errors.Count);
    }

    [Fact]
    public void Label_overrides_of_the_setup_form_are_used()
    {
        var result = new CreateZoneRequestValidator().Validate(new CreateZoneRequest());

        Assert.Equal(["Region Description is required."], Messages(result, nameof(CreateZoneRequest.ZoneDesc)));
        Assert.Equal(["Region ID is required."], Messages(result, nameof(CreateZoneRequest.ZoneId)));
    }

    [Fact]
    public void Legacy_abbreviations_are_expanded_like_the_setup_form()
    {
        var result = new CreateCommentTypeRequestValidator().Validate(new CreateCommentTypeRequest());

        Assert.Equal(["Comment Type Description is required."], Messages(result, nameof(CreateCommentTypeRequest.CommentTypeDesc)));
    }

    [Fact]
    public void Required_decimals_and_their_digits_are_checked()
    {
        var missing = new CreatePackageRequestValidator().Validate(new CreatePackageRequest { PackageCd = "P1", SalePrice = 1m });
        var tooBig = new CreatePackageRequestValidator().Validate(new CreatePackageRequest { PackageCd = "P1", MfgListPrice = 123456789012m, SalePrice = 1.005m });

        Assert.Equal(["Manufacturer List Price is required."], Messages(missing, nameof(CreatePackageRequest.MfgListPrice)));
        Assert.Single(missing.Errors);
        Assert.Equal(["Use at most 11 digits before and 2 after the decimal point."], Messages(tooBig, nameof(CreatePackageRequest.MfgListPrice)));
        Assert.Equal(["Use at most 11 digits before and 2 after the decimal point."], Messages(tooBig, nameof(CreatePackageRequest.SalePrice)));
    }

    [Theory]
    [InlineData("X")]
    [InlineData("XX")]
    public void The_active_flag_accepts_only_Y_or_N(string flag)
    {
        var result = new CreateCountryRequestValidator().Validate(new CreateCountryRequest { CountryCode = "USA", CountryName = "United States", ActiveInd = flag });

        Assert.Equal(["Use Y or N."], Messages(result, nameof(CreateCountryRequest.ActiveInd)));
        Assert.Single(result.Errors);
    }

    [Fact]
    public void An_update_without_its_row_version_is_rejected()
    {
        var result = new UpdateCarrierRequestValidator().Validate(new UpdateCarrierRequest { CarrierName = "Acme", CarrierCountry = "USA" });

        Assert.Equal(["Row Version is required."], Messages(result, nameof(UpdateCarrierRequest.RowVersion)));
        Assert.Single(result.Errors);
    }

    [Fact]
    public void Types_outside_the_setup_catalog_keep_the_fluent_validation_name()
    {
        var validator = new InlineValidator<NotASetupRequest> { v => v.RuleFor(x => x.ReorderLevel).NotNull() };

        var result = validator.Validate(new NotASetupRequest());

        Assert.Equal(["Reorder Level is required."], Messages(result, nameof(NotASetupRequest.ReorderLevel)));
    }

    [Fact]
    public void The_language_manager_reads_the_resx_and_falls_back_to_fluent_validation()
    {
        var manager = new ResourceLanguageManager();

        Assert.Equal("{PropertyName} is required.", manager.GetString("NotEmptyValidator", English));
        Assert.Equal("Use at most {MaxLength} characters.", manager.GetString("MaximumLengthValidator", English));
        Assert.Equal(new LanguageManager().GetString("EmailValidator", English), manager.GetString("EmailValidator", English));
        Assert.NotEmpty(manager.GetString("EmailValidator", English));
    }

    private static string[] Messages(ValidationResult result, string property) =>
        result.Errors.Where(e => e.PropertyName == property).Select(e => e.ErrorMessage).ToArray();

    private sealed class NotASetupRequest
    {
        public int? ReorderLevel { get; init; }
    }
}
