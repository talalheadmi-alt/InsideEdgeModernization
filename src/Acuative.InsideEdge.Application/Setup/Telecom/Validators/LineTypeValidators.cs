using Acuative.InsideEdge.Application.Setup.Telecom.Contracts;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Telecom.Validators;

public sealed class CreateLineTypeRequestValidator : AbstractValidator<CreateLineTypeRequest>
{
    public CreateLineTypeRequestValidator()
    {
        RuleFor(x => x.LineTypeCd).NotEmpty().MaximumLength(10);
        RuleFor(x => x.LineTypeDesc).NotEmpty().MaximumLength(30);
    }
}

public sealed class UpdateLineTypeRequestValidator : AbstractValidator<UpdateLineTypeRequest>
{
    public UpdateLineTypeRequestValidator()
    {
        RuleFor(x => x.LineTypeDesc).NotEmpty().MaximumLength(30);
        RuleFor(x => x.RowVersion).NotNull();
    }
}
