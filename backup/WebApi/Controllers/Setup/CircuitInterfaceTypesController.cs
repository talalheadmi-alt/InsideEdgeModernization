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

[Route("api/circuit-interface-types")]
[Tags("Circuit Interface Types")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ProblemJson)]
public sealed class CircuitInterfaceTypesController(IGenericService<CircuitInterfaceType, CircuitInterfaceTypeDto, CreateCircuitInterfaceTypeRequest, UpdateCircuitInterfaceTypeRequest> service) : ApiControllerBase
{
    [HttpGet]
    [HasPermission(LegacyMenus.CircuitInterfaceType, PermissionLevel.View)]
    [EndpointSummary("List Circuit Interface Types (paged; search, sort and filter by field).")]
    [ProducesResponseType<PagedResult<CircuitInterfaceTypeDto>>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    public async Task<IActionResult> GetList([FromQuery] ListQuery query, CancellationToken ct) =>
        ToActionResult(await service.GetPageAsync(query.ToPageRequest(Request.Query), ct));

    [HttpGet("{connectorTypeCd}/{interfaceTypeCd}")]
    [HasPermission(LegacyMenus.CircuitInterfaceType, PermissionLevel.View)]
    [EndpointSummary("Get one Circuit Interface Types record.")]
    [ProducesResponseType<CircuitInterfaceTypeDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> Get(string connectorTypeCd, string interfaceTypeCd, CancellationToken ct) =>
        ToActionResult(await service.GetAsync([connectorTypeCd, interfaceTypeCd], ct));

    [HttpPost]
    [HasPermission(LegacyMenus.CircuitInterfaceType, PermissionLevel.Update)]
    [EndpointSummary("Create a Circuit Interface Types record.")]
    [ProducesResponseType<CircuitInterfaceTypeDto>(StatusCodes.Status201Created, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Create(CreateCircuitInterfaceTypeRequest request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { connectorTypeCd = result.Value.ConnectorTypeCd, interfaceTypeCd = result.Value.InterfaceTypeCd }, result.Value)
            : ErrorResult(result.Error);
    }

    [HttpPut("{connectorTypeCd}/{interfaceTypeCd}")]
    [HasPermission(LegacyMenus.CircuitInterfaceType, PermissionLevel.Update)]
    [EndpointSummary("Update a Circuit Interface Types record. Send the rowVersion you read; keys cannot change.")]
    [ProducesResponseType<CircuitInterfaceTypeDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Update(string connectorTypeCd, string interfaceTypeCd, UpdateCircuitInterfaceTypeRequest request, CancellationToken ct) =>
        ToActionResult(await service.UpdateAsync([connectorTypeCd, interfaceTypeCd], request, ct));

    [HttpDelete("{connectorTypeCd}/{interfaceTypeCd}")]
    [HasPermission(LegacyMenus.CircuitInterfaceType, PermissionLevel.Update)]
    [EndpointSummary("Deactivate a Circuit Interface Types record (active flag set to N). Send its rowVersion in If-Match.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Delete(string connectorTypeCd, string interfaceTypeCd, [FromHeader(Name = "If-Match")] string? ifMatch, CancellationToken ct) =>
        ToNoContentResult(await service.DeleteAsync([connectorTypeCd, interfaceTypeCd], ParseRowVersion(ifMatch), ct));
}
