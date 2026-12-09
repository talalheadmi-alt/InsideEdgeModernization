using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Setup.Contracts;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Validators;

public sealed class CreateClientBusTypeRequestValidator : AbstractValidator<CreateClientBusTypeRequest>
{
    public CreateClientBusTypeRequestValidator()
    {
        RuleFor(x => x.BusTypeCd).NotEmpty().MaximumLength(5);
        RuleFor(x => x.BusTypeDesc).NotEmpty().MaximumLength(50);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
    }
}

public sealed class UpdateClientBusTypeRequestValidator : AbstractValidator<UpdateClientBusTypeRequest>
{
    public UpdateClientBusTypeRequestValidator()
    {
        RuleFor(x => x.BusTypeDesc).NotEmpty().MaximumLength(50);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
        RuleFor(x => x.RowVersion).NotNull();
    }
}
