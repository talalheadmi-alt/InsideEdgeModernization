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

internal sealed class ZoneEndpoints : IEndpointGroup
{
    private const string GetName = "GetZone";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/zones")
            .WithTags("Regions")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetZoneList")
            .WithSummary("List Regions (paged; search, sort and filter by field).")
            .RequirePermission(LegacyMenus.Zone, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{zoneId:int}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one Regions record.")
            .RequirePermission(LegacyMenus.Zone, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateZone")
            .WithSummary("Create a Regions record.")
            .RequirePermission(LegacyMenus.Zone, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{zoneId:int}", UpdateAsync)
            .WithName("UpdateZone")
            .WithSummary("Update a Regions record. Send the rowVersion you read; keys cannot change.")
            .RequirePermission(LegacyMenus.Zone, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("{zoneId:int}", DeleteAsync)
            .WithName("DeleteZone")
            .WithSummary("Deactivate a Regions record (active flag set to N). Send its rowVersion in If-Match.")
            .RequirePermission(LegacyMenus.Zone, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<PagedResult<ZoneDto>>, ProblemHttpResult>> GetListAsync(
        [AsParameters] ListQuery query, HttpRequest httpRequest, IZoneService service, CancellationToken ct) =>
        (await service.GetPageAsync(query.ToPageRequest(httpRequest.Query), ct)).ToOk();

    private static async Task<Results<Ok<ZoneDto>, ProblemHttpResult>> GetAsync(
        short zoneId, IZoneService service, CancellationToken ct) =>
        (await service.GetAsync([zoneId], ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<ZoneDto>, ProblemHttpResult>> CreateAsync(
        CreateZoneRequest request, IZoneService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { zoneId = dto.ZoneId });

    private static async Task<Results<Ok<ZoneDto>, ProblemHttpResult>> UpdateAsync(
        short zoneId, UpdateZoneRequest request, IZoneService service, CancellationToken ct) =>
        (await service.UpdateAsync([zoneId], request, ct)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
        short zoneId, [FromHeader(Name = "If-Match")] string? ifMatch, IZoneService service, CancellationToken ct) =>
        (await service.DeleteAsync([zoneId], RowVersionHeader.Parse(ifMatch), ct)).ToNoContent();
}
