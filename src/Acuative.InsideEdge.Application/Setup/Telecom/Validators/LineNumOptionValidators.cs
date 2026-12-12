using Acuative.InsideEdge.Application.Setup.Telecom.Contracts;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Telecom.Validators;

public sealed class CreateLineNumOptionRequestValidator : AbstractValidator<CreateLineNumOptionRequest>
{
    public CreateLineNumOptionRequestValidator()
    {
        RuleFor(x => x.LineNumOptionCd).NotEmpty().MaximumLength(2);
        RuleFor(x => x.LineNumOptionDesc).NotEmpty().MaximumLength(20);
    }
}

public sealed class UpdateLineNumOptionRequestValidator : AbstractValidator<UpdateLineNumOptionRequest>
{
    public UpdateLineNumOptionRequestValidator()
    {
        RuleFor(x => x.LineNumOptionDesc).NotEmpty().MaximumLength(20);
        RuleFor(x => x.RowVersion).NotNull();
    }
}
