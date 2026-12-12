using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Setup.Clients.Contracts;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Clients.Validators;

public sealed class CreateClientBillingFreqRequestValidator : AbstractValidator<CreateClientBillingFreqRequest>
{
    public CreateClientBillingFreqRequestValidator()
    {
        RuleFor(x => x.BillingFreq).NotEmpty().MaximumLength(2);
        RuleFor(x => x.BillingFreqDesc).NotEmpty().MaximumLength(50);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
        RuleFor(x => x.BillingTypeInd).NotEmpty().MaximumLength(1);
    }
}

public sealed class UpdateClientBillingFreqRequestValidator : AbstractValidator<UpdateClientBillingFreqRequest>
{
    public UpdateClientBillingFreqRequestValidator()
    {
        RuleFor(x => x.BillingFreqDesc).NotEmpty().MaximumLength(50);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
        RuleFor(x => x.BillingTypeInd).NotEmpty().MaximumLength(1);
        RuleFor(x => x.RowVersion).NotNull();
    }
}
