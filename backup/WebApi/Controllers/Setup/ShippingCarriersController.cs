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

[Route("api/shipping-carriers")]
[Tags("Shipping Carriers")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ProblemJson)]
public sealed class ShippingCarriersController(IGenericService<ShipCarrier, ShipCarrierDto, CreateShipCarrierRequest, UpdateShipCarrierRequest> service) : ApiControllerBase
{
    [HttpGet]
    [HasPermission(LegacyMenus.ShipCarrier, PermissionLevel.View)]
    [EndpointSummary("List Shipping Carriers (paged; search, sort and filter by field).")]
    [ProducesResponseType<PagedResult<ShipCarrierDto>>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    public async Task<IActionResult> GetList([FromQuery] ListQuery query, CancellationToken ct) =>
        ToActionResult(await service.GetPageAsync(query.ToPageRequest(Request.Query), ct));

    [HttpGet("{carrierCd}")]
    [HasPermission(LegacyMenus.ShipCarrier, PermissionLevel.View)]
    [EndpointSummary("Get one Shipping Carriers record.")]
    [ProducesResponseType<ShipCarrierDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> Get(string carrierCd, CancellationToken ct) =>
        ToActionResult(await service.GetAsync([carrierCd], ct));

    [HttpPost]
    [HasPermission(LegacyMenus.ShipCarrier, PermissionLevel.Update)]
    [EndpointSummary("Create a Shipping Carriers record.")]
    [ProducesResponseType<ShipCarrierDto>(StatusCodes.Status201Created, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Create(CreateShipCarrierRequest request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { carrierCd = result.Value.CarrierCd }, result.Value)
            : ErrorResult(result.Error);
    }

    [HttpPut("{carrierCd}")]
    [HasPermission(LegacyMenus.ShipCarrier, PermissionLevel.Update)]
    [EndpointSummary("Update a Shipping Carriers record. Send the rowVersion you read; keys cannot change.")]
    [ProducesResponseType<ShipCarrierDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Update(string carrierCd, UpdateShipCarrierRequest request, CancellationToken ct) =>
        ToActionResult(await service.UpdateAsync([carrierCd], request, ct));

    [HttpDelete("{carrierCd}")]
    [HasPermission(LegacyMenus.ShipCarrier, PermissionLevel.Update)]
    [EndpointSummary("Deactivate a Shipping Carriers record (active flag set to N). Send its rowVersion in If-Match.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Delete(string carrierCd, [FromHeader(Name = "If-Match")] string? ifMatch, CancellationToken ct) =>
        ToNoContentResult(await service.DeleteAsync([carrierCd], ParseRowVersion(ifMatch), ct));
}
