using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Employees.Validators;

public sealed class CreateEmpTitleRequestValidator : AbstractValidator<CreateEmpTitleRequest>
{
    public CreateEmpTitleRequestValidator()
    {
        RuleFor(x => x.EmpTitleCd).NotEmpty().MaximumLength(5);
        RuleFor(x => x.EmpTitleDesc).NotEmpty().MaximumLength(50);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
    }
}

public sealed class UpdateEmpTitleRequestValidator : AbstractValidator<UpdateEmpTitleRequest>
{
    public UpdateEmpTitleRequestValidator()
    {
        RuleFor(x => x.EmpTitleDesc).NotEmpty().MaximumLength(50);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
        RuleFor(x => x.RowVersion).NotNull();
    }
}
