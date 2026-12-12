using Acuative.InsideEdge.Application.Setup.Telecom.Contracts;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Telecom.Validators;

public sealed class CreateCarrierRequestValidator : AbstractValidator<CreateCarrierRequest>
{
    public CreateCarrierRequestValidator()
    {
        RuleFor(x => x.CarrierName).NotEmpty().MaximumLength(30);
        RuleFor(x => x.CarrierCountry).NotEmpty().MaximumLength(3);
        RuleFor(x => x.CarrierAddr1).MaximumLength(100);
        RuleFor(x => x.CarrierAddr2).MaximumLength(100);
        RuleFor(x => x.CarrierCity).MaximumLength(35);
        RuleFor(x => x.CarrierState).MaximumLength(3);
        RuleFor(x => x.CarrierZip).MaximumLength(9);
        RuleFor(x => x.CarrierPhoneNum).MaximumLength(20);
        RuleFor(x => x.CarrierPhoneExt).MaximumLength(10);
        RuleFor(x => x.TextMsgAddr).MaximumLength(100);
    }
}

public sealed class UpdateCarrierRequestValidator : AbstractValidator<UpdateCarrierRequest>
{
    public UpdateCarrierRequestValidator()
    {
        RuleFor(x => x.CarrierName).NotEmpty().MaximumLength(30);
        RuleFor(x => x.CarrierCountry).NotEmpty().MaximumLength(3);
        RuleFor(x => x.CarrierAddr1).MaximumLength(100);
        RuleFor(x => x.CarrierAddr2).MaximumLength(100);
        RuleFor(x => x.CarrierCity).MaximumLength(35);
        RuleFor(x => x.CarrierState).MaximumLength(3);
        RuleFor(x => x.CarrierZip).MaximumLength(9);
        RuleFor(x => x.CarrierPhoneNum).MaximumLength(20);
        RuleFor(x => x.CarrierPhoneExt).MaximumLength(10);
        RuleFor(x => x.TextMsgAddr).MaximumLength(100);
        RuleFor(x => x.RowVersion).NotNull();
    }
}
