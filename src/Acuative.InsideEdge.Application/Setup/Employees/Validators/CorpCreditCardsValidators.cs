using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Employees.Validators;

public sealed class CreateCorpCreditCardsRequestValidator : AbstractValidator<CreateCorpCreditCardsRequest>
{
    public CreateCorpCreditCardsRequestValidator()
    {
        RuleFor(x => x.CreditCardTypeCd).NotEmpty().MaximumLength(10);
        RuleFor(x => x.CreditCardDesc).NotEmpty().MaximumLength(35);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
    }
}

public sealed class UpdateCorpCreditCardsRequestValidator : AbstractValidator<UpdateCorpCreditCardsRequest>
{
    public UpdateCorpCreditCardsRequestValidator()
    {
        RuleFor(x => x.CreditCardDesc).NotEmpty().MaximumLength(35);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
        RuleFor(x => x.RowVersion).NotNull();
    }
}
