namespace Acuative.InsideEdge.Application.Setup.Products.Contracts;

/// <summary>Fixed values and limits of the Products screen (legacy Product\ProductMaintainance.cs and its popups).</summary>
public static class ProductText
{
    public const int ProductIdMaxLength = 36;
    public const int ProductDescMaxLength = 80;
    public const int CodeMaxLength = 3;
    public const int TaxCodeMaxLength = 20;
    public const int CommentsMaxLength = 255;
    public const int InternalCommentMaxLength = 500;

    /// <summary>A new product needs at least two characters of Product ID and Product Desc (legacy btnSave_Click).</summary>
    public const int NewProductMinLength = 2;

    public const int SearchIdMinLength = 2;
    public const int SearchDescMinLength = 3;
    public const int SearchPhraseMaxLength = 10;

    /// <summary>The component part search (legacy grid combo: two letters, active products only); at most this many rows.</summary>
    public const int PartSearchMinLength = 2;
    public const int PartSearchLimit = 100;

    /// <summary>The quantity cell of the component grid takes six digits.</summary>
    public const int QuantityMax = 999_999;

    /// <summary>Characters the legacy Product ID text box removes (CommonUtility.ECharType.ProductIdAdd).</summary>
    public const string ProductIdForbiddenCharacters = "\"&'<>";

    /// <summary>Characters the legacy description and comment boxes remove (StandardFields, CommentFields).</summary>
    public const string AngleBrackets = "<>";

    /// <summary>The Maintenance Tax Code a new product starts with: the tax code whose accounting code is SM020200.</summary>
    public const string DefaultMaintenanceAccountingCode = "SM020200";

    public const string Yes = "Y";
    public const string No = "N";

    /// <summary>Memo codes of the Internal Comments popup (STR_GET_MEMOCODE_SQL).</summary>
    public static IReadOnlyList<string> MemoCodes { get; } = ["PROD-PCK", "PROD-STA"];

    /// <summary>Characters the legacy Internal Comments save removes (CommonUtility.RemoveSpecialChar).</summary>
    public const string InternalCommentRemovedCharacters = "'\"%&<>";

    /// <summary>The list columns the API sorts by (camelCase names of <see cref="ProductListItem"/>).</summary>
    public static IReadOnlyList<string> SortFields { get; } =
    [
        "productId", "productDesc", "manufName", "manufShortName", "prodClassCd", "stockingCd", "prodInvTypeCd",
        "serialInd", "countableInd", "bundledProdInd", "activeInd", "mfgListPrice", "lastUpdateDt",
    ];
}

/// <summary>The four search modes of the legacy search control.</summary>
public static class ProductSearchModes
{
    /// <summary>Product ID starting with the text (two characters at least); "?" stands for any one character.</summary>
    public const string ProductId = "productId";

    /// <summary>Product Desc starting with the text (three characters at least).</summary>
    public const string ProductDesc = "productDesc";

    /// <summary>Products of one product class code.</summary>
    public const string ProdClassCd = "prodClassCd";

    /// <summary>Product ID or Product Desc containing the text (ten characters at most).</summary>
    public const string ContainedPhrase = "containedPhrase";

    public static IReadOnlyList<string> All { get; } = [ProductId, ProductDesc, ProdClassCd, ContainedPhrase];
}

/// <summary>A page of the product list: the search mode and text, sort and paging, and the Active filter.</summary>
public sealed record ProductSearchRequest
{
    public int Page { get; init; } = 1;

    public int PageSize { get; init; } = 50;

    public string? SearchBy { get; init; }

    public string? Search { get; init; }

    public string? SortBy { get; init; }

    public bool SortDescending { get; init; }

    public bool ActiveOnly { get; init; }
}

/// <summary>
/// Validated search the queries run. <see cref="Mode"/> is one of <see cref="ProductSearchModes"/> (null: no text);
/// <see cref="Value"/> is the LIKE pattern of the Product ID, Product Desc and Contained Phrase modes, or the class code.
/// </summary>
public sealed record ProductSearchCriteria(string? Mode, string? Value, string? SortBy, bool SortDescending, bool ActiveOnly, int Skip, int Take);

public sealed record ProductSearchResult(IReadOnlyList<ProductListItem> Items, int TotalCount);

/// <summary>A row of the product list (one row per product and manufacturer).</summary>
public sealed class ProductListItem
{
    /// <summary>idty_product_id: the product's identity, used in the URLs.</summary>
    public int ProductKey { get; set; }

    public string ProductId { get; set; } = string.Empty;

    public int ManufId { get; set; }

    public string ProductDesc { get; set; } = string.Empty;

    public string? ManufName { get; set; }

    public string? ManufShortName { get; set; }

    public string? ProdClassCd { get; set; }

    public string? StockingCd { get; set; }

    public string ProdInvTypeCd { get; set; } = string.Empty;

    public string SerialInd { get; set; } = string.Empty;

    public string? CountableInd { get; set; }

    public string BundledProdInd { get; set; } = string.Empty;

    public string ActiveInd { get; set; } = string.Empty;

    public decimal MfgListPrice { get; set; }

    public DateTime LastUpdateDt { get; set; }
}

/// <summary>One product (dbo.product) with the display values of the form.</summary>
public sealed class ProductDto
{
    /// <summary>idty_product_id: the product's identity, used in the URLs.</summary>
    public int ProductKey { get; set; }

    public string ProductId { get; set; } = string.Empty;

    public int ManufId { get; set; }

    public string ProductDesc { get; set; } = string.Empty;

    public string ProdInvTypeCd { get; set; } = string.Empty;

    public string? StockingCd { get; set; }

    public string? ProdClassCd { get; set; }

    public string SerialInd { get; set; } = string.Empty;

    public decimal MfgListPrice { get; set; }

    /// <summary>Read-only on the screen (set by receiving).</summary>
    public decimal LastCost { get; set; }

    /// <summary>Hidden on the legacy screen; kept as stored.</summary>
    public decimal CommissionBaseAmt { get; set; }

    /// <summary>Unchecked when the stored value is empty (legacy screen).</summary>
    public string CountableInd { get; set; } = ProductText.No;

    public string ActiveInd { get; set; } = string.Empty;

    public string? Comments { get; set; }

    public string BundledProdInd { get; set; } = string.Empty;

    public string? TaxCdType { get; set; }

    public string? MaintTaxCdType { get; set; }

    /// <summary>"ARS Consumable Ind"; unchecked when the stored value is empty (legacy ISNULL(prod_360_consumable_ind, 'N')).</summary>
    public string Prod360ConsumableInd { get; set; } = ProductText.No;

    public int EnteredBy { get; set; }

    public DateTime EnteredDt { get; set; }

    public int LastUpdateUserId { get; set; }

    public DateTime LastUpdateDt { get; set; }

    public byte[] RowVersion { get; set; } = [];

    public string? ManufName { get; set; }

    public string? ManufShortName { get; set; }

    public string? ProdClassDesc { get; set; }

    public string? StockingDesc { get; set; }

    public string? ProdInvTypeDesc { get; set; }

    /// <summary>"{emp_id} - {Last}, {First}" of <see cref="EnteredBy"/>.</summary>
    public string? EnteredByName { get; set; }

    /// <summary>"{emp_id} - {Last}, {First}" of <see cref="LastUpdateUserId"/>.</summary>
    public string? LastUpdateUserName { get; set; }

    /// <summary>The product has component parts (bundled_prod rows): Bundled Product cannot be cleared and it cannot be deleted.</summary>
    public bool HasComponents { get; set; }
}

/// <summary>The fields create and update of a product share.</summary>
public interface IProductRequest
{
    string? ProductDesc { get; set; }

    string? ProdClassCd { get; set; }

    decimal? MfgListPrice { get; set; }

    string? StockingCd { get; set; }

    string? TaxCdType { get; set; }

    string? MaintTaxCdType { get; set; }

    string? ProdInvTypeCd { get; set; }

    string? Comments { get; set; }

    string? ActiveInd { get; set; }

    string? SerialInd { get; set; }

    string? CountableInd { get; set; }

    string? BundledProdInd { get; set; }

    string? Prod360ConsumableInd { get; set; }
}

/// <summary>
/// New product. Text is trimmed and upper-cased like the legacy text boxes. Flags left out start like the legacy New
/// button: Active, Serial Ind and ARS Consumable Ind checked, Countable Ind and Bundled Product unchecked.
/// </summary>
public sealed class CreateProductRequest : IProductRequest
{
    public string? ProductId { get; set; }

    public int? ManufId { get; set; }

    public string? ProductDesc { get; set; }

    public string? ProdClassCd { get; set; }

    public decimal? MfgListPrice { get; set; }

    public string? StockingCd { get; set; }

    public string? TaxCdType { get; set; }

    public string? MaintTaxCdType { get; set; }

    public string? ProdInvTypeCd { get; set; }

    public string? Comments { get; set; }

    public string? ActiveInd { get; set; }

    public string? SerialInd { get; set; }

    public string? CountableInd { get; set; }

    public string? BundledProdInd { get; set; }

    public string? Prod360ConsumableInd { get; set; }
}

/// <summary>Changes to a product (the Product ID and manufacturer are its key and do not change). Send the rowVersion you read.</summary>
public sealed class UpdateProductRequest : IProductRequest
{
    public string? ProductDesc { get; set; }

    public string? ProdClassCd { get; set; }

    public decimal? MfgListPrice { get; set; }

    public string? StockingCd { get; set; }

    public string? TaxCdType { get; set; }

    public string? MaintTaxCdType { get; set; }

    public string? ProdInvTypeCd { get; set; }

    public string? Comments { get; set; }

    /// <summary>Flags left out keep their stored value.</summary>
    public string? ActiveInd { get; set; }

    public string? SerialInd { get; set; }

    public string? CountableInd { get; set; }

    public string? BundledProdInd { get; set; }

    public string? Prod360ConsumableInd { get; set; }

    public byte[]? RowVersion { get; set; }
}

/// <summary>Validated values of a product save (the parameters of usp_i_u_product).</summary>
public sealed record ProductSaveValues(
    string ProductId,
    int ManufId,
    string ProductDesc,
    string ProdInvTypeCd,
    string StockingCd,
    string? ProdClassCd,
    string SerialInd,
    decimal MfgListPrice,
    decimal LastCost,
    decimal CommissionBaseAmt,
    string CountableInd,
    string ActiveInd,
    string? Comments,
    string BundledProdInd,
    string? TaxCdType,
    string? MaintTaxCdType,
    string Prod360ConsumableInd);

/// <summary>An active manufacturer of the Manufacturer dropdown.</summary>
public sealed record ProductManufacturerOption(int ManufId, string ManufName, string ManufShortName);

/// <summary>A code and its description (product classes, stocking codes, inventory types, memo codes).</summary>
public sealed record ProductCodeOption(string Code, string Description);

/// <summary>An active tax code of the Tax Code and Maintenance Tax Code dropdowns: the type is saved, the accounting code is shown.</summary>
public sealed record ProductTaxCodeOption(string TaxCdType, string TaxCd, string? TaxCdTypeDesc);

/// <summary>The user's sub-form permissions of the screen (Update, View or None).</summary>
public sealed record ProductOptions(string ComponentsPermission, string CommentsPermission, string SerialIndicatorPermission);

/// <summary>
/// A check of the legacy usp_check_product: the product is used in one table (emp_rma_seg, prod_vndr, prod_whse, or
/// order_prod_seg_ser of an order that is not closed or cancelled).
/// </summary>
public sealed record ProductUsage(string TableName, bool InUse);

/// <summary>A change of the product (prod_chg), the rows of the legacy Product History popup.</summary>
public sealed class ProductHistoryDto
{
    public DateTime LastChangedDt { get; set; }

    public string? LastUpdatedBy { get; set; }

    public DateTime LastUpdateDt { get; set; }

    public string? OldActiveInd { get; set; }

    public string? NewActiveInd { get; set; }

    public string? OldSerialInd { get; set; }

    public string? NewSerialInd { get; set; }

    public string? OldProdInvTypeCd { get; set; }

    public string? NewProdInvTypeCd { get; set; }

    public decimal OldMfgListPrice { get; set; }

    public decimal NewMfgListPrice { get; set; }

    public string? OldBundledProdInd { get; set; }

    public string? NewBundledProdInd { get; set; }

    public string? OldCountableInd { get; set; }

    public string? NewCountableInd { get; set; }

    public string? MergedToProductId { get; set; }

    /// <summary>Empty when the stored value is 0 (legacy popup).</summary>
    public int? MergedToManufId { get; set; }

    public string? OldTaxCdType { get; set; }

    public string? NewTaxCdType { get; set; }

    public string? OldMaintTaxCdType { get; set; }

    public string? NewMaintTaxCdType { get; set; }

    public string? OldProd360ConsumableInd { get; set; }

    public string? NewProd360ConsumableInd { get; set; }
}

/// <summary>A component part of a bundled product (bundled_prod).</summary>
public sealed class ProductComponentDto
{
    public string ProductId { get; set; } = string.Empty;

    public int ManufId { get; set; }

    public string? ProductDesc { get; set; }

    public string? ManufName { get; set; }

    /// <summary>The legacy grid shows the manufacturer short name.</summary>
    public string? ManufShortName { get; set; }

    public decimal MfgListPrice { get; set; }

    public int Qty { get; set; }

    public string? ActiveInd { get; set; }

    public int LastUpdateUserId { get; set; }

    public DateTime LastUpdateDt { get; set; }

    public byte[] RowVersion { get; set; } = [];
}

/// <summary>
/// The Components popup (legacy "Bundled Product ID Profile"): the product, its component parts and whether it was
/// already assembled or dismantled in inventory transfers (legacy message 20511, a warning only).
/// </summary>
public sealed record ProductComponentsDto(ProductDto Product, IReadOnlyList<ProductComponentDto> Parts, bool HasAssemblyTransfers);

/// <summary>An active product that can be a component part (searched by the first letters of its Product ID).</summary>
public sealed class ProductPartCandidate
{
    public string ProductId { get; set; } = string.Empty;

    public int ManufId { get; set; }

    public string? ProductDesc { get; set; }

    public string? ManufName { get; set; }

    public string? ManufShortName { get; set; }

    public decimal MfgListPrice { get; set; }

    public string? SerialInd { get; set; }
}

/// <summary>A line of the component grid. A stored line sends its original key and rowVersion; a new line sends neither.</summary>
public sealed class ProductComponentRequest
{
    public string? ProductId { get; set; }

    public int? ManufId { get; set; }

    public int? Qty { get; set; }

    public string? OriginalProductId { get; set; }

    public int? OriginalManufId { get; set; }

    public byte[]? RowVersion { get; set; }
}

/// <summary>A stored component line the user removed.</summary>
public sealed class RemovedProductComponentRequest
{
    public string? ProductId { get; set; }

    public int? ManufId { get; set; }

    public byte[]? RowVersion { get; set; }
}

/// <summary>
/// Save of the Components popup, applied in one transaction like the legacy batch: comments of the product (when
/// sent and changed; they need the product's rowVersion), then the removed lines, the changed lines and the new lines.
/// </summary>
public sealed class SaveProductComponentsRequest
{
    /// <summary>The comments box of the popup. Left out (null): the comments do not change.</summary>
    public string? Comments { get; set; }

    /// <summary>rowVersion of the product (needed when the comments change).</summary>
    public byte[]? RowVersion { get; set; }

    /// <summary>Every line of the grid.</summary>
    public IReadOnlyList<ProductComponentRequest>? Parts { get; set; }

    public IReadOnlyList<RemovedProductComponentRequest>? Removed { get; set; }
}

/// <summary>A validated component line to write.</summary>
public sealed record ProductComponentChange(string ProductId, int ManufId, int Qty, string? OriginalProductId, int? OriginalManufId, byte[]? RowVersion);

/// <summary>A stored component line to delete.</summary>
public sealed record ProductComponentRemoval(string ProductId, int ManufId, byte[] RowVersion);

/// <summary>What a component save writes, in the legacy order (comments, deletes, updates, inserts).</summary>
public sealed record ProductComponentPlan(
    bool CommentsChanged,
    string? Comments,
    byte[]? ProductRowVersion,
    IReadOnlyList<ProductComponentRemoval> Deletes,
    IReadOnlyList<ProductComponentChange> Updates,
    IReadOnlyList<ProductComponentChange> Inserts);

/// <summary>An internal comment of the product (prod_int_comments).</summary>
public sealed class ProductCommentDto
{
    /// <summary>comment_dt as yyyyMMddHHmmssfff: the comment's key in the URLs.</summary>
    public string CommentKey { get; set; } = string.Empty;

    public DateTime CommentDt { get; set; }

    public string? CommentTypeCd { get; set; }

    public string? CommentTypeDesc { get; set; }

    public string Comments { get; set; } = string.Empty;

    public string? LastUpdatedBy { get; set; }

    public DateTime LastUpdateDt { get; set; }

    public byte[] RowVersion { get; set; } = [];
}

/// <summary>A new internal comment (the comment date is the server time).</summary>
public sealed class AddProductCommentRequest
{
    public string? CommentTypeCd { get; set; }

    public string? Comments { get; set; }
}
