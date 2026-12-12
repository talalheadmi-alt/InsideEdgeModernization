using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Setup.Clients.Contracts;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Clients.Validators;

public sealed class CreatePeriodRequestValidator : AbstractValidator<CreatePeriodRequest>
{
    public CreatePeriodRequestValidator()
    {
        RuleFor(x => x.PeriodMo).NotNull().DecimalPrecision(2, 0);
        RuleFor(x => x.PeriodYr).NotNull().DecimalPrecision(4, 0);
        RuleFor(x => x.ClosedInd).MaximumLength(1);
    }
}

public sealed class UpdatePeriodRequestValidator : AbstractValidator<UpdatePeriodRequest>
{
    public UpdatePeriodRequestValidator()
    {
        RuleFor(x => x.ClosedInd).MaximumLength(1);
        RuleFor(x => x.RowVersion).NotNull();
    }
}
