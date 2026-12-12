using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Setup.ReferenceCodes.Contracts;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.ReferenceCodes.Validators;

public sealed class CreateSeverityLevelRequestValidator : AbstractValidator<CreateSeverityLevelRequest>
{
    public CreateSeverityLevelRequestValidator()
    {
        RuleFor(x => x.SeverityLevelId).NotNull();
        RuleFor(x => x.ResponseMinutes).NotNull();
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
        RuleFor(x => x.SeverityLevelDesc).NotEmpty().MaximumLength(35);
        RuleFor(x => x.SendResponseAlert).MaximumLength(1);
        RuleFor(x => x.SendResolveAlert).MaximumLength(1);
    }
}

public sealed class UpdateSeverityLevelRequestValidator : AbstractValidator<UpdateSeverityLevelRequest>
{
    public UpdateSeverityLevelRequestValidator()
    {
        RuleFor(x => x.ResponseMinutes).NotNull();
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
        RuleFor(x => x.SeverityLevelDesc).NotEmpty().MaximumLength(35);
        RuleFor(x => x.SendResponseAlert).MaximumLength(1);
        RuleFor(x => x.SendResolveAlert).MaximumLength(1);
        RuleFor(x => x.RowVersion).NotNull();
    }
}
