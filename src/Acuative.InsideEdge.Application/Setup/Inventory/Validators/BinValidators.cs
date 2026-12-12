using Acuative.InsideEdge.Application.Setup.Inventory.Contracts;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Inventory.Validators;

public sealed class CreateBinRequestValidator : AbstractValidator<CreateBinRequest>
{
    public CreateBinRequestValidator()
    {
        RuleFor(x => x.Rack).NotEmpty().MaximumLength(1);
        RuleFor(x => x.Upright).NotNull();
        RuleFor(x => x.Shelf).NotEmpty().MaximumLength(1);
        RuleFor(x => x.Comments).MaximumLength(255);
    }
}

public sealed class UpdateBinRequestValidator : AbstractValidator<UpdateBinRequest>
{
    public UpdateBinRequestValidator()
    {
        RuleFor(x => x.Comments).MaximumLength(255);
        RuleFor(x => x.RowVersion).NotNull();
    }
}
