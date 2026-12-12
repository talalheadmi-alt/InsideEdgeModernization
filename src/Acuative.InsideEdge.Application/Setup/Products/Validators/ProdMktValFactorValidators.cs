using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Setup.Products.Contracts;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Products.Validators;

public sealed class CreateProdMktValFactorRequestValidator : AbstractValidator<CreateProdMktValFactorRequest>
{
    public CreateProdMktValFactorRequestValidator()
    {
        RuleFor(x => x.TermYear).NotNull();
        RuleFor(x => x.Rate).NotNull().DecimalPrecision(11, 4);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
    }
}

public sealed class UpdateProdMktValFactorRequestValidator : AbstractValidator<UpdateProdMktValFactorRequest>
{
    public UpdateProdMktValFactorRequestValidator()
    {
        RuleFor(x => x.Rate).NotNull().DecimalPrecision(11, 4);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
        RuleFor(x => x.RowVersion).NotNull();
    }
}
