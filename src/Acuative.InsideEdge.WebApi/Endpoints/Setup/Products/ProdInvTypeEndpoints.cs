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

internal sealed class ProdInvTypeEndpoints : IEndpointGroup
{
    private const string GetName = "GetProdInvType";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/inventory-tracking-codes")
            .WithTags("Inventory Tracking Codes")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetProdInvTypeList")
            .WithSummary("List Inventory Tracking Codes (paged; search, sort and filter by field).")
            .RequirePermission(LegacyMenus.ProdInvType, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{prodInvTypeCd}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one Inventory Tracking Codes record.")
            .RequirePermission(LegacyMenus.ProdInvType, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateProdInvType")
            .WithSummary("Create a Inventory Tracking Codes record.")
            .RequirePermission(LegacyMenus.ProdInvType, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{prodInvTypeCd}", UpdateAsync)
            .WithName("UpdateProdInvType")
            .WithSummary("Update a Inventory Tracking Codes record. Send the rowVersion you read; keys cannot change.")
            .RequirePermission(LegacyMenus.ProdInvType, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<PagedResult<ProdInvTypeDto>>, ProblemHttpResult>> GetListAsync(
        [AsParameters] ListQuery query, HttpRequest httpRequest, IProdInvTypeService service, CancellationToken ct) =>
        (await service.GetPageAsync(query.ToPageRequest(httpRequest.Query), ct)).ToOk();

    private static async Task<Results<Ok<ProdInvTypeDto>, ProblemHttpResult>> GetAsync(
        string prodInvTypeCd, IProdInvTypeService service, CancellationToken ct) =>
        (await service.GetAsync([prodInvTypeCd], ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<ProdInvTypeDto>, ProblemHttpResult>> CreateAsync(
        CreateProdInvTypeRequest request, IProdInvTypeService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { prodInvTypeCd = dto.ProdInvTypeCd });

    private static async Task<Results<Ok<ProdInvTypeDto>, ProblemHttpResult>> UpdateAsync(
        string prodInvTypeCd, UpdateProdInvTypeRequest request, IProdInvTypeService service, CancellationToken ct) =>
        (await service.UpdateAsync([prodInvTypeCd], request, ct)).ToOk();
}
