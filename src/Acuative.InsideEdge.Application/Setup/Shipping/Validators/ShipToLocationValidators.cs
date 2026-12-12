using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Setup.Shipping.Contracts;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Shipping.Validators;

public sealed class CreateShipToLocationRequestValidator : AbstractValidator<CreateShipToLocationRequest>
{
    public CreateShipToLocationRequestValidator()
    {
        RuleFor(x => x.ShipToLocationCd).NotEmpty().MaximumLength(1);
        RuleFor(x => x.ShipToLocationDesc).NotEmpty().MaximumLength(20);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
    }
}

public sealed class UpdateShipToLocationRequestValidator : AbstractValidator<UpdateShipToLocationRequest>
{
    public UpdateShipToLocationRequestValidator()
    {
        RuleFor(x => x.ShipToLocationDesc).NotEmpty().MaximumLength(20);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
        RuleFor(x => x.RowVersion).NotNull();
    }
}
