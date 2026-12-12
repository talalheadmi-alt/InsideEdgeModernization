using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Setup.Geography.Contracts;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Geography.Validators;

public sealed class CreateCountryRequestValidator : AbstractValidator<CreateCountryRequest>
{
    public CreateCountryRequestValidator()
    {
        RuleFor(x => x.CountryCode).NotEmpty().MaximumLength(3);
        RuleFor(x => x.CountryName).NotEmpty().MaximumLength(35);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
        RuleFor(x => x.ZipMask).MaximumLength(20);
        RuleFor(x => x.PhoneMask).MaximumLength(20);
        RuleFor(x => x.UsTerritoryInd).MaximumLength(1);
        RuleFor(x => x.StateReqInd).MaximumLength(1);
        RuleFor(x => x.PhoneCode).MaximumLength(10);
        RuleFor(x => x.RegionCd).MaximumLength(5);
    }
}

public sealed class UpdateCountryRequestValidator : AbstractValidator<UpdateCountryRequest>
{
    public UpdateCountryRequestValidator()
    {
        RuleFor(x => x.CountryName).NotEmpty().MaximumLength(35);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
        RuleFor(x => x.ZipMask).MaximumLength(20);
        RuleFor(x => x.PhoneMask).MaximumLength(20);
        RuleFor(x => x.UsTerritoryInd).MaximumLength(1);
        RuleFor(x => x.StateReqInd).MaximumLength(1);
        RuleFor(x => x.PhoneCode).MaximumLength(10);
        RuleFor(x => x.RegionCd).MaximumLength(5);
        RuleFor(x => x.RowVersion).NotNull();
    }
}
