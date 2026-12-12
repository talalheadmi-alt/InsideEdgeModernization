using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Setup.Telecom.Contracts;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Telecom.Validators;

public sealed class CreateCircuitSignalingTypeRequestValidator : AbstractValidator<CreateCircuitSignalingTypeRequest>
{
    public CreateCircuitSignalingTypeRequestValidator()
    {
        RuleFor(x => x.SignalingTypeCd).NotEmpty().MaximumLength(1);
        RuleFor(x => x.SignalingTypeDesc).NotEmpty().MaximumLength(35);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
    }
}

public sealed class UpdateCircuitSignalingTypeRequestValidator : AbstractValidator<UpdateCircuitSignalingTypeRequest>
{
    public UpdateCircuitSignalingTypeRequestValidator()
    {
        RuleFor(x => x.SignalingTypeDesc).NotEmpty().MaximumLength(35);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
        RuleFor(x => x.RowVersion).NotNull();
    }
}
