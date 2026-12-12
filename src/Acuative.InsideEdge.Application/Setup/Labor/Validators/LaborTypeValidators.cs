using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Setup.Labor.Contracts;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Labor.Validators;

public sealed class CreateLaborTypeRequestValidator : AbstractValidator<CreateLaborTypeRequest>
{
    public CreateLaborTypeRequestValidator()
    {
        RuleFor(x => x.LaborTypeCd).NotEmpty().MaximumLength(3);
        RuleFor(x => x.LaborTypeDesc).NotEmpty().MaximumLength(30);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
    }
}

public sealed class UpdateLaborTypeRequestValidator : AbstractValidator<UpdateLaborTypeRequest>
{
    public UpdateLaborTypeRequestValidator()
    {
        RuleFor(x => x.LaborTypeDesc).NotEmpty().MaximumLength(30);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
        RuleFor(x => x.RowVersion).NotNull();
    }
}
