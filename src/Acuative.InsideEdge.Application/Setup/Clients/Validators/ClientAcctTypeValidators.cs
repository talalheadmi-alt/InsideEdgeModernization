using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Setup.Clients.Contracts;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Clients.Validators;

public sealed class CreateClientAcctTypeRequestValidator : AbstractValidator<CreateClientAcctTypeRequest>
{
    public CreateClientAcctTypeRequestValidator()
    {
        RuleFor(x => x.AcctTypeCd).NotEmpty().MaximumLength(3);
        RuleFor(x => x.AcctTypeDesc).NotEmpty().MaximumLength(50);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
        RuleFor(x => x.GlAcctTypeCd).MaximumLength(4);
    }
}

public sealed class UpdateClientAcctTypeRequestValidator : AbstractValidator<UpdateClientAcctTypeRequest>
{
    public UpdateClientAcctTypeRequestValidator()
    {
        RuleFor(x => x.AcctTypeDesc).NotEmpty().MaximumLength(50);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
        RuleFor(x => x.GlAcctTypeCd).MaximumLength(4);
        RuleFor(x => x.RowVersion).NotNull();
    }
}
