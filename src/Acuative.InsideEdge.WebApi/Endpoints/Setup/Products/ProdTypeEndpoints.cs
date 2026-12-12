using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Setup.Products.Contracts;
using Acuative.InsideEdge.Application.Setup.Products.Services;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.WebApi.Authorization;
using Acuative.InsideEdge.WebApi.Http;
using Acuative.InsideEdge.WebApi.Models;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Acuative.InsideEdge.WebApi.Endpoints.Setup.Products;

internal sealed class ProdTypeEndpoints : IEndpointGroup
{
    private const string GetName = "GetProdType";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/product-types")
            .WithTags("Product Types")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetProdTypeList")
            .WithSummary("List Product Types (paged; search, sort and filter by field).")
            .RequirePermission(LegacyMenus.ProdType, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{prodTypeCd}/{clientOwnedInd}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one Product Types record.")
            .RequirePermission(LegacyMenus.ProdType, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateProdType")
            .WithSummary("Create a Product Types record.")
            .RequirePermission(LegacyMenus.ProdType, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{prodTypeCd}/{clientOwnedInd}", UpdateAsync)
            .WithName("UpdateProdType")
            .WithSummary("Update a Product Types record. Send the rowVersion you read; keys cannot change.")
            .RequirePermission(LegacyMenus.ProdType, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<PagedResult<ProdTypeDto>>, ProblemHttpResult>> GetListAsync(
        [AsParameters] ListQuery query, HttpRequest httpRequest, IProdTypeService service, CancellationToken ct) =>
        (await service.GetPageAsync(query.ToPageRequest(httpRequest.Query), ct)).ToOk();

    private static async Task<Results<Ok<ProdTypeDto>, ProblemHttpResult>> GetAsync(
        string prodTypeCd, string clientOwnedInd, IProdTypeService service, CancellationToken ct) =>
        (await service.GetAsync([prodTypeCd, clientOwnedInd], ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<ProdTypeDto>, ProblemHttpResult>> CreateAsync(
        CreateProdTypeRequest request, IProdTypeService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { prodTypeCd = dto.ProdTypeCd, clientOwnedInd = dto.ClientOwnedInd });

    private static async Task<Results<Ok<ProdTypeDto>, ProblemHttpResult>> UpdateAsync(
        string prodTypeCd, string clientOwnedInd, UpdateProdTypeRequest request, IProdTypeService service, CancellationToken ct) =>
        (await service.UpdateAsync([prodTypeCd, clientOwnedInd], request, ct)).ToOk();
}
