using Acuative.InsideEdge.Application;
using Acuative.InsideEdge.Application.Common.Exceptions;
using Acuative.InsideEdge.Application.Common.Resources;
using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Setup.Products.Contracts;
using Acuative.InsideEdge.Application.Setup.Products.Services;
using Acuative.InsideEdge.Application.Setup.Products.Validators;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.UnitTests.Application;

/// <summary>The legacy rules of the Products screen (ProductMaintainance.cs, usp_i_u_product and the delete checks).</summary>
public sealed class ProductServiceTests
{
    private readonly FakeProductDb _db = new();
    private readonly FakeOperationPermissions _permissions = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly ProductService _service;

    public ProductServiceTests()
    {
        DependencyInjection.ConfigureValidation();
        _service = new ProductService(
            _unitOfWork, _db, _db, new CreateProductRequestValidator(), new UpdateProductRequestValidator(), _permissions, new FakeCurrentUser(42));
    }

    private static CreateProductRequest Valid() => new()
    {
        ProductId = " cable-20m ",
        ManufId = 141,
        ProductDesc = " cable assy 20 meter ",
        MfgListPrice = 45.5m,
        StockingCd = "inv",
        ProdInvTypeCd = "inv",
        TaxCdType = "hardware",
        MaintTaxCdType = "mtc-agreements",
        ProdClassCd = "con",
        Comments = "  keep dry  ",
    };

    private static UpdateProductRequest Change(ProductDto product) => new()
    {
        ProductDesc = product.ProductDesc,
        MfgListPrice = product.MfgListPrice,
        StockingCd = product.StockingCd,
        ProdInvTypeCd = product.ProdInvTypeCd,
        TaxCdType = product.TaxCdType,
        MaintTaxCdType = product.MaintTaxCdType,
        ProdClassCd = product.ProdClassCd,
        RowVersion = FakeProductDb.Version,
    };

    private static string[] Errors<T>(Result<T> result, string field)
    {
        Assert.True(result.IsFailure, "Expected a validation failure.");
        Assert.Equal("validation.failed", result.Error.Code);
        return result.Error.ValidationErrors!.GetValueOrDefault(field) ?? [];
    }

    private void AllowSerialIndicator() =>
        _permissions.Operations[(LegacyMenus.Product, LegacyMenus.ProductSerialIndicatorOperation)] = PermissionLevel.Update;

    [Fact]
    public async Task Required_fields_of_a_new_product_have_the_legacy_captions()
    {
        var result = await _service.CreateAsync(new CreateProductRequest { ProductDesc = " " });

        Assert.Equal(["Product ID is required."], Errors(result, nameof(CreateProductRequest.ProductId)));
        Assert.Equal(["Manufacturer is required."], Errors(result, nameof(CreateProductRequest.ManufId)));
        Assert.Equal(["Product Desc is required."], Errors(result, nameof(CreateProductRequest.ProductDesc)));
        Assert.Equal(["Manufacturer List Price is required."], Errors(result, nameof(CreateProductRequest.MfgListPrice)));
        Assert.Equal(["Stocking Code is required."], Errors(result, nameof(CreateProductRequest.StockingCd)));
        Assert.Equal(["Inventory Tracking is required."], Errors(result, nameof(CreateProductRequest.ProdInvTypeCd)));
        Assert.Equal(["Tax Code is required."], Errors(result, nameof(CreateProductRequest.TaxCdType)));
        Assert.Empty(Errors(result, nameof(CreateProductRequest.MaintTaxCdType)));
        Assert.Empty(_db.Saves);
    }

    [Fact]
    public async Task A_new_product_needs_two_characters_and_no_characters_the_legacy_boxes_remove()
    {
        var shortValues = Valid();
        shortValues.ProductId = "a";
        shortValues.ProductDesc = "b";
        var tooShort = await _service.CreateAsync(shortValues);

        Assert.Equal([ErrorMessages.ProductIdTooShort], Errors(tooShort, nameof(CreateProductRequest.ProductId)));
        Assert.Equal([ErrorMessages.ProductDescTooShort], Errors(tooShort, nameof(CreateProductRequest.ProductDesc)));

        var characters = Valid();
        characters.ProductId = "AB&C";
        characters.ProductDesc = "CABLE <10M>";
        characters.Comments = "a > b";
        var rejected = await _service.CreateAsync(characters);

        Assert.Equal([ErrorMessages.ProductIdInvalidCharacters], Errors(rejected, nameof(CreateProductRequest.ProductId)));
        Assert.Equal([ErrorMessages.AngleBracketsNotAllowed], Errors(rejected, nameof(CreateProductRequest.ProductDesc)));
        Assert.Equal([ErrorMessages.AngleBracketsNotAllowed], Errors(rejected, nameof(CreateProductRequest.Comments)));
    }

    [Theory]
    [InlineData("-0.01", "ProductListPriceNegative")]
    [InlineData("12345678", "DecimalPrecision")]
    [InlineData("1.234", "DecimalPrecision")]
    public async Task The_list_price_is_not_negative_and_has_seven_digits_and_two_decimals(string price, string rule)
    {
        var request = Valid();
        request.MfgListPrice = decimal.Parse(price, System.Globalization.CultureInfo.InvariantCulture);

        var errors = Errors(await _service.CreateAsync(request), nameof(CreateProductRequest.MfgListPrice));

        Assert.Equal(
            rule == "ProductListPriceNegative" ? ErrorMessages.ProductListPriceNegative : "Use at most 7 digits before and 2 after the decimal point.",
            Assert.Single(errors));
    }

    [Fact]
    public async Task A_new_product_is_saved_with_the_defaults_of_the_legacy_New_button()
    {
        var result = await _service.CreateAsync(Valid());

        Assert.True(result.IsSuccess);
        var (values, isNew, rowVersion, userId) = Assert.Single(_db.Saves);
        Assert.True(isNew);
        Assert.Null(rowVersion);
        Assert.Equal(42, userId);
        Assert.Equal("CABLE-20M", values.ProductId);
        Assert.Equal(141, values.ManufId);
        Assert.Equal("CABLE ASSY 20 METER", values.ProductDesc);
        Assert.Equal(("INV", "INV", "CON"), (values.StockingCd, values.ProdInvTypeCd, values.ProdClassCd));
        Assert.Equal(("HARDWARE", "MTC-AGREEMENTS"), (values.TaxCdType, values.MaintTaxCdType));
        Assert.Equal("keep dry", values.Comments);
        Assert.Equal(("Y", "Y", "N", "N", "Y"), (values.ActiveInd, values.SerialInd, values.CountableInd, values.BundledProdInd, values.Prod360ConsumableInd));
        Assert.Equal((0m, 0m), (values.LastCost, values.CommissionBaseAmt));
        Assert.Equal("CABLE-20M", result.Value.ProductId);
    }

    [Fact]
    public async Task Empty_comments_and_class_are_saved_as_null()
    {
        var request = Valid();
        request.Comments = "   ";
        request.ProdClassCd = " ";
        request.MaintTaxCdType = null;

        Assert.True((await _service.CreateAsync(request)).IsSuccess);

        var values = Assert.Single(_db.Saves).Values;
        Assert.Null(values.Comments);
        Assert.Null(values.ProdClassCd);
        Assert.Null(values.MaintTaxCdType);
    }

    [Fact]
    public async Task The_dropdown_values_must_exist_and_be_active()
    {
        var request = Valid();
        request.ManufId = 999;
        request.StockingCd = "SP";
        request.ProdInvTypeCd = "ZZZ";
        request.ProdClassCd = "XX";
        request.TaxCdType = "TRAINING";
        request.MaintTaxCdType = "COMMUNICATION";

        var result = await _service.CreateAsync(request);

        Assert.Equal([ErrorMessages.ProductManufacturerNotActive], Errors(result, nameof(CreateProductRequest.ManufId)));
        Assert.Equal([ErrorMessages.ProductStockingCodeNotActive], Errors(result, nameof(CreateProductRequest.StockingCd)));
        Assert.Equal([ErrorMessages.ProductInventoryTypeNotFound], Errors(result, nameof(CreateProductRequest.ProdInvTypeCd)));
        Assert.Equal([ErrorMessages.ProductClassNotFound], Errors(result, nameof(CreateProductRequest.ProdClassCd)));
        Assert.Equal([ErrorMessages.ProductTaxCodeNotActive], Errors(result, nameof(CreateProductRequest.TaxCdType)));
        Assert.Equal([ErrorMessages.ProductMaintenanceTaxCodeNotActive], Errors(result, nameof(CreateProductRequest.MaintTaxCdType)));
        Assert.Empty(_db.Saves);
    }

    [Fact]
    public async Task A_product_that_exists_for_the_manufacturer_is_a_duplicate()
    {
        _db.Add("CABLE-20M", 141);

        var existing = await _service.CreateAsync(Valid());
        Assert.Equal("record.duplicate", existing.Error.Code);
        Assert.Empty(_db.Saves);

        _db.Products.Clear();
        _db.SaveMessage = 2;
        Assert.Equal("record.duplicate", (await _service.CreateAsync(Valid())).Error.Code);
    }

    [Fact]
    public async Task Serial_ind_of_a_new_product_changes_only_with_the_field_permission()
    {
        var request = Valid();
        request.SerialInd = "N";

        Assert.Equal([ErrorMessages.ProductSerialIndicatorNoPermission], Errors(await _service.CreateAsync(request), nameof(CreateProductRequest.SerialInd)));

        AllowSerialIndicator();
        Assert.True((await _service.CreateAsync(request)).IsSuccess);
        Assert.Equal("N", Assert.Single(_db.Saves).Values.SerialInd);
    }

    [Fact]
    public async Task Serial_ind_of_a_product_in_use_cannot_change()
    {
        var product = _db.Add();
        _db.InUse.Add((product.ProductId, product.ManufId));
        var change = Change(product);
        change.SerialInd = "Y";

        Assert.Equal([ErrorMessages.ProductSerialIndicatorNoPermission], Errors(await _service.UpdateAsync(product.ProductKey, change), nameof(UpdateProductRequest.SerialInd)));

        AllowSerialIndicator();
        Assert.Equal([ErrorMessages.ProductSerialIndicatorInUse], Errors(await _service.UpdateAsync(product.ProductKey, change), nameof(UpdateProductRequest.SerialInd)));

        change.SerialInd = "N";
        Assert.True((await _service.UpdateAsync(product.ProductKey, change)).IsSuccess);
        _db.InUse.Clear();
        change.SerialInd = "Y";
        Assert.True((await _service.UpdateAsync(product.ProductKey, change)).IsSuccess);
        Assert.Equal("Y", _db.Saves[^1].Values.SerialInd);
    }

    [Fact]
    public async Task A_changed_product_needs_the_maintenance_tax_code_and_its_row_version()
    {
        var product = _db.Add();
        var change = Change(product);
        change.MaintTaxCdType = " ";
        change.RowVersion = null;

        var result = await _service.UpdateAsync(product.ProductKey, change);

        Assert.Equal(["Maintenance Tax Code is required."], Errors(result, nameof(UpdateProductRequest.MaintTaxCdType)));
        Assert.Equal([ErrorMessages.RecordRowVersionRequired], Errors(result, nameof(UpdateProductRequest.RowVersion)));
    }

    [Fact]
    public async Task Bundled_product_stays_checked_while_the_product_has_component_parts()
    {
        var product = _db.Add(change: p => p.BundledProdInd = "Y");
        _db.Components[(product.ProductId, product.ManufId)] = [new ProductComponentDto { ProductId = "PART-1", ManufId = 139, Qty = 2 }];
        var change = Change(product);
        change.BundledProdInd = "N";

        Assert.Equal([ErrorMessages.ProductBundledHasComponents], Errors(await _service.UpdateAsync(product.ProductKey, change), nameof(UpdateProductRequest.BundledProdInd)));

        _db.Components.Clear();
        Assert.True((await _service.UpdateAsync(product.ProductKey, change)).IsSuccess);
        Assert.Equal("N", _db.Saves[^1].Values.BundledProdInd);
    }

    [Fact]
    public async Task Stored_codes_that_are_no_longer_active_are_kept_but_not_chosen()
    {
        var product = _db.Add(change: p =>
        {
            p.StockingCd = "S";
            p.TaxCdType = "TRAINING";
        });

        Assert.True((await _service.UpdateAsync(product.ProductKey, Change(product))).IsSuccess);

        var change = Change(product);
        change.StockingCd = "O";
        change.MaintTaxCdType = "TRAINING";
        var result = await _service.UpdateAsync(product.ProductKey, change);

        Assert.Equal([ErrorMessages.ProductStockingCodeNotActive], Errors(result, nameof(UpdateProductRequest.StockingCd)));
        Assert.Equal([ErrorMessages.ProductMaintenanceTaxCodeNotActive], Errors(result, nameof(UpdateProductRequest.MaintTaxCdType)));
    }

    [Fact]
    public async Task An_update_keeps_the_key_the_last_cost_and_the_flags_left_out()
    {
        var product = _db.Add(change: p =>
        {
            p.ActiveInd = "N";
            p.CountableInd = "Y";
            p.Prod360ConsumableInd = "N";
        });
        var change = Change(product);
        change.ProductDesc = "cable assy 10m black";
        change.MfgListPrice = 31.25m;

        var result = await _service.UpdateAsync(product.ProductKey, change);

        Assert.True(result.IsSuccess);
        var (values, isNew, rowVersion, _) = Assert.Single(_db.Saves);
        Assert.False(isNew);
        Assert.Equal(FakeProductDb.Version, rowVersion);
        Assert.Equal((product.ProductId, product.ManufId), (values.ProductId, values.ManufId));
        Assert.Equal("CABLE ASSY 10M BLACK", values.ProductDesc);
        Assert.Equal(31.25m, values.MfgListPrice);
        Assert.Equal(22.6m, values.LastCost);
        Assert.Equal(("N", "N", "Y", "N", "N"), (values.ActiveInd, values.SerialInd, values.CountableInd, values.BundledProdInd, values.Prod360ConsumableInd));
    }

    [Fact]
    public async Task A_product_changed_by_another_user_is_a_concurrency_conflict()
    {
        var product = _db.Add();
        _db.WriteException = new ConcurrencyConflictException("changed");

        var result = await _service.UpdateAsync(product.ProductKey, Change(product));

        Assert.Equal("record.concurrency_conflict", result.Error.Code);
        Assert.Equal("record.not_found", (await _service.UpdateAsync(9999, Change(product))).Error.Code);
    }

    [Fact]
    public async Task Delete_follows_the_legacy_checks()
    {
        var product = _db.Add(change: p => p.BundledProdInd = "Y");

        Assert.Equal("record.row_version_required", (await _service.DeleteAsync(product.ProductKey, null)).Error.Code);
        Assert.Equal("record.not_found", (await _service.DeleteAsync(9999, FakeProductDb.Version)).Error.Code);

        _db.Components[(product.ProductId, product.ManufId)] = [new ProductComponentDto { ProductId = "PART-1", ManufId = 139, Qty = 1 }];
        var parts = await _service.DeleteAsync(product.ProductKey, FakeProductDb.Version);
        Assert.Equal(("product.has_components", ErrorMessages.ProductDeleteHasComponents), (parts.Error.Code, parts.Error.Message));

        _db.Components.Clear();
        _db.InUse.Add((product.ProductId, product.ManufId));
        var inUse = await _service.DeleteAsync(product.ProductKey, FakeProductDb.Version);
        Assert.Equal(("product.in_use", ErrorMessages.ProductDeleteInUse), (inUse.Error.Code, inUse.Error.Message));
        Assert.Empty(_db.Deletes);

        _db.InUse.Clear();
        Assert.True((await _service.DeleteAsync(product.ProductKey, FakeProductDb.Version)).IsSuccess);
        Assert.Equal((product.ProductId, product.ManufId), (_db.Deletes[0].ProductId, _db.Deletes[0].ManufId));
    }

    [Fact]
    public async Task A_product_used_by_other_records_or_changed_meanwhile_is_not_deleted()
    {
        var product = _db.Add();

        _db.WriteException = new ReferenceConstraintException("FK_PoSeg_Product");
        Assert.Equal("product.in_use", (await _service.DeleteAsync(product.ProductKey, FakeProductDb.Version)).Error.Code);

        _db.WriteException = new ConcurrencyConflictException("changed");
        Assert.Equal("record.concurrency_conflict", (await _service.DeleteAsync(product.ProductKey, FakeProductDb.Version)).Error.Code);
    }

    [Theory]
    [InlineData("productId", "A", "ProductSearchIdTooShort")]
    [InlineData(null, "A", "ProductSearchIdTooShort")]
    [InlineData("productDesc", "AB", "ProductSearchDescTooShort")]
    [InlineData("containedPhrase", "ABCDEFGHIJK", "ProductSearchPhraseTooLong")]
    [InlineData("vendor", "ABC", "ProductSearchModeInvalid")]
    public async Task The_search_follows_the_legacy_lengths_and_modes(string? searchBy, string search, string message)
    {
        var result = await _service.SearchAsync(new ProductSearchRequest { SearchBy = searchBy, Search = search });

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorMessages.ResourceManager.GetString(message, System.Globalization.CultureInfo.CurrentUICulture), result.Error.Message);
        Assert.Empty(_db.Searches);
    }

    [Fact]
    public async Task The_search_rejects_unknown_sorts_and_pages()
    {
        Assert.Equal("query.invalid_sort", (await _service.SearchAsync(new ProductSearchRequest { SortBy = "comments" })).Error.Code);
        Assert.Equal("validation.failed", (await _service.SearchAsync(new ProductSearchRequest { Page = 0 })).Error.Code);
        Assert.Equal("validation.failed", (await _service.SearchAsync(new ProductSearchRequest { PageSize = 501 })).Error.Code);
    }

    [Fact]
    public async Task The_search_pages_on_the_server()
    {
        _db.Add();

        var result = await _service.SearchAsync(new ProductSearchRequest
        {
            Page = 3, PageSize = 25, SearchBy = "PRODUCTDESC", Search = " cable ", SortBy = "MANUFNAME", SortDescending = true, ActiveOnly = true,
        });

        Assert.True(result.IsSuccess);
        Assert.Equal((3, 25, 1234), (result.Value.Page, result.Value.PageSize, result.Value.TotalCount));
        Assert.Equal(new ProductSearchCriteria(ProductSearchModes.ProductDesc, "cable%", "manufName", true, true, 50, 25), Assert.Single(_db.Searches));
    }

    [Fact]
    public void The_search_patterns_escape_like_the_legacy_GetProductId()
    {
        Assert.Equal("AB_C[_][[][%]%", ProductService.LikePattern("AB?C_[%", contains: false));
        Assert.Equal("%TELCO FLEX%", ProductService.LikePattern("TELCO FLEX", contains: true));
        Assert.Equal(
            new ProductSearchCriteria(ProductSearchModes.ProdClassCd, "CON", null, false, false, 0, 50),
            ProductService.BuildCriteria(new ProductSearchRequest { SearchBy = "prodClassCd", Search = " con " }));
        Assert.Equal(
            new ProductSearchCriteria(ProductSearchModes.ContainedPhrase, "%10M%", null, false, false, 0, 50),
            ProductService.BuildCriteria(new ProductSearchRequest { SearchBy = "containedPhrase", Search = "10M" }));
        Assert.Equal(
            new ProductSearchCriteria(null, null, null, false, false, 0, 50),
            ProductService.BuildCriteria(new ProductSearchRequest { SearchBy = "productId", Search = "  " }));
    }

    [Fact]
    public async Task The_options_are_the_legacy_sub_form_permissions()
    {
        _permissions.Operations[(LegacyMenus.Product, LegacyMenus.ProductComponentsOperation)] = PermissionLevel.View;
        _permissions.Operations[(LegacyMenus.Product, LegacyMenus.ProductInternalCommentsOperation)] = PermissionLevel.Update;

        var options = await _service.GetOptionsAsync();

        Assert.Equal(new ProductOptions("View", "Update", "None"), options);
        Assert.Equal(["BundledProduct", "InternalComments", "chkSerialInd"],
            new[] { LegacyMenus.ProductComponentsOperation, LegacyMenus.ProductInternalCommentsOperation, LegacyMenus.ProductSerialIndicatorOperation });
    }

    [Fact]
    public async Task The_history_is_read_for_an_existing_product()
    {
        var product = _db.Add();

        Assert.Single((await _service.GetHistoryAsync(product.ProductKey)).Value);
        Assert.Equal("record.not_found", (await _service.GetHistoryAsync(9999)).Error.Code);
        Assert.Equal("record.not_found", (await _service.GetAsync(9999)).Error.Code);
    }
}
