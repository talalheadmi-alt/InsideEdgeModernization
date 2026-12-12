using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Setup.Products.Contracts;
using Acuative.InsideEdge.Application.Setup.Products.Services;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.WebApi.Authorization;
using Acuative.InsideEdge.WebApi.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace Acuative.InsideEdge.WebApi.Endpoints.Setup.Products;

/// <summary>
/// Products (legacy menu "Product Maintain") with the Components, Internal Comments and Product History popups. A
/// product is addressed by its identity (idty_product_id) because Product IDs contain characters such as "/" and "?".
/// The Components and Internal Comments popups need the legacy sub-form permissions "BundledProduct" and
/// "InternalComments" of the menu. Hand-written; delete keeps the legacy checks.
/// </summary>
internal sealed class ProductEndpoints : IEndpointGroup
{
    private const string Menu = LegacyMenus.Product;
    private const string Components = LegacyMenus.ProductComponentsOperation;
    private const string Comments = LegacyMenus.ProductInternalCommentsOperation;
    private const string GetName = "GetProduct";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/products")
            .WithTags("Products")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", SearchAsync)
            .WithName("GetProductList")
            .WithSummary("Search products (paged): searchBy productId (2+ characters, ? for any one character), productDesc (3+), prodClassCd or containedPhrase (10 at most).")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{productKey:int}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one product by its identity (productKey).")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateProduct")
            .WithSummary("Create a product (Product ID and manufacturer are its key).")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{productKey:int}", UpdateAsync)
            .WithName("UpdateProduct")
            .WithSummary("Update a product. Send the rowVersion you read.")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("{productKey:int}", DeleteAsync)
            .WithName("DeleteProduct")
            .WithSummary("Delete a product (refused while it has component parts or is in use). Send the rowVersion in If-Match.")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapGet("{productKey:int}/history", GetHistoryAsync)
            .WithName("GetProductHistory")
            .WithSummary("The product's change history (prod_chg).")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("options", GetOptionsAsync)
            .WithName("GetProductOptions")
            .WithSummary("The user's sub-form permissions: componentsPermission, commentsPermission and serialIndicatorPermission.")
            .RequirePermission(Menu, PermissionLevel.View);

        var lookups = group.MapGroup("lookups");
        lookups.MapGet("manufacturers", GetManufacturersAsync)
            .WithName("GetProductManufacturerOptions")
            .WithSummary("Active manufacturers.")
            .RequirePermission(Menu, PermissionLevel.View);
        lookups.MapGet("product-classes", GetProductClassesAsync)
            .WithName("GetProductClassOptions")
            .WithSummary("Product class codes.")
            .RequirePermission(Menu, PermissionLevel.View);
        lookups.MapGet("stocking-codes", GetStockingCodesAsync)
            .WithName("GetProductStockingCodeOptions")
            .WithSummary("Active stocking codes.")
            .RequirePermission(Menu, PermissionLevel.View);
        lookups.MapGet("inventory-types", GetInventoryTypesAsync)
            .WithName("GetProductInventoryTypeOptions")
            .WithSummary("Inventory tracking types.")
            .RequirePermission(Menu, PermissionLevel.View);
        lookups.MapGet("tax-codes", GetTaxCodesAsync)
            .WithName("GetProductTaxCodeOptions")
            .WithSummary("Active tax codes (Tax Code and Maintenance Tax Code).")
            .RequirePermission(Menu, PermissionLevel.View);

        var components = group.MapGroup("{productKey:int}/components");
        components.MapGet("", GetComponentsAsync)
            .WithName("GetProductComponents")
            .WithSummary("The product and its component parts.")
            .RequirePermission(Menu, Components, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);
        components.MapPut("", SaveComponentsAsync)
            .WithName("SaveProductComponents")
            .WithSummary("Save the component parts (every line, the removed lines with their rowVersion) and the comments of a bundled product.")
            .RequirePermission(Menu, Components, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        lookups.MapGet("component-parts", FindPartsAsync)
            .WithName("FindProductComponentParts")
            .WithSummary("Active products whose Product ID starts with the text (?productId=, 2+ characters); at most 100 rows.")
            .RequirePermission(Menu, Components, PermissionLevel.View)
            .ProducesValidationProblem();

        var comments = group.MapGroup("{productKey:int}/comments");
        comments.MapGet("", GetCommentsAsync)
            .WithName("GetProductComments")
            .WithSummary("The product's internal comments.")
            .RequirePermission(Menu, Comments, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);
        comments.MapPost("", AddCommentAsync)
            .WithName("AddProductComment")
            .WithSummary("Add an internal comment (dated now). Returns the comments of the product.")
            .RequirePermission(Menu, Comments, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
        comments.MapDelete("{commentKey}", DeleteCommentAsync)
            .WithName("DeleteProductComment")
            .WithSummary("Delete an internal comment (commentKey is its date as yyyyMMddHHmmssfff). Send its rowVersion in If-Match.")
            .RequirePermission(Menu, Comments, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        lookups.MapGet("memo-codes", GetMemoCodesAsync)
            .WithName("GetProductMemoCodeOptions")
            .WithSummary("Memo codes of internal comments (PROD-PCK, PROD-STA).")
            .RequirePermission(Menu, Comments, PermissionLevel.View);
    }

    private static async Task<Results<Ok<PagedResult<ProductListItem>>, ProblemHttpResult>> SearchAsync(
        [AsParameters] ProductListQuery query, IProductService service, CancellationToken ct) =>
        (await service.SearchAsync(query.ToRequest(), ct)).ToOk();

    private static async Task<Results<Ok<ProductDto>, ProblemHttpResult>> GetAsync(int productKey, IProductService service, CancellationToken ct) =>
        (await service.GetAsync(productKey, ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<ProductDto>, ProblemHttpResult>> CreateAsync(
        CreateProductRequest request, IProductService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { productKey = dto.ProductKey });

    private static async Task<Results<Ok<ProductDto>, ProblemHttpResult>> UpdateAsync(
        int productKey, UpdateProductRequest request, IProductService service, CancellationToken ct) =>
        (await service.UpdateAsync(productKey, request, ct)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
        int productKey, [FromHeader(Name = "If-Match")] string? ifMatch, IProductService service, CancellationToken ct) =>
        (await service.DeleteAsync(productKey, RowVersionHeader.Parse(ifMatch), ct)).ToNoContent();

    private static async Task<Results<Ok<IReadOnlyList<ProductHistoryDto>>, ProblemHttpResult>> GetHistoryAsync(
        int productKey, IProductService service, CancellationToken ct) =>
        (await service.GetHistoryAsync(productKey, ct)).ToOk();

    private static async Task<Ok<ProductOptions>> GetOptionsAsync(IProductService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetOptionsAsync(ct));

    private static async Task<Ok<IReadOnlyList<ProductManufacturerOption>>> GetManufacturersAsync(IProductService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetManufacturersAsync(ct));

    private static async Task<Ok<IReadOnlyList<ProductCodeOption>>> GetProductClassesAsync(IProductService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetProductClassesAsync(ct));

    private static async Task<Ok<IReadOnlyList<ProductCodeOption>>> GetStockingCodesAsync(IProductService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetStockingCodesAsync(ct));

    private static async Task<Ok<IReadOnlyList<ProductCodeOption>>> GetInventoryTypesAsync(IProductService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetInventoryTypesAsync(ct));

    private static async Task<Ok<IReadOnlyList<ProductTaxCodeOption>>> GetTaxCodesAsync(IProductService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetTaxCodesAsync(ct));

    private static async Task<Results<Ok<ProductComponentsDto>, ProblemHttpResult>> GetComponentsAsync(
        int productKey, IProductComponentService service, CancellationToken ct) =>
        (await service.GetAsync(productKey, ct)).ToOk();

    private static async Task<Results<Ok<ProductComponentsDto>, ProblemHttpResult>> SaveComponentsAsync(
        int productKey, SaveProductComponentsRequest request, IProductComponentService service, CancellationToken ct) =>
        (await service.SaveAsync(productKey, request, ct)).ToOk();

    private static async Task<Results<Ok<IReadOnlyList<ProductPartCandidate>>, ProblemHttpResult>> FindPartsAsync(
        string? productId, IProductComponentService service, CancellationToken ct) =>
        (await service.FindPartsAsync(productId, ct)).ToOk();

    private static async Task<Results<Ok<IReadOnlyList<ProductCommentDto>>, ProblemHttpResult>> GetCommentsAsync(
        int productKey, IProductCommentService service, CancellationToken ct) =>
        (await service.GetAsync(productKey, ct)).ToOk();

    private static async Task<Results<Ok<IReadOnlyList<ProductCommentDto>>, ProblemHttpResult>> AddCommentAsync(
        int productKey, AddProductCommentRequest request, IProductCommentService service, CancellationToken ct) =>
        (await service.AddAsync(productKey, request, ct)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteCommentAsync(
        int productKey, string commentKey, [FromHeader(Name = "If-Match")] string? ifMatch, IProductCommentService service, CancellationToken ct) =>
        (await service.DeleteAsync(productKey, commentKey, RowVersionHeader.Parse(ifMatch), ct)).ToNoContent();

    private static async Task<Ok<IReadOnlyList<ProductCodeOption>>> GetMemoCodesAsync(IProductCommentService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetMemoCodesAsync(ct));

    /// <summary>The query string of the product list.</summary>
    internal sealed class ProductListQuery
    {
        [FromQuery(Name = "page")]
        public int? Page { get; set; }

        [FromQuery(Name = "pageSize")]
        public int? PageSize { get; set; }

        [FromQuery(Name = "searchBy")]
        public string? SearchBy { get; set; }

        [FromQuery(Name = "search")]
        public string? Search { get; set; }

        [FromQuery(Name = "sortBy")]
        public string? SortBy { get; set; }

        [FromQuery(Name = "desc")]
        public bool? Desc { get; set; }

        [FromQuery(Name = "activeOnly")]
        public bool? ActiveOnly { get; set; }

        public ProductSearchRequest ToRequest() => new()
        {
            Page = Page ?? 1,
            PageSize = PageSize ?? PageRequest.DefaultPageSize,
            SearchBy = SearchBy,
            Search = Search,
            SortBy = SortBy,
            SortDescending = Desc ?? false,
            ActiveOnly = ActiveOnly ?? false,
        };
    }
}
