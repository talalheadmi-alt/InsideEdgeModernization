using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Employees.Validators;

public sealed class CreateEmpPhoneTypeRequestValidator : AbstractValidator<CreateEmpPhoneTypeRequest>
{
    public CreateEmpPhoneTypeRequestValidator()
    {
        RuleFor(x => x.EmpPhoneTypeCd).NotEmpty().MaximumLength(3);
        RuleFor(x => x.EmpPhoneTypeDesc).NotEmpty().MaximumLength(20);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
    }
}

public sealed class UpdateEmpPhoneTypeRequestValidator : AbstractValidator<UpdateEmpPhoneTypeRequest>
{
    public UpdateEmpPhoneTypeRequestValidator()
    {
        RuleFor(x => x.EmpPhoneTypeDesc).NotEmpty().MaximumLength(20);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
        RuleFor(x => x.RowVersion).NotNull();
    }
}
