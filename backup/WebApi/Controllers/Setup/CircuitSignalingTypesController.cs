using InsideEdge.Application.Common.Services;
using InsideEdge.Application.Identity;
using InsideEdge.Application.Setup.Contracts;
using InsideEdge.Domain.Identity;
using InsideEdge.Domain.Setup;
using InsideEdge.SharedKernel.Paging;
using InsideEdge.WebApi.Authorization;
using InsideEdge.WebApi.Models;
using Microsoft.AspNetCore.Mvc;

namespace InsideEdge.WebApi.Controllers.Setup;

[Route("api/circuit-signaling-types")]
[Tags("Circuit Signaling Types")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ProblemJson)]
public sealed class CircuitSignalingTypesController(IGenericService<CircuitSignalingType, CircuitSignalingTypeDto, CreateCircuitSignalingTypeRequest, UpdateCircuitSignalingTypeRequest> service) : ApiControllerBase
{
    [HttpGet]
    [HasPermission(LegacyMenus.CircuitSignalingType, PermissionLevel.View)]
    [EndpointSummary("List Circuit Signaling Types (paged; search, sort and filter by field).")]
    [ProducesResponseType<PagedResult<CircuitSignalingTypeDto>>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    public async Task<IActionResult> GetList([FromQuery] ListQuery query, CancellationToken ct) =>
        ToActionResult(await service.GetPageAsync(query.ToPageRequest(Request.Query), ct));

    [HttpGet("{signalingTypeCd}")]
    [HasPermission(LegacyMenus.CircuitSignalingType, PermissionLevel.View)]
    [EndpointSummary("Get one Circuit Signaling Types record.")]
    [ProducesResponseType<CircuitSignalingTypeDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> Get(string signalingTypeCd, CancellationToken ct) =>
        ToActionResult(await service.GetAsync([signalingTypeCd], ct));

    [HttpPost]
    [HasPermission(LegacyMenus.CircuitSignalingType, PermissionLevel.Update)]
    [EndpointSummary("Create a Circuit Signaling Types record.")]
    [ProducesResponseType<CircuitSignalingTypeDto>(StatusCodes.Status201Created, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Create(CreateCircuitSignalingTypeRequest request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { signalingTypeCd = result.Value.SignalingTypeCd }, result.Value)
            : ErrorResult(result.Error);
    }

    [HttpPut("{signalingTypeCd}")]
    [HasPermission(LegacyMenus.CircuitSignalingType, PermissionLevel.Update)]
    [EndpointSummary("Update a Circuit Signaling Types record. Send the rowVersion you read; keys cannot change.")]
    [ProducesResponseType<CircuitSignalingTypeDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Update(string signalingTypeCd, UpdateCircuitSignalingTypeRequest request, CancellationToken ct) =>
        ToActionResult(await service.UpdateAsync([signalingTypeCd], request, ct));

    [HttpDelete("{signalingTypeCd}")]
    [HasPermission(LegacyMenus.CircuitSignalingType, PermissionLevel.Update)]
    [EndpointSummary("Deactivate a Circuit Signaling Types record (active flag set to N). Send its rowVersion in If-Match.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Delete(string signalingTypeCd, [FromHeader(Name = "If-Match")] string? ifMatch, CancellationToken ct) =>
        ToNoContentResult(await service.DeleteAsync([signalingTypeCd], ParseRowVersion(ifMatch), ct));
}
