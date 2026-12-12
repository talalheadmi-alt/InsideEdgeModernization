using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Setup.Clients.Contracts;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Clients.Validators;

public sealed class CreateTermsOfBillingRequestValidator : AbstractValidator<CreateTermsOfBillingRequest>
{
    public CreateTermsOfBillingRequestValidator()
    {
        RuleFor(x => x.TermsCd).NotEmpty().MaximumLength(10);
        RuleFor(x => x.TermsCdDesc).NotEmpty().MaximumLength(35);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
    }
}

public sealed class UpdateTermsOfBillingRequestValidator : AbstractValidator<UpdateTermsOfBillingRequest>
{
    public UpdateTermsOfBillingRequestValidator()
    {
        RuleFor(x => x.TermsCdDesc).NotEmpty().MaximumLength(35);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
        RuleFor(x => x.RowVersion).NotNull();
    }
}
