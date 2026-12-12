using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Setup.Shipping.Contracts;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Shipping.Validators;

public sealed class CreateCountryShipMethodRequestValidator : AbstractValidator<CreateCountryShipMethodRequest>
{
    public CreateCountryShipMethodRequestValidator()
    {
        RuleFor(x => x.Country).NotEmpty().MaximumLength(3);
        RuleFor(x => x.ShipCd).NotEmpty().MaximumLength(3);
        RuleFor(x => x.DiscountPct).DecimalPrecision(5, 2);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
    }
}

public sealed class UpdateCountryShipMethodRequestValidator : AbstractValidator<UpdateCountryShipMethodRequest>
{
    public UpdateCountryShipMethodRequestValidator()
    {
        RuleFor(x => x.Country).NotEmpty().MaximumLength(3);
        RuleFor(x => x.ShipCd).NotEmpty().MaximumLength(3);
        RuleFor(x => x.DiscountPct).DecimalPrecision(5, 2);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
        RuleFor(x => x.RowVersion).NotNull();
    }
}
