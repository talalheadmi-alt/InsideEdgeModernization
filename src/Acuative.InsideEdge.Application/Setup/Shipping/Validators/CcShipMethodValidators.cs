using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Setup.Shipping.Contracts;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Shipping.Validators;

/// <summary>Hand-written field rules of the Client Shipping Markup requests (mirror the attributes; see SetupValidatorParityTests).</summary>
public sealed class CreateCcShipMethodRequestValidator : AbstractValidator<CreateCcShipMethodRequest>
{
    public CreateCcShipMethodRequestValidator()
    {
        RuleFor(x => x.ClientId).NotNull();
        RuleFor(x => x.ContractCd).MaximumLength(18);
        RuleFor(x => x.ShipCd).NotEmpty().MaximumLength(3);
        RuleFor(x => x.MarkupPct).NotNull().DecimalPrecision(5, 2);
    }
}

public sealed class UpdateCcShipMethodRequestValidator : AbstractValidator<UpdateCcShipMethodRequest>
{
    public UpdateCcShipMethodRequestValidator()
    {
        RuleFor(x => x.MarkupPct).NotNull().DecimalPrecision(5, 2);
        RuleFor(x => x.RowVersion).NotNull();
    }
}
