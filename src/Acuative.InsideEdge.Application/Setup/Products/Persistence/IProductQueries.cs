using Acuative.InsideEdge.Application.Setup.Products.Contracts;

namespace Acuative.InsideEdge.Application.Setup.Products.Persistence;

/// <summary>Read-only queries of the Products screen and its Components, Internal Comments and Product History popups.</summary>
public interface IProductQueries
{
    /// <summary>One page of products (filtered and paged on the server).</summary>
    Task<ProductSearchResult> SearchAsync(ProductSearchCriteria criteria, CancellationToken ct = default);

    /// <summary>The product with this idty_product_id, or null.</summary>
    Task<ProductDto?> FindAsync(int productKey, CancellationToken ct = default);

    Task<ProductDto?> FindByIdAsync(string productId, int manufId, CancellationToken ct = default);

    Task<bool> ExistsAsync(string productId, int manufId, CancellationToken ct = default);

    Task<bool> IsActiveManufacturerAsync(int manufId, CancellationToken ct = default);

    /// <summary>Active manufacturers ordered by name.</summary>
    Task<IReadOnlyList<ProductManufacturerOption>> GetManufacturersAsync(CancellationToken ct = default);

    /// <summary>All product classes (the legacy list has no active filter).</summary>
    Task<IReadOnlyList<ProductCodeOption>> GetProductClassesAsync(CancellationToken ct = default);

    /// <summary>Active stocking statuses.</summary>
    Task<IReadOnlyList<ProductCodeOption>> GetStockingCodesAsync(CancellationToken ct = default);

    Task<IReadOnlyList<ProductCodeOption>> GetInventoryTypesAsync(CancellationToken ct = default);

    /// <summary>Active tax codes (one row per tax code type).</summary>
    Task<IReadOnlyList<ProductTaxCodeOption>> GetTaxCodesAsync(CancellationToken ct = default);

    /// <summary>The memo codes of the Internal Comments popup (PROD-PCK, PROD-STA).</summary>
    Task<IReadOnlyList<ProductCodeOption>> GetMemoCodesAsync(CancellationToken ct = default);

    /// <summary>The rows of the legacy usp_check_product (RMA, vendor and warehouse stock, open orders with serial numbers).</summary>
    Task<IReadOnlyList<ProductUsage>> GetUsageAsync(string productId, int manufId, CancellationToken ct = default);

    Task<IReadOnlyList<ProductHistoryDto>> GetHistoryAsync(string productId, int manufId, CancellationToken ct = default);

    /// <summary>The component parts of a bundled product.</summary>
    Task<IReadOnlyList<ProductComponentDto>> GetComponentsAsync(string productId, int manufId, CancellationToken ct = default);

    /// <summary>The product was assembled or dismantled in an inventory transfer (prod_xfer_seg with reason type ASM or DIS).</summary>
    Task<bool> HasAssemblyTransfersAsync(string productId, int manufId, CancellationToken ct = default);

    /// <summary>Active products whose Product ID matches the LIKE pattern, at most <paramref name="take"/> rows.</summary>
    Task<IReadOnlyList<ProductPartCandidate>> FindPartCandidatesAsync(string pattern, int take, CancellationToken ct = default);

    /// <summary>The product when it exists and is active, else null.</summary>
    Task<ProductPartCandidate?> FindActivePartAsync(string productId, int manufId, CancellationToken ct = default);

    Task<IReadOnlyList<ProductCommentDto>> GetCommentsAsync(string productId, int manufId, CancellationToken ct = default);
}

/// <summary>Writes of the Products screen (legacy usp_i_u_product, usp_i_u_bundled_product, usp_i_product_comments and the delete).</summary>
public interface IProductStore
{
    /// <summary>
    /// Runs usp_i_u_product (indicator I or U) and returns its @sp_Message: 1 saved, 2 the product already exists. An
    /// update first checks curr_timestamp and throws ConcurrencyConflictException when the row changed.
    /// </summary>
    Task<int> SaveAsync(ProductSaveValues values, bool isNew, byte[]? rowVersion, int userId, CancellationToken ct = default);

    /// <summary>Deletes the product when its curr_timestamp still matches; throws ConcurrencyConflictException otherwise.</summary>
    Task DeleteAsync(string productId, int manufId, byte[] rowVersion, CancellationToken ct = default);

    /// <summary>Applies a component save; throws ConcurrencyConflictException when a row changed since it was read.</summary>
    Task SaveComponentsAsync(string productId, int manufId, ProductComponentPlan plan, int userId, CancellationToken ct = default);

    /// <summary>Inserts an internal comment dated now (server time).</summary>
    Task InsertCommentAsync(string productId, int manufId, string commentTypeCd, string comments, int userId, CancellationToken ct = default);

    /// <summary>Deletes the comment of this date (yyyy-MM-dd HH:mm:ss.fff) when its curr_timestamp still matches; throws ConcurrencyConflictException otherwise.</summary>
    Task DeleteCommentAsync(string productId, int manufId, string commentDate, byte[] rowVersion, CancellationToken ct = default);
}
