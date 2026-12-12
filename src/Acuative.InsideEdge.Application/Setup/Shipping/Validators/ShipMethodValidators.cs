using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Setup.Shipping.Contracts;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Shipping.Validators;

public sealed class CreateShipMethodRequestValidator : AbstractValidator<CreateShipMethodRequest>
{
    public CreateShipMethodRequestValidator()
    {
        RuleFor(x => x.ShipCd).NotEmpty().MaximumLength(3);
        RuleFor(x => x.ShipDesc).NotEmpty().MaximumLength(35);
        RuleFor(x => x.DiscountPct).DecimalPrecision(5, 2);
        RuleFor(x => x.BusinessDays).NotNull();
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
        RuleFor(x => x.CarrierCd).MaximumLength(3);
        RuleFor(x => x.MarkupPct).DecimalPrecision(5, 2);
    }
}

public sealed class UpdateShipMethodRequestValidator : AbstractValidator<UpdateShipMethodRequest>
{
    public UpdateShipMethodRequestValidator()
    {
        RuleFor(x => x.ShipDesc).NotEmpty().MaximumLength(35);
        RuleFor(x => x.DiscountPct).DecimalPrecision(5, 2);
        RuleFor(x => x.BusinessDays).NotNull();
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
        RuleFor(x => x.CarrierCd).MaximumLength(3);
        RuleFor(x => x.MarkupPct).DecimalPrecision(5, 2);
        RuleFor(x => x.RowVersion).NotNull();
    }
}
