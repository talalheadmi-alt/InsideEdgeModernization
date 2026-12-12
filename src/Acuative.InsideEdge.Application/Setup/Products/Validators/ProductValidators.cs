using Acuative.InsideEdge.Application.Common.Resources;
using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Setup.Products.Contracts;
using Acuative.InsideEdge.Application.Setup.Products.Services;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Products.Validators;

/// <summary>
/// The field rules of a new product (legacy btnSave_Click for a new product): Product ID, Manufacturer, Product Desc,
/// Manufacturer List Price, Stocking Code, Inventory Tracking and Tax Code are required; Product ID and Product Desc
/// need two characters; the list price is not negative and has at most 7 digits before the decimal point. The
/// Maintenance Tax Code is not checked for a new product (it starts with the SM020200 tax code). The dropdown values
/// need the database and are checked in ProductService. Requests are normalised before they are validated.
/// </summary>
public sealed class CreateProductRequestValidator : AbstractValidator<CreateProductRequest>
{
    public CreateProductRequestValidator()
    {
        RuleFor(x => x.ProductId).NotEmpty().WithName("Product ID")
            .MaximumLength(ProductText.ProductIdMaxLength)
            .Must(id => id!.Length >= ProductText.NewProductMinLength).WithMessage(_ => ErrorMessages.ProductIdTooShort)
            .Must(id => id!.IndexOfAny(ProductText.ProductIdForbiddenCharacters.ToCharArray()) < 0).WithMessage(_ => ErrorMessages.ProductIdInvalidCharacters);
        RuleFor(x => x.ManufId).NotNull().WithName("Manufacturer")
            .GreaterThan(0).WithMessage(_ => ErrorMessages.ProductManufacturerNotActive);
        RuleFor(x => x.ProductDesc).NotEmpty().WithName("Product Desc")
            .Must(desc => desc!.Length >= ProductText.NewProductMinLength).WithMessage(_ => ErrorMessages.ProductDescTooShort);
        ProductFieldRules.Apply(this, maintenanceTaxRequired: false);
    }
}

/// <summary>The field rules of a product change (legacy btnSave_Click for an existing product): the Maintenance Tax Code is required too.</summary>
public sealed class UpdateProductRequestValidator : AbstractValidator<UpdateProductRequest>
{
    public UpdateProductRequestValidator()
    {
        RuleFor(x => x.ProductDesc).NotEmpty().WithName("Product Desc");
        ProductFieldRules.Apply(this, maintenanceTaxRequired: true);
        RuleFor(x => x.RowVersion).NotNull().WithMessage(_ => ErrorMessages.RecordRowVersionRequired);
    }
}

internal static class ProductFieldRules
{
    public static void Apply<T>(AbstractValidator<T> validator, bool maintenanceTaxRequired) where T : IProductRequest
    {
        validator.RuleFor(x => x.ProductDesc)
            .MaximumLength(ProductText.ProductDescMaxLength)
            .Must(NoAngleBrackets).WithMessage(_ => ErrorMessages.AngleBracketsNotAllowed);
        validator.RuleFor(x => x.MfgListPrice).NotNull().WithName("Manufacturer List Price")
            .GreaterThanOrEqualTo(0).WithMessage(_ => ErrorMessages.ProductListPriceNegative)
            .DecimalPrecision(9, 2);
        validator.RuleFor(x => x.StockingCd).NotEmpty().WithName("Stocking Code").MaximumLength(ProductText.CodeMaxLength);
        validator.RuleFor(x => x.ProdInvTypeCd).NotEmpty().WithName("Inventory Tracking").MaximumLength(ProductText.CodeMaxLength);
        validator.RuleFor(x => x.TaxCdType).NotEmpty().WithName("Tax Code").MaximumLength(ProductText.TaxCodeMaxLength);
        if (maintenanceTaxRequired)
        {
            validator.RuleFor(x => x.MaintTaxCdType).NotEmpty().WithName("Maintenance Tax Code").MaximumLength(ProductText.TaxCodeMaxLength);
        }
        else
        {
            validator.RuleFor(x => x.MaintTaxCdType).MaximumLength(ProductText.TaxCodeMaxLength);
        }

        validator.RuleFor(x => x.ProdClassCd).MaximumLength(ProductText.CodeMaxLength);
        validator.RuleFor(x => x.Comments)
            .MaximumLength(ProductText.CommentsMaxLength)
            .Must(NoAngleBrackets).WithMessage(_ => ErrorMessages.AngleBracketsNotAllowed);
        validator.RuleFor(x => x.ActiveInd).YesNoFlag();
        validator.RuleFor(x => x.SerialInd).YesNoFlag();
        validator.RuleFor(x => x.CountableInd).YesNoFlag();
        validator.RuleFor(x => x.BundledProdInd).YesNoFlag();
        validator.RuleFor(x => x.Prod360ConsumableInd).YesNoFlag();
    }

    private static bool NoAngleBrackets(string? value) => value is null || value.IndexOfAny(ProductText.AngleBrackets.ToCharArray()) < 0;
}
