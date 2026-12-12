using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Employees.Validators;

public sealed class CreateEmpTypeRequestValidator : AbstractValidator<CreateEmpTypeRequest>
{
    public CreateEmpTypeRequestValidator()
    {
        RuleFor(x => x.EmpTypeCd).NotEmpty().MaximumLength(4);
        RuleFor(x => x.EmpTypeDesc).NotEmpty().MaximumLength(35);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
        RuleFor(x => x.ZoneReqInd).NotEmpty().MaximumLength(1);
        RuleFor(x => x.DispatchZoneReqInd).MaximumLength(1);
    }
}

public sealed class UpdateEmpTypeRequestValidator : AbstractValidator<UpdateEmpTypeRequest>
{
    public UpdateEmpTypeRequestValidator()
    {
        RuleFor(x => x.EmpTypeDesc).NotEmpty().MaximumLength(35);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
        RuleFor(x => x.ZoneReqInd).NotEmpty().MaximumLength(1);
        RuleFor(x => x.DispatchZoneReqInd).MaximumLength(1);
        RuleFor(x => x.RowVersion).NotNull();
    }
}
