using Acuative.InsideEdge.Application.Common.Resources;
using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Setup.Labor.Contracts;
using Acuative.InsideEdge.Application.Setup.Labor.Services;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Labor.Validators;

/// <summary>
/// Field rules of the Labor Codes form (legacy LaborCodesandRates: the yellow required fields Labor Code, Labor
/// Description, Tax Code, Labor Type Code and Labor Class Code, the text box lengths and the List Price, ETC and Number
/// of Trips checks of SaveLabor). The requests are not setup catalog tables, so the legacy captions are given with
/// WithName. The active dropdown values and the duplicate code need the database and are checked in LaborCodeService.
/// </summary>
public sealed class CreateLaborCodeRequestValidator : AbstractValidator<CreateLaborCodeRequest>
{
    public CreateLaborCodeRequestValidator()
    {
        RuleFor(x => x.LaborCd).NotEmpty().WithName("Labor Code").MaximumLength(LaborCodeText.CodeMaxLength)
            .Matches(LaborCodeText.CodePattern).WithMessage(_ => ErrorMessages.LaborCodeInvalidCharacters);
        LaborCodeRules.Apply(this);
    }
}

public sealed class UpdateLaborCodeRequestValidator : AbstractValidator<UpdateLaborCodeRequest>
{
    public UpdateLaborCodeRequestValidator()
    {
        LaborCodeRules.Apply(this);
        RuleFor(x => x.RowVersion).NotNull();
    }
}

internal static class LaborCodeRules
{
    /// <summary>list_price decimal(9,2) (legacy ctxtListPrice: 7 whole digits, at least 0).</summary>
    private const int ListPricePrecision = 9;

    /// <summary>etc decimal(5,2) (legacy ctxtETC: 3 whole digits and 2 decimals, at least 0).</summary>
    private const int EtcPrecision = 5;

    private const int Scale = 2;

    public static void Apply<T>(AbstractValidator<T> validator) where T : ILaborCodeRequest
    {
        validator.RuleFor(x => x.LaborDesc).NotEmpty().WithName("Labor Description").MaximumLength(LaborCodeText.DescriptionMaxLength)
            .Must(HasNoAngleBrackets).WithMessage(_ => ErrorMessages.LaborCodeDescriptionInvalidCharacters);
        validator.RuleFor(x => x.TaxCdType).NotEmpty().WithName("Tax Code").MaximumLength(LaborCodeText.TaxCodeMaxLength);
        validator.RuleFor(x => x.LaborTypeCd).NotEmpty().WithName("Labor Type Code").MaximumLength(LaborCodeText.TypeOrClassMaxLength);
        validator.RuleFor(x => x.LaborClassCd).NotEmpty().WithName("Labor Class Code").MaximumLength(LaborCodeText.TypeOrClassMaxLength);
        validator.RuleFor(x => x.ListPrice).Must(value => IsAmount(value, ListPricePrecision)).WithMessage(_ => ErrorMessages.LaborCodeListPriceInvalid);
        validator.RuleFor(x => x.Etc).Must(value => IsAmount(value, EtcPrecision)).WithMessage(_ => ErrorMessages.LaborCodeEtcInvalid);
        validator.RuleFor(x => x.NumOfTrips).Must(value => value is null or (>= 0 and <= LaborCodeText.TripsMax)).WithMessage(_ => ErrorMessages.LaborCodeTripsInvalid);
        validator.RuleFor(x => x.Comments).MaximumLength(LaborCodeText.CommentsMaxLength);
        validator.RuleFor(x => x.CommonInd).YesNoFlag();
        validator.RuleFor(x => x.RestrictedInd).YesNoFlag();
        validator.RuleFor(x => x.ActiveInd).YesNoFlag();
    }

    /// <summary>Blank is 0 (legacy SaveLabor); otherwise at least 0 and within the digits of the column.</summary>
    private static bool IsAmount(decimal? value, int precision) => value is not { } number || (number >= 0 && DecimalDigits.Fits(number, precision, Scale));

    private static bool HasNoAngleBrackets(string? value) => value is null || value.IndexOfAny(['<', '>']) < 0;
}
