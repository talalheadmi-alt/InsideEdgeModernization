using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Employees.Validators;

public sealed class CreateEmpSkillSetRequestValidator : AbstractValidator<CreateEmpSkillSetRequest>
{
    public CreateEmpSkillSetRequestValidator()
    {
        RuleFor(x => x.EmpSkillCd).NotEmpty().MaximumLength(3);
        RuleFor(x => x.EmpSkillDesc).NotEmpty().MaximumLength(35);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
    }
}

public sealed class UpdateEmpSkillSetRequestValidator : AbstractValidator<UpdateEmpSkillSetRequest>
{
    public UpdateEmpSkillSetRequestValidator()
    {
        RuleFor(x => x.EmpSkillDesc).NotEmpty().MaximumLength(35);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
        RuleFor(x => x.RowVersion).NotNull();
    }
}
