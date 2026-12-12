using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Setup.Shipping.Contracts;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Shipping.Validators;

public sealed class CreateShipCarrierRequestValidator : AbstractValidator<CreateShipCarrierRequest>
{
    public CreateShipCarrierRequestValidator()
    {
        RuleFor(x => x.CarrierCd).NotEmpty().MaximumLength(3);
        RuleFor(x => x.CarrierDesc).MaximumLength(25);
        RuleFor(x => x.CarrierWebAddr).MaximumLength(50);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
    }
}

public sealed class UpdateShipCarrierRequestValidator : AbstractValidator<UpdateShipCarrierRequest>
{
    public UpdateShipCarrierRequestValidator()
    {
        RuleFor(x => x.CarrierDesc).MaximumLength(25);
        RuleFor(x => x.CarrierWebAddr).MaximumLength(50);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
        RuleFor(x => x.RowVersion).NotNull();
    }
}
