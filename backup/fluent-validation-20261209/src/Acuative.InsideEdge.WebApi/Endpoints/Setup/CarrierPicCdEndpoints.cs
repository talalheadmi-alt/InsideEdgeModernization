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

internal sealed class CarrierPicCdEndpoints : IEndpointGroup
{
    private const string GetName = "GetCarrierPicCd";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/carrier-pic-codes")
            .WithTags("Carrier Pic Codes")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetCarrierPicCdList")
            .WithSummary("List Carrier Pic Codes (paged; search, sort and filter by field).")
            .RequirePermission(LegacyMenus.CarrierPicCd, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{carrierId:int}/{picCd}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one Carrier Pic Codes record.")
            .RequirePermission(LegacyMenus.CarrierPicCd, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateCarrierPicCd")
            .WithSummary("Create a Carrier Pic Codes record.")
            .RequirePermission(LegacyMenus.CarrierPicCd, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{carrierId:int}/{picCd}", UpdateAsync)
            .WithName("UpdateCarrierPicCd")
            .WithSummary("Update a Carrier Pic Codes record. Send the rowVersion you read; keys cannot change.")
            .RequirePermission(LegacyMenus.CarrierPicCd, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("{carrierId:int}/{picCd}", DeleteAsync)
            .WithName("DeleteCarrierPicCd")
            .WithSummary("Deactivate a Carrier Pic Codes record (active flag set to N). Send its rowVersion in If-Match.")
            .RequirePermission(LegacyMenus.CarrierPicCd, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<PagedResult<CarrierPicCdDto>>, ProblemHttpResult>> GetListAsync(
        [AsParameters] ListQuery query, HttpRequest httpRequest, ICarrierPicCdService service, CancellationToken ct) =>
        (await service.GetPageAsync(query.ToPageRequest(httpRequest.Query), ct)).ToOk();

    private static async Task<Results<Ok<CarrierPicCdDto>, ProblemHttpResult>> GetAsync(
        int carrierId, string picCd, ICarrierPicCdService service, CancellationToken ct) =>
        (await service.GetAsync([carrierId, picCd], ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<CarrierPicCdDto>, ProblemHttpResult>> CreateAsync(
        CreateCarrierPicCdRequest request, ICarrierPicCdService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { carrierId = dto.CarrierId, picCd = dto.PicCd });

    private static async Task<Results<Ok<CarrierPicCdDto>, ProblemHttpResult>> UpdateAsync(
        int carrierId, string picCd, UpdateCarrierPicCdRequest request, ICarrierPicCdService service, CancellationToken ct) =>
        (await service.UpdateAsync([carrierId, picCd], request, ct)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
        int carrierId, string picCd, [FromHeader(Name = "If-Match")] string? ifMatch, ICarrierPicCdService service, CancellationToken ct) =>
        (await service.DeleteAsync([carrierId, picCd], RowVersionHeader.Parse(ifMatch), ct)).ToNoContent();
}
