using Acuative.InsideEdge.Application.Setup.Payroll.Contracts;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Payroll.Validators;

public sealed class CreatePayrollScheduleRequestValidator : AbstractValidator<CreatePayrollScheduleRequest>
{
    public CreatePayrollScheduleRequestValidator()
    {
        RuleFor(x => x.StartDt).NotNull();
        RuleFor(x => x.EndDt).NotNull();
        RuleFor(x => x.PayDt).NotNull();
        RuleFor(x => x.PayrollNum).NotNull();
        RuleFor(x => x.W2Year).NotNull();
        RuleFor(x => x.ClosedInd).MaximumLength(1);
    }
}

public sealed class UpdatePayrollScheduleRequestValidator : AbstractValidator<UpdatePayrollScheduleRequest>
{
    public UpdatePayrollScheduleRequestValidator()
    {
        RuleFor(x => x.PayDt).NotNull();
        RuleFor(x => x.PayrollNum).NotNull();
        RuleFor(x => x.W2Year).NotNull();
        RuleFor(x => x.ClosedInd).MaximumLength(1);
        RuleFor(x => x.RowVersion).NotNull();
    }
}
