using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Setup.Telecom.Contracts;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Telecom.Validators;

public sealed class CreateCircuitInterfaceTypeRequestValidator : AbstractValidator<CreateCircuitInterfaceTypeRequest>
{
    public CreateCircuitInterfaceTypeRequestValidator()
    {
        RuleFor(x => x.ConnectorTypeCd).NotEmpty().MaximumLength(8);
        RuleFor(x => x.InterfaceTypeCd).NotEmpty().MaximumLength(1);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
    }
}

public sealed class UpdateCircuitInterfaceTypeRequestValidator : AbstractValidator<UpdateCircuitInterfaceTypeRequest>
{
    public UpdateCircuitInterfaceTypeRequestValidator()
    {
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
        RuleFor(x => x.RowVersion).NotNull();
    }
}
