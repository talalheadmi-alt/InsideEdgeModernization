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

[Route("api/zones")]
[Tags("Regions")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ProblemJson)]
public sealed class ZonesController(IGenericService<Zone, ZoneDto, CreateZoneRequest, UpdateZoneRequest> service) : ApiControllerBase
{
    [HttpGet]
    [HasPermission(LegacyMenus.Zone, PermissionLevel.View)]
    [EndpointSummary("List Regions (paged; search, sort and filter by field).")]
    [ProducesResponseType<PagedResult<ZoneDto>>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    public async Task<IActionResult> GetList([FromQuery] ListQuery query, CancellationToken ct) =>
        ToActionResult(await service.GetPageAsync(query.ToPageRequest(Request.Query), ct));

    [HttpGet("{zoneId:int}")]
    [HasPermission(LegacyMenus.Zone, PermissionLevel.View)]
    [EndpointSummary("Get one Regions record.")]
    [ProducesResponseType<ZoneDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> Get(short zoneId, CancellationToken ct) =>
        ToActionResult(await service.GetAsync([zoneId], ct));

    [HttpPost]
    [HasPermission(LegacyMenus.Zone, PermissionLevel.Update)]
    [EndpointSummary("Create a Regions record.")]
    [ProducesResponseType<ZoneDto>(StatusCodes.Status201Created, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Create(CreateZoneRequest request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { zoneId = result.Value.ZoneId }, result.Value)
            : ErrorResult(result.Error);
    }

    [HttpPut("{zoneId:int}")]
    [HasPermission(LegacyMenus.Zone, PermissionLevel.Update)]
    [EndpointSummary("Update a Regions record. Send the rowVersion you read; keys cannot change.")]
    [ProducesResponseType<ZoneDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Update(short zoneId, UpdateZoneRequest request, CancellationToken ct) =>
        ToActionResult(await service.UpdateAsync([zoneId], request, ct));

    [HttpDelete("{zoneId:int}")]
    [HasPermission(LegacyMenus.Zone, PermissionLevel.Update)]
    [EndpointSummary("Deactivate a Regions record (active flag set to N). Send its rowVersion in If-Match.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Delete(short zoneId, [FromHeader(Name = "If-Match")] string? ifMatch, CancellationToken ct) =>
        ToNoContentResult(await service.DeleteAsync([zoneId], ParseRowVersion(ifMatch), ct));
}
