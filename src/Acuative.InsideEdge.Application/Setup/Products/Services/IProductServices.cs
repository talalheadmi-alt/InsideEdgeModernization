using Acuative.InsideEdge.Application.Setup.Products.Contracts;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.Application.Setup.Products.Services;

/// <summary>The Products screen (legacy menu "Product Maintain"): search, the product form, delete, history and the dropdowns.</summary>
public interface IProductService
{
    Task<Result<PagedResult<ProductListItem>>> SearchAsync(ProductSearchRequest request, CancellationToken ct = default);

    Task<Result<ProductDto>> GetAsync(int productKey, CancellationToken ct = default);

    Task<Result<ProductDto>> CreateAsync(CreateProductRequest request, CancellationToken ct = default);

    Task<Result<ProductDto>> UpdateAsync(int productKey, UpdateProductRequest request, CancellationToken ct = default);

    Task<Result> DeleteAsync(int productKey, byte[]? rowVersion, CancellationToken ct = default);

    Task<Result<IReadOnlyList<ProductHistoryDto>>> GetHistoryAsync(int productKey, CancellationToken ct = default);

    /// <summary>The signed-in user's sub-form permissions of the screen.</summary>
    Task<ProductOptions> GetOptionsAsync(CancellationToken ct = default);

    Task<IReadOnlyList<ProductManufacturerOption>> GetManufacturersAsync(CancellationToken ct = default);

    Task<IReadOnlyList<ProductCodeOption>> GetProductClassesAsync(CancellationToken ct = default);

    Task<IReadOnlyList<ProductCodeOption>> GetStockingCodesAsync(CancellationToken ct = default);

    Task<IReadOnlyList<ProductCodeOption>> GetInventoryTypesAsync(CancellationToken ct = default);

    Task<IReadOnlyList<ProductTaxCodeOption>> GetTaxCodesAsync(CancellationToken ct = default);
}

/// <summary>The Components popup (legacy BundledProduct.cs): the component parts of a bundled product.</summary>
public interface IProductComponentService
{
    Task<Result<ProductComponentsDto>> GetAsync(int productKey, CancellationToken ct = default);

    Task<Result<IReadOnlyList<ProductPartCandidate>>> FindPartsAsync(string? productId, CancellationToken ct = default);

    Task<Result<ProductComponentsDto>> SaveAsync(int productKey, SaveProductComponentsRequest request, CancellationToken ct = default);
}

/// <summary>The Internal Comments popup (legacy ProductComments.cs).</summary>
public interface IProductCommentService
{
    Task<Result<IReadOnlyList<ProductCommentDto>>> GetAsync(int productKey, CancellationToken ct = default);

    Task<IReadOnlyList<ProductCodeOption>> GetMemoCodesAsync(CancellationToken ct = default);

    Task<Result<IReadOnlyList<ProductCommentDto>>> AddAsync(int productKey, AddProductCommentRequest request, CancellationToken ct = default);

    Task<Result> DeleteAsync(int productKey, string commentKey, byte[]? rowVersion, CancellationToken ct = default);
}
