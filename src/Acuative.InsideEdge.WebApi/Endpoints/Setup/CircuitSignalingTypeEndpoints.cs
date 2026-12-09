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

internal sealed class CircuitSignalingTypeEndpoints : IEndpointGroup
{
    private const string GetName = "GetCircuitSignalingType";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/circuit-signaling-types")
            .WithTags("Circuit Signaling Types")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetCircuitSignalingTypeList")
            .WithSummary("List Circuit Signaling Types (paged; search, sort and filter by field).")
            .RequirePermission(LegacyMenus.CircuitSignalingType, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{signalingTypeCd}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one Circuit Signaling Types record.")
            .RequirePermission(LegacyMenus.CircuitSignalingType, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateCircuitSignalingType")
            .WithSummary("Create a Circuit Signaling Types record.")
            .RequirePermission(LegacyMenus.CircuitSignalingType, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{signalingTypeCd}", UpdateAsync)
            .WithName("UpdateCircuitSignalingType")
            .WithSummary("Update a Circuit Signaling Types record. Send the rowVersion you read; keys cannot change.")
            .RequirePermission(LegacyMenus.CircuitSignalingType, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("{signalingTypeCd}", DeleteAsync)
            .WithName("DeleteCircuitSignalingType")
            .WithSummary("Deactivate a Circuit Signaling Types record (active flag set to N). Send its rowVersion in If-Match.")
            .RequirePermission(LegacyMenus.CircuitSignalingType, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<PagedResult<CircuitSignalingTypeDto>>, ProblemHttpResult>> GetListAsync(
        [AsParameters] ListQuery query, HttpRequest httpRequest, ICircuitSignalingTypeService service, CancellationToken ct) =>
        (await service.GetPageAsync(query.ToPageRequest(httpRequest.Query), ct)).ToOk();

    private static async Task<Results<Ok<CircuitSignalingTypeDto>, ProblemHttpResult>> GetAsync(
        string signalingTypeCd, ICircuitSignalingTypeService service, CancellationToken ct) =>
        (await service.GetAsync([signalingTypeCd], ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<CircuitSignalingTypeDto>, ProblemHttpResult>> CreateAsync(
        CreateCircuitSignalingTypeRequest request, ICircuitSignalingTypeService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { signalingTypeCd = dto.SignalingTypeCd });

    private static async Task<Results<Ok<CircuitSignalingTypeDto>, ProblemHttpResult>> UpdateAsync(
        string signalingTypeCd, UpdateCircuitSignalingTypeRequest request, ICircuitSignalingTypeService service, CancellationToken ct) =>
        (await service.UpdateAsync([signalingTypeCd], request, ct)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
        string signalingTypeCd, [FromHeader(Name = "If-Match")] string? ifMatch, ICircuitSignalingTypeService service, CancellationToken ct) =>
        (await service.DeleteAsync([signalingTypeCd], RowVersionHeader.Parse(ifMatch), ct)).ToNoContent();
}
