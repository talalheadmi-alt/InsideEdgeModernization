using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Setup.Scheduling.Contracts;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Scheduling.Validators;

public sealed class CreateSchedActivityTypeRequestValidator : AbstractValidator<CreateSchedActivityTypeRequest>
{
    public CreateSchedActivityTypeRequestValidator()
    {
        RuleFor(x => x.ActivityType).NotEmpty().MaximumLength(3);
        RuleFor(x => x.ActivityDesc).NotEmpty().MaximumLength(50);
        RuleFor(x => x.WorkTimeInd).NotEmpty().MaximumLength(1);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
    }
}

public sealed class UpdateSchedActivityTypeRequestValidator : AbstractValidator<UpdateSchedActivityTypeRequest>
{
    public UpdateSchedActivityTypeRequestValidator()
    {
        RuleFor(x => x.ActivityDesc).NotEmpty().MaximumLength(50);
        RuleFor(x => x.WorkTimeInd).NotEmpty().MaximumLength(1);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
        RuleFor(x => x.RowVersion).NotNull();
    }
}
