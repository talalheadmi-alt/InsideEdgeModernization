using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Setup.Products.Contracts;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Products.Validators;

public sealed class CreateProdClassRequestValidator : AbstractValidator<CreateProdClassRequest>
{
    public CreateProdClassRequestValidator()
    {
        RuleFor(x => x.ProdClassCd).NotEmpty().MaximumLength(3);
        RuleFor(x => x.ProdSkillLevel).NotNull();
        RuleFor(x => x.ProdClassDesc).NotEmpty().MaximumLength(35);
        RuleFor(x => x.CiTypeDesc).MaximumLength(50);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
    }
}

public sealed class UpdateProdClassRequestValidator : AbstractValidator<UpdateProdClassRequest>
{
    public UpdateProdClassRequestValidator()
    {
        RuleFor(x => x.ProdSkillLevel).NotNull();
        RuleFor(x => x.ProdClassDesc).NotEmpty().MaximumLength(35);
        RuleFor(x => x.CiTypeDesc).MaximumLength(50);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
        RuleFor(x => x.RowVersion).NotNull();
    }
}
