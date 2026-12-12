using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Setup.Clients.Contracts;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Clients.Validators;

public sealed class CreateClientBillingTypeRequestValidator : AbstractValidator<CreateClientBillingTypeRequest>
{
    public CreateClientBillingTypeRequestValidator()
    {
        RuleFor(x => x.BillingTypeCd).NotEmpty().MaximumLength(3);
        RuleFor(x => x.BillingDesc).NotEmpty().MaximumLength(80);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
        RuleFor(x => x.BillingTypeInd).NotEmpty().MaximumLength(1);
    }
}

public sealed class UpdateClientBillingTypeRequestValidator : AbstractValidator<UpdateClientBillingTypeRequest>
{
    public UpdateClientBillingTypeRequestValidator()
    {
        RuleFor(x => x.BillingDesc).NotEmpty().MaximumLength(80);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
        RuleFor(x => x.BillingTypeInd).NotEmpty().MaximumLength(1);
        RuleFor(x => x.RowVersion).NotNull();
    }
}
