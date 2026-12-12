using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Setup.Products.Contracts;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Products.Validators;

public sealed class CreateProdTypeRequestValidator : AbstractValidator<CreateProdTypeRequest>
{
    public CreateProdTypeRequestValidator()
    {
        RuleFor(x => x.ProdTypeCd).NotEmpty().MaximumLength(2);
        RuleFor(x => x.ClientOwnedInd).NotEmpty().MaximumLength(1);
        RuleFor(x => x.ProdTypeDesc).NotEmpty().MaximumLength(35);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
        RuleFor(x => x.EmpOrderInd).NotEmpty().MaximumLength(1);
        RuleFor(x => x.VndrOrderInd).NotEmpty().MaximumLength(1);
        RuleFor(x => x.ClientOrderInd).NotEmpty().MaximumLength(1);
        RuleFor(x => x.MaintResponseInd).MaximumLength(1);
    }
}

public sealed class UpdateProdTypeRequestValidator : AbstractValidator<UpdateProdTypeRequest>
{
    public UpdateProdTypeRequestValidator()
    {
        RuleFor(x => x.ProdTypeDesc).NotEmpty().MaximumLength(35);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
        RuleFor(x => x.EmpOrderInd).NotEmpty().MaximumLength(1);
        RuleFor(x => x.VndrOrderInd).NotEmpty().MaximumLength(1);
        RuleFor(x => x.ClientOrderInd).NotEmpty().MaximumLength(1);
        RuleFor(x => x.MaintResponseInd).MaximumLength(1);
        RuleFor(x => x.RowVersion).NotNull();
    }
}
