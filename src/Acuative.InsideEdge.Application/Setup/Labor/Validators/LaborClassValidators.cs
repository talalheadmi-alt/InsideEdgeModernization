using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Setup.Labor.Contracts;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Labor.Validators;

public sealed class CreateLaborClassRequestValidator : AbstractValidator<CreateLaborClassRequest>
{
    public CreateLaborClassRequestValidator()
    {
        RuleFor(x => x.LaborClassCd).NotEmpty().MaximumLength(3);
        RuleFor(x => x.LaborClassDesc).NotEmpty().MaximumLength(35);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
    }
}

public sealed class UpdateLaborClassRequestValidator : AbstractValidator<UpdateLaborClassRequest>
{
    public UpdateLaborClassRequestValidator()
    {
        RuleFor(x => x.LaborClassDesc).NotEmpty().MaximumLength(35);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
        RuleFor(x => x.RowVersion).NotNull();
    }
}
