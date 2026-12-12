using Acuative.InsideEdge.Application.Setup.Products.Contracts;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Products.Validators;

public sealed class CreateProdInvTypeRequestValidator : AbstractValidator<CreateProdInvTypeRequest>
{
    public CreateProdInvTypeRequestValidator()
    {
        RuleFor(x => x.ProdInvTypeCd).NotEmpty().MaximumLength(3);
        RuleFor(x => x.ProdInvTypeDesc).NotEmpty().MaximumLength(35);
    }
}

public sealed class UpdateProdInvTypeRequestValidator : AbstractValidator<UpdateProdInvTypeRequest>
{
    public UpdateProdInvTypeRequestValidator()
    {
        RuleFor(x => x.ProdInvTypeDesc).NotEmpty().MaximumLength(35);
        RuleFor(x => x.RowVersion).NotNull();
    }
}
