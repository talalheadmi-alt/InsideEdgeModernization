using Acuative.InsideEdge.Application.Setup.Shipping.Contracts;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Shipping.Validators;

public sealed class CreateShipViaRequestValidator : AbstractValidator<CreateShipViaRequest>
{
    public CreateShipViaRequestValidator()
    {
        RuleFor(x => x.ContractCd).NotEmpty().MaximumLength(18);
        RuleFor(x => x.ClientId).NotNull();
        RuleFor(x => x.CarrierCd).NotEmpty().MaximumLength(3);
    }
}

public sealed class UpdateShipViaRequestValidator : AbstractValidator<UpdateShipViaRequest>
{
    public UpdateShipViaRequestValidator()
    {
        RuleFor(x => x.RowVersion).NotNull();
    }
}
