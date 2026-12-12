using System.Globalization;
using System.Text;
using Acuative.InsideEdge.Application.Common.Exceptions;
using Acuative.InsideEdge.Application.Common.Resources;
using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Interfaces.Identity;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Products.Contracts;
using Acuative.InsideEdge.Application.Setup.Products.Persistence;
using Acuative.InsideEdge.Application.Setup.Shared;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.SharedKernel.Results;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Products.Services;

/// <summary>
/// The Products screen (legacy Product\ProductMaintainance.cs, ProductMaintainComponent and usp_i_u_product).
/// Requests are normalised like the legacy text boxes (trimmed, Product ID and Product Desc upper case, empty comments
/// as null), then the field validators run, then the save checks that need the database: an active manufacturer (new
/// products only: the manufacturer is part of the key), an active stocking code and tax codes, an existing inventory
/// type and product class, a Serial Ind change only with the field permission "chkSerialInd" and only while the product
/// is not on an RMA, in vendor or warehouse stock or on an open order (legacy 20516), and Bundled Product kept while the
/// product has component parts. Stored codes that are no longer active are accepted while unchanged. The save runs the
/// legacy procedure, so the change history (prod_chg) is written exactly as the WinForms screen writes it. Delete
/// follows btnDeleteProduct_Click: refused while the product has component parts or is in use (legacy 2036).
/// </summary>
public sealed class ProductService(
    IUnitOfWork unitOfWork,
    IProductQueries queries,
    IProductStore store,
    IValidator<CreateProductRequest> createValidator,
    IValidator<UpdateProductRequest> updateValidator,
    IPermissionService permissions,
    ICurrentUser currentUser) : IProductService
{
    public const int MaxSearchLength = 100;

    public async Task<Result<PagedResult<ProductListItem>>> SearchAsync(ProductSearchRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (CriteriaError(request) is { } invalid)
        {
            return invalid;
        }

        var result = await queries.SearchAsync(BuildCriteria(request), ct);
        return new PagedResult<ProductListItem>(result.Items, request.Page, request.PageSize, result.TotalCount);
    }

    public async Task<Result<ProductDto>> GetAsync(int productKey, CancellationToken ct = default)
    {
        var product = await queries.FindAsync(productKey, ct);
        return product is null ? GenericErrors.NotFound : product;
    }

    public async Task<Result<ProductDto>> CreateAsync(CreateProductRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        NormalizeCreate(request);
        if ((await createValidator.ValidateAsync(request, ct)).ToError() is { } invalid)
        {
            return invalid;
        }

        if (currentUser.EmployeeId is not { } userId)
        {
            return AuthErrors.NotAuthenticated;
        }

        var errors = new FieldErrors();
        if (!await queries.IsActiveManufacturerAsync(request.ManufId!.Value, ct))
        {
            errors.Add(nameof(CreateProductRequest.ManufId), ErrorMessages.ProductManufacturerNotActive);
        }

        await CheckCodesAsync(errors, request, existing: null, ct);
        if (request.SerialInd != ProductText.Yes && !await CanChangeSerialIndicatorAsync(ct))
        {
            errors.Add(nameof(IProductRequest.SerialInd), ErrorMessages.ProductSerialIndicatorNoPermission);
        }

        if (errors.ToError() is { } rejected)
        {
            return rejected;
        }

        if (await queries.ExistsAsync(request.ProductId!, request.ManufId.Value, ct))
        {
            return GenericErrors.Duplicate;
        }

        var values = ToValues(request, request.ProductId!, request.ManufId.Value, lastCost: 0, commissionBaseAmount: 0);
        var saved = await SaveAsync(values, isNew: true, rowVersion: null, userId, ct);
        if (saved.IsFailure)
        {
            return saved.Error;
        }

        var created = await queries.FindByIdAsync(values.ProductId, values.ManufId, ct);
        return created is null ? GenericErrors.NotFound : created;
    }

    public async Task<Result<ProductDto>> UpdateAsync(int productKey, UpdateProductRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        NormalizeText(request);
        if ((await updateValidator.ValidateAsync(request, ct)).ToError() is { } invalid)
        {
            return invalid;
        }

        if (currentUser.EmployeeId is not { } userId)
        {
            return AuthErrors.NotAuthenticated;
        }

        var existing = await queries.FindAsync(productKey, ct);
        if (existing is null)
        {
            return GenericErrors.NotFound;
        }

        KeepStoredFlags(request, existing);
        var errors = new FieldErrors();
        await CheckCodesAsync(errors, request, existing, ct);
        if (!Same(request.SerialInd, existing.SerialInd))
        {
            if (!await CanChangeSerialIndicatorAsync(ct))
            {
                errors.Add(nameof(IProductRequest.SerialInd), ErrorMessages.ProductSerialIndicatorNoPermission);
            }
            else if (await IsInUseAsync(existing, ct))
            {
                errors.Add(nameof(IProductRequest.SerialInd), ErrorMessages.ProductSerialIndicatorInUse);
            }
        }

        if (existing.BundledProdInd == ProductText.Yes && request.BundledProdInd == ProductText.No
            && (await queries.GetComponentsAsync(existing.ProductId, existing.ManufId, ct)).Count > 0)
        {
            errors.Add(nameof(IProductRequest.BundledProdInd), ErrorMessages.ProductBundledHasComponents);
        }

        if (errors.ToError() is { } rejected)
        {
            return rejected;
        }

        var values = ToValues(request, existing.ProductId, existing.ManufId, existing.LastCost, existing.CommissionBaseAmt);
        var saved = await SaveAsync(values, isNew: false, request.RowVersion, userId, ct);
        if (saved.IsFailure)
        {
            return saved.Error;
        }

        var updated = await queries.FindAsync(productKey, ct);
        return updated is null ? GenericErrors.NotFound : updated;
    }

    public async Task<Result> DeleteAsync(int productKey, byte[]? rowVersion, CancellationToken ct = default)
    {
        if (rowVersion is not { Length: > 0 })
        {
            return GenericErrors.RowVersionRequired;
        }

        var existing = await queries.FindAsync(productKey, ct);
        if (existing is null)
        {
            return GenericErrors.NotFound;
        }

        if ((await queries.GetComponentsAsync(existing.ProductId, existing.ManufId, ct)).Count > 0)
        {
            return Error.Conflict("product.has_components", ErrorMessages.ProductDeleteHasComponents);
        }

        if (await IsInUseAsync(existing, ct))
        {
            return InUse;
        }

        try
        {
            await unitOfWork.ExecuteInTransactionAsync(token => store.DeleteAsync(existing.ProductId, existing.ManufId, rowVersion, token), ct: ct);
        }
        catch (ConcurrencyConflictException)
        {
            return GenericErrors.ConcurrencyConflict;
        }
        catch (ReferenceConstraintException)
        {
            return InUse;
        }

        return Result.Success();
    }

    public async Task<Result<IReadOnlyList<ProductHistoryDto>>> GetHistoryAsync(int productKey, CancellationToken ct = default)
    {
        var product = await queries.FindAsync(productKey, ct);
        if (product is null)
        {
            return GenericErrors.NotFound;
        }

        return Result<IReadOnlyList<ProductHistoryDto>>.Success(await queries.GetHistoryAsync(product.ProductId, product.ManufId, ct));
    }

    public async Task<ProductOptions> GetOptionsAsync(CancellationToken ct = default)
    {
        if (currentUser.EmployeeId is not { } employeeId)
        {
            return new ProductOptions(nameof(PermissionLevel.None), nameof(PermissionLevel.None), nameof(PermissionLevel.None));
        }

        var components = await permissions.GetOperationLevelAsync(employeeId, LegacyMenus.Product, LegacyMenus.ProductComponentsOperation, ct);
        var comments = await permissions.GetOperationLevelAsync(employeeId, LegacyMenus.Product, LegacyMenus.ProductInternalCommentsOperation, ct);
        var serial = await permissions.GetOperationLevelAsync(employeeId, LegacyMenus.Product, LegacyMenus.ProductSerialIndicatorOperation, ct);
        return new ProductOptions(components.ToString(), comments.ToString(), serial.ToString());
    }

    public Task<IReadOnlyList<ProductManufacturerOption>> GetManufacturersAsync(CancellationToken ct = default) => queries.GetManufacturersAsync(ct);

    public Task<IReadOnlyList<ProductCodeOption>> GetProductClassesAsync(CancellationToken ct = default) => queries.GetProductClassesAsync(ct);

    public Task<IReadOnlyList<ProductCodeOption>> GetStockingCodesAsync(CancellationToken ct = default) => queries.GetStockingCodesAsync(ct);

    public Task<IReadOnlyList<ProductCodeOption>> GetInventoryTypesAsync(CancellationToken ct = default) => queries.GetInventoryTypesAsync(ct);

    public Task<IReadOnlyList<ProductTaxCodeOption>> GetTaxCodesAsync(CancellationToken ct = default) => queries.GetTaxCodesAsync(ct);

    /// <summary>
    /// The LIKE pattern of the legacy GetProductId: "[", "_" and "%" are matched literally and "?" stands for any one
    /// character. A prefix pattern ends with "%"; a contains pattern also starts with "%".
    /// </summary>
    public static string LikePattern(string text, bool contains)
    {
        ArgumentNullException.ThrowIfNull(text);
        var pattern = new StringBuilder(contains ? "%" : string.Empty);
        foreach (var character in text)
        {
            pattern.Append(character switch
            {
                '[' => "[[]",
                '_' => "[_]",
                '%' => "[%]",
                '?' => "_",
                _ => character.ToString(),
            });
        }

        return pattern.Append('%').ToString();
    }

    /// <summary>The legacy search rules: two characters of a Product ID, three of a Product Desc, at most ten of a contained phrase.</summary>
    internal static Error? CriteriaError(ProductSearchRequest request)
    {
        if (request.Page < 1)
        {
            return ObjectValidator.Field(nameof(ProductSearchRequest.Page), "The page must be 1 or more.");
        }

        if (request.PageSize is < 1 or > PageRequest.MaxPageSize)
        {
            return ObjectValidator.Field(nameof(ProductSearchRequest.PageSize), $"The page size must be between 1 and {PageRequest.MaxPageSize}.");
        }

        if (request.SortBy is { Length: > 0 } sortBy && !ProductText.SortFields.Contains(sortBy, StringComparer.OrdinalIgnoreCase))
        {
            return Error.Validation("query.invalid_sort", $"The list cannot be sorted by '{sortBy}'.");
        }

        var text = request.Search?.Trim();
        if (string.IsNullOrEmpty(text))
        {
            return null;
        }

        var mode = request.SearchBy?.Trim() is { Length: > 0 } by ? by : ProductSearchModes.ProductId;
        if (!ProductSearchModes.All.Contains(mode, StringComparer.OrdinalIgnoreCase))
        {
            return ObjectValidator.Field(nameof(ProductSearchRequest.SearchBy), ErrorMessages.ProductSearchModeInvalid);
        }

        const string field = nameof(ProductSearchRequest.Search);
        if (text.Length > MaxSearchLength)
        {
            return ObjectValidator.Field(field, PhoneNumberRules.TooLong(MaxSearchLength));
        }

        if (Is(mode, ProductSearchModes.ProductId) && text.Length < ProductText.SearchIdMinLength)
        {
            return ObjectValidator.Field(field, ErrorMessages.ProductSearchIdTooShort);
        }

        if (Is(mode, ProductSearchModes.ProductDesc) && text.Length < ProductText.SearchDescMinLength)
        {
            return ObjectValidator.Field(field, ErrorMessages.ProductSearchDescTooShort);
        }

        if (Is(mode, ProductSearchModes.ContainedPhrase) && text.Length > ProductText.SearchPhraseMaxLength)
        {
            return ObjectValidator.Field(field, ErrorMessages.ProductSearchPhraseTooLong);
        }

        if (Is(mode, ProductSearchModes.ProdClassCd) && text.Length > ProductText.CodeMaxLength)
        {
            return ObjectValidator.Field(field, PhoneNumberRules.TooLong(ProductText.CodeMaxLength));
        }

        return null;
    }

    /// <summary>Legacy text boxes: trimmed, upper case where the box is upper case, empty text as null; codes upper case.</summary>
    internal static void NormalizeText(IProductRequest request)
    {
        request.ProductDesc = Upper(request.ProductDesc);
        request.ProdClassCd = Upper(request.ProdClassCd);
        request.StockingCd = Upper(request.StockingCd);
        request.ProdInvTypeCd = Upper(request.ProdInvTypeCd);
        request.TaxCdType = Upper(request.TaxCdType);
        request.MaintTaxCdType = Upper(request.MaintTaxCdType);
        request.Comments = Clean(request.Comments);
        request.ActiveInd = Upper(request.ActiveInd);
        request.SerialInd = Upper(request.SerialInd);
        request.CountableInd = Upper(request.CountableInd);
        request.BundledProdInd = Upper(request.BundledProdInd);
        request.Prod360ConsumableInd = Upper(request.Prod360ConsumableInd);
    }

    /// <summary>
    /// A new product: the text of <see cref="NormalizeText"/> plus the Product ID (upper case), and the check boxes of
    /// the legacy New button: Active, Serial Ind and ARS Consumable Ind checked, Countable Ind and Bundled Product not.
    /// </summary>
    internal static void NormalizeCreate(CreateProductRequest request)
    {
        request.ProductId = Upper(request.ProductId);
        NormalizeText(request);
        request.ActiveInd ??= ProductText.Yes;
        request.SerialInd ??= ProductText.Yes;
        request.CountableInd ??= ProductText.No;
        request.BundledProdInd ??= ProductText.No;
        request.Prod360ConsumableInd ??= ProductText.Yes;
    }

    /// <summary>Flags left out of an update keep their stored value.</summary>
    internal static void KeepStoredFlags(UpdateProductRequest request, ProductDto existing)
    {
        request.ActiveInd ??= existing.ActiveInd;
        request.SerialInd ??= existing.SerialInd;
        request.CountableInd ??= existing.CountableInd;
        request.BundledProdInd ??= existing.BundledProdInd;
        request.Prod360ConsumableInd ??= existing.Prod360ConsumableInd;
    }

    /// <summary>The search the queries run (call <see cref="CriteriaError"/> first).</summary>
    public static ProductSearchCriteria BuildCriteria(ProductSearchRequest request)
    {
        var text = request.Search?.Trim();
        string? mode = null;
        string? value = null;
        if (!string.IsNullOrEmpty(text))
        {
            mode = ProductSearchModes.All.First(m => Is(m, request.SearchBy?.Trim() is { Length: > 0 } by ? by : ProductSearchModes.ProductId));
            value = mode switch
            {
                ProductSearchModes.ProdClassCd => text.ToUpperInvariant(),
                ProductSearchModes.ContainedPhrase => LikePattern(text, contains: true),
                _ => LikePattern(text, contains: false),
            };
        }

        var sortBy = request.SortBy is { Length: > 0 } sort ? ProductText.SortFields.First(f => Is(f, sort)) : null;
        return new ProductSearchCriteria(
            mode, value, sortBy, sortBy is not null && request.SortDescending, request.ActiveOnly,
            (request.Page - 1) * request.PageSize, request.PageSize);
    }

    private async Task CheckCodesAsync(FieldErrors errors, IProductRequest request, ProductDto? existing, CancellationToken ct)
    {
        if (!Unchanged(existing?.StockingCd, request.StockingCd)
            && !(await queries.GetStockingCodesAsync(ct)).Any(o => Same(o.Code, request.StockingCd)))
        {
            errors.Add(nameof(IProductRequest.StockingCd), ErrorMessages.ProductStockingCodeNotActive);
        }

        if (!Unchanged(existing?.ProdInvTypeCd, request.ProdInvTypeCd)
            && !(await queries.GetInventoryTypesAsync(ct)).Any(o => Same(o.Code, request.ProdInvTypeCd)))
        {
            errors.Add(nameof(IProductRequest.ProdInvTypeCd), ErrorMessages.ProductInventoryTypeNotFound);
        }

        if (request.ProdClassCd is not null && !Unchanged(existing?.ProdClassCd, request.ProdClassCd)
            && !(await queries.GetProductClassesAsync(ct)).Any(o => Same(o.Code, request.ProdClassCd)))
        {
            errors.Add(nameof(IProductRequest.ProdClassCd), ErrorMessages.ProductClassNotFound);
        }

        IReadOnlyList<ProductTaxCodeOption> taxTypes = request.TaxCdType is null && request.MaintTaxCdType is null ? [] : await queries.GetTaxCodesAsync(ct);
        if (request.TaxCdType is not null && !Unchanged(existing?.TaxCdType, request.TaxCdType) && !taxTypes.Any(o => Same(o.TaxCdType, request.TaxCdType)))
        {
            errors.Add(nameof(IProductRequest.TaxCdType), ErrorMessages.ProductTaxCodeNotActive);
        }

        if (request.MaintTaxCdType is not null && !Unchanged(existing?.MaintTaxCdType, request.MaintTaxCdType)
            && !taxTypes.Any(o => Same(o.TaxCdType, request.MaintTaxCdType)))
        {
            errors.Add(nameof(IProductRequest.MaintTaxCdType), ErrorMessages.ProductMaintenanceTaxCodeNotActive);
        }
    }

    private async Task<bool> CanChangeSerialIndicatorAsync(CancellationToken ct) =>
        currentUser.EmployeeId is { } employeeId
        && await permissions.GetOperationLevelAsync(employeeId, LegacyMenus.Product, LegacyMenus.ProductSerialIndicatorOperation, ct) == PermissionLevel.Update;

    private async Task<bool> IsInUseAsync(ProductDto product, CancellationToken ct) =>
        (await queries.GetUsageAsync(product.ProductId, product.ManufId, ct)).Any(u => u.InUse);

    private async Task<Result> SaveAsync(ProductSaveValues values, bool isNew, byte[]? rowVersion, int userId, CancellationToken ct)
    {
        int message;
        try
        {
            message = await unitOfWork.ExecuteInTransactionAsync(token => store.SaveAsync(values, isNew, rowVersion, userId, token), ct: ct);
        }
        catch (ConcurrencyConflictException)
        {
            return GenericErrors.ConcurrencyConflict;
        }
        catch (DuplicateKeyException)
        {
            return GenericErrors.Duplicate;
        }
        catch (ReferenceConstraintException)
        {
            return GenericErrors.InvalidReference;
        }

        return message switch
        {
            1 => Result.Success(),
            2 => GenericErrors.Duplicate,
            _ => Error.Failure("product.save_failed", ErrorMessages.ProductSaveFailed),
        };
    }

    private static ProductSaveValues ToValues(IProductRequest request, string productId, int manufId, decimal lastCost, decimal commissionBaseAmount) =>
        new(
            productId,
            manufId,
            request.ProductDesc!,
            request.ProdInvTypeCd!,
            request.StockingCd!,
            request.ProdClassCd,
            request.SerialInd ?? ProductText.No,
            request.MfgListPrice!.Value,
            lastCost,
            commissionBaseAmount,
            request.CountableInd ?? ProductText.No,
            request.ActiveInd ?? ProductText.Yes,
            request.Comments,
            request.BundledProdInd ?? ProductText.No,
            request.TaxCdType,
            request.MaintTaxCdType,
            request.Prod360ConsumableInd ?? ProductText.No);

    private static Error InUse => Error.Conflict("product.in_use", ErrorMessages.ProductDeleteInUse);

    private static bool Is(string left, string right) => string.Equals(left, right, StringComparison.OrdinalIgnoreCase);

    private static bool Unchanged(string? stored, string? value) => stored is not null && Same(stored, value);

    private static bool Same(string? left, string? right) =>
        string.Equals(left?.Trim(), right?.Trim(), StringComparison.OrdinalIgnoreCase);

    internal static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    internal static string? Upper(string? value) => Clean(value)?.ToUpper(CultureInfo.InvariantCulture);
}
