using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.Application.Setup.Services;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.WebApi.Authorization;
using Acuative.InsideEdge.WebApi.Http;
using Acuative.InsideEdge.WebApi.Models;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace Acuative.InsideEdge.WebApi.Endpoints.Setup;

internal sealed class ProdClassEndpoints : IEndpointGroup
{
    private const string GetName = "GetProdClass";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/product-classes")
            .WithTags("Product Class Codes")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetProdClassList")
            .WithSummary("List Product Class Codes (paged; search, sort and filter by field).")
            .RequirePermission(LegacyMenus.ProdClass, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{prodClassCd}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one Product Class Codes record.")
            .RequirePermission(LegacyMenus.ProdClass, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateProdClass")
            .WithSummary("Create a Product Class Codes record.")
            .RequirePermission(LegacyMenus.ProdClass, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{prodClassCd}", UpdateAsync)
            .WithName("UpdateProdClass")
            .WithSummary("Update a Product Class Codes record. Send the rowVersion you read; keys cannot change.")
            .RequirePermission(LegacyMenus.ProdClass, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("{prodClassCd}", DeleteAsync)
            .WithName("DeleteProdClass")
            .WithSummary("Deactivate a Product Class Codes record (active flag set to N). Send its rowVersion in If-Match.")
            .RequirePermission(LegacyMenus.ProdClass, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<PagedResult<ProdClassDto>>, ProblemHttpResult>> GetListAsync(
        [AsParameters] ListQuery query, HttpRequest httpRequest, IProdClassService service, CancellationToken ct) =>
        (await service.GetPageAsync(query.ToPageRequest(httpRequest.Query), ct)).ToOk();

    private static async Task<Results<Ok<ProdClassDto>, ProblemHttpResult>> GetAsync(
        string prodClassCd, IProdClassService service, CancellationToken ct) =>
        (await service.GetAsync([prodClassCd], ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<ProdClassDto>, ProblemHttpResult>> CreateAsync(
        CreateProdClassRequest request, IProdClassService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { prodClassCd = dto.ProdClassCd });

    private static async Task<Results<Ok<ProdClassDto>, ProblemHttpResult>> UpdateAsync(
        string prodClassCd, UpdateProdClassRequest request, IProdClassService service, CancellationToken ct) =>
        (await service.UpdateAsync([prodClassCd], request, ct)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
        string prodClassCd, [FromHeader(Name = "If-Match")] string? ifMatch, IProdClassService service, CancellationToken ct) =>
        (await service.DeleteAsync([prodClassCd], RowVersionHeader.Parse(ifMatch), ct)).ToNoContent();
}
