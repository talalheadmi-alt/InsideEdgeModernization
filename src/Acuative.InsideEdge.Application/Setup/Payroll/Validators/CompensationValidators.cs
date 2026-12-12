using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Setup.Payroll.Contracts;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Payroll.Validators;

public sealed class CreateCompensationRequestValidator : AbstractValidator<CreateCompensationRequest>
{
    public CreateCompensationRequestValidator()
    {
        RuleFor(x => x.CompCd).NotEmpty().MaximumLength(2);
        RuleFor(x => x.CompDesc).MaximumLength(50);
        RuleFor(x => x.CompAmt).DecimalPrecision(9, 2);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
    }
}

public sealed class UpdateCompensationRequestValidator : AbstractValidator<UpdateCompensationRequest>
{
    public UpdateCompensationRequestValidator()
    {
        RuleFor(x => x.CompDesc).MaximumLength(50);
        RuleFor(x => x.CompAmt).DecimalPrecision(9, 2);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
        RuleFor(x => x.RowVersion).NotNull();
    }
}
