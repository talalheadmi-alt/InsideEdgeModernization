using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Setup.Inventory.Contracts;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Inventory.Validators;

public sealed class CreateWhseBinRequestValidator : AbstractValidator<CreateWhseBinRequest>
{
    public CreateWhseBinRequestValidator()
    {
        RuleFor(x => x.WhseId).NotNull();
        RuleFor(x => x.Rack).NotEmpty().MaximumLength(1);
        RuleFor(x => x.Upright).NotNull();
        RuleFor(x => x.Shelf).NotEmpty().MaximumLength(1);
        RuleFor(x => x.Comments).MaximumLength(255);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
    }
}

public sealed class UpdateWhseBinRequestValidator : AbstractValidator<UpdateWhseBinRequest>
{
    public UpdateWhseBinRequestValidator()
    {
        RuleFor(x => x.Comments).MaximumLength(255);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
        RuleFor(x => x.RowVersion).NotNull();
    }
}
