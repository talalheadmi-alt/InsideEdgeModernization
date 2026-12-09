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

[Route("api/ship-via")]
[Tags("Ship Via")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ProblemJson)]
public sealed class ShipViaController(IGenericService<ShipVia, ShipViaDto, CreateShipViaRequest, UpdateShipViaRequest> service) : ApiControllerBase
{
    [HttpGet]
    [HasPermission(LegacyMenus.ShipVia, PermissionLevel.View)]
    [EndpointSummary("List Ship Via (paged; search, sort and filter by field).")]
    [ProducesResponseType<PagedResult<ShipViaDto>>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    public async Task<IActionResult> GetList([FromQuery] ListQuery query, CancellationToken ct) =>
        ToActionResult(await service.GetPageAsync(query.ToPageRequest(Request.Query), ct));

    [HttpGet("{contractCd}/{clientId:int}/{carrierCd}")]
    [HasPermission(LegacyMenus.ShipVia, PermissionLevel.View)]
    [EndpointSummary("Get one Ship Via record.")]
    [ProducesResponseType<ShipViaDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> Get(string contractCd, int clientId, string carrierCd, CancellationToken ct) =>
        ToActionResult(await service.GetAsync([contractCd, clientId, carrierCd], ct));

    [HttpPost]
    [HasPermission(LegacyMenus.ShipVia, PermissionLevel.Update)]
    [EndpointSummary("Create a Ship Via record.")]
    [ProducesResponseType<ShipViaDto>(StatusCodes.Status201Created, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Create(CreateShipViaRequest request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { contractCd = result.Value.ContractCd, clientId = result.Value.ClientId, carrierCd = result.Value.CarrierCd }, result.Value)
            : ErrorResult(result.Error);
    }
}
