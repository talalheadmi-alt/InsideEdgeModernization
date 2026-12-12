using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Setup.Products.Contracts;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Products.Validators;

public sealed class CreateStockingStatusRequestValidator : AbstractValidator<CreateStockingStatusRequest>
{
    public CreateStockingStatusRequestValidator()
    {
        RuleFor(x => x.StockingCd).NotEmpty().MaximumLength(3);
        RuleFor(x => x.StockingDesc).NotEmpty().MaximumLength(35);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
    }
}

public sealed class UpdateStockingStatusRequestValidator : AbstractValidator<UpdateStockingStatusRequest>
{
    public UpdateStockingStatusRequestValidator()
    {
        RuleFor(x => x.StockingDesc).NotEmpty().MaximumLength(35);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
        RuleFor(x => x.RowVersion).NotNull();
    }
}
