using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Setup.Shipping.Contracts;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Shipping.Validators;

public sealed class CreatePackageRequestValidator : AbstractValidator<CreatePackageRequest>
{
    public CreatePackageRequestValidator()
    {
        RuleFor(x => x.PackageCd).NotEmpty().MaximumLength(18);
        RuleFor(x => x.PackageDesc).MaximumLength(35);
        RuleFor(x => x.MfgListPrice).NotNull().DecimalPrecision(13, 2);
        RuleFor(x => x.SalePrice).NotNull().DecimalPrecision(13, 2);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
        RuleFor(x => x.Comments).MaximumLength(255);
    }
}

public sealed class UpdatePackageRequestValidator : AbstractValidator<UpdatePackageRequest>
{
    public UpdatePackageRequestValidator()
    {
        RuleFor(x => x.PackageDesc).MaximumLength(35);
        RuleFor(x => x.MfgListPrice).NotNull().DecimalPrecision(13, 2);
        RuleFor(x => x.SalePrice).NotNull().DecimalPrecision(13, 2);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
        RuleFor(x => x.Comments).MaximumLength(255);
        RuleFor(x => x.RowVersion).NotNull();
    }
}
