using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Setup.Products.Contracts;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Products.Validators;

public sealed class CreateUnitCostAdjRequestValidator : AbstractValidator<CreateUnitCostAdjRequest>
{
    public CreateUnitCostAdjRequestValidator()
    {
        RuleFor(x => x.UnitCostAdjCd).NotNull();
        RuleFor(x => x.UnitCostAdjDesc).NotEmpty().MaximumLength(35);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
    }
}

public sealed class UpdateUnitCostAdjRequestValidator : AbstractValidator<UpdateUnitCostAdjRequest>
{
    public UpdateUnitCostAdjRequestValidator()
    {
        RuleFor(x => x.UnitCostAdjDesc).NotEmpty().MaximumLength(35);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
        RuleFor(x => x.RowVersion).NotNull();
    }
}
