using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Setup.Scheduling.Contracts;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Scheduling.Validators;

public sealed class CreateConfirmedApptmtRequestValidator : AbstractValidator<CreateConfirmedApptmtRequest>
{
    public CreateConfirmedApptmtRequestValidator()
    {
        RuleFor(x => x.ConfirmedApptmtInd).NotEmpty().MaximumLength(1);
        RuleFor(x => x.ConfirmedApptmtDesc).NotEmpty().MaximumLength(35);
        RuleFor(x => x.DueTime).MaximumLength(8);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
    }
}

public sealed class UpdateConfirmedApptmtRequestValidator : AbstractValidator<UpdateConfirmedApptmtRequest>
{
    public UpdateConfirmedApptmtRequestValidator()
    {
        RuleFor(x => x.ConfirmedApptmtDesc).NotEmpty().MaximumLength(35);
        RuleFor(x => x.DueTime).MaximumLength(8);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
        RuleFor(x => x.RowVersion).NotNull();
    }
}
