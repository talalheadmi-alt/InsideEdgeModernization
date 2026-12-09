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

[Route("api/ship-to-locations")]
[Tags("Ship To Locations")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ProblemJson)]
public sealed class ShipToLocationsController(IGenericService<ShipToLocation, ShipToLocationDto, CreateShipToLocationRequest, UpdateShipToLocationRequest> service) : ApiControllerBase
{
    [HttpGet]
    [HasPermission(LegacyMenus.ShipToLocation, PermissionLevel.View)]
    [EndpointSummary("List Ship To Locations (paged; search, sort and filter by field).")]
    [ProducesResponseType<PagedResult<ShipToLocationDto>>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    public async Task<IActionResult> GetList([FromQuery] ListQuery query, CancellationToken ct) =>
        ToActionResult(await service.GetPageAsync(query.ToPageRequest(Request.Query), ct));

    [HttpGet("{shipToLocationCd}")]
    [HasPermission(LegacyMenus.ShipToLocation, PermissionLevel.View)]
    [EndpointSummary("Get one Ship To Locations record.")]
    [ProducesResponseType<ShipToLocationDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> Get(string shipToLocationCd, CancellationToken ct) =>
        ToActionResult(await service.GetAsync([shipToLocationCd], ct));

    [HttpPost]
    [HasPermission(LegacyMenus.ShipToLocation, PermissionLevel.Update)]
    [EndpointSummary("Create a Ship To Locations record.")]
    [ProducesResponseType<ShipToLocationDto>(StatusCodes.Status201Created, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Create(CreateShipToLocationRequest request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { shipToLocationCd = result.Value.ShipToLocationCd }, result.Value)
            : ErrorResult(result.Error);
    }

    [HttpPut("{shipToLocationCd}")]
    [HasPermission(LegacyMenus.ShipToLocation, PermissionLevel.Update)]
    [EndpointSummary("Update a Ship To Locations record. Send the rowVersion you read; keys cannot change.")]
    [ProducesResponseType<ShipToLocationDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Update(string shipToLocationCd, UpdateShipToLocationRequest request, CancellationToken ct) =>
        ToActionResult(await service.UpdateAsync([shipToLocationCd], request, ct));

    [HttpDelete("{shipToLocationCd}")]
    [HasPermission(LegacyMenus.ShipToLocation, PermissionLevel.Update)]
    [EndpointSummary("Deactivate a Ship To Locations record (active flag set to N). Send its rowVersion in If-Match.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Delete(string shipToLocationCd, [FromHeader(Name = "If-Match")] string? ifMatch, CancellationToken ct) =>
        ToNoContentResult(await service.DeleteAsync([shipToLocationCd], ParseRowVersion(ifMatch), ct));
}
