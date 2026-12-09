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

[Route("api/shipping-methods")]
[Tags("Shipping Methods")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ProblemJson)]
public sealed class ShippingMethodsController(IGenericService<ShipMethod, ShipMethodDto, CreateShipMethodRequest, UpdateShipMethodRequest> service) : ApiControllerBase
{
    [HttpGet]
    [HasPermission(LegacyMenus.ShipMethod, PermissionLevel.View)]
    [EndpointSummary("List Shipping Methods (paged; search, sort and filter by field).")]
    [ProducesResponseType<PagedResult<ShipMethodDto>>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    public async Task<IActionResult> GetList([FromQuery] ListQuery query, CancellationToken ct) =>
        ToActionResult(await service.GetPageAsync(query.ToPageRequest(Request.Query), ct));

    [HttpGet("{shipCd}")]
    [HasPermission(LegacyMenus.ShipMethod, PermissionLevel.View)]
    [EndpointSummary("Get one Shipping Methods record.")]
    [ProducesResponseType<ShipMethodDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> Get(string shipCd, CancellationToken ct) =>
        ToActionResult(await service.GetAsync([shipCd], ct));

    [HttpPost]
    [HasPermission(LegacyMenus.ShipMethod, PermissionLevel.Update)]
    [EndpointSummary("Create a Shipping Methods record.")]
    [ProducesResponseType<ShipMethodDto>(StatusCodes.Status201Created, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Create(CreateShipMethodRequest request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { shipCd = result.Value.ShipCd }, result.Value)
            : ErrorResult(result.Error);
    }

    [HttpPut("{shipCd}")]
    [HasPermission(LegacyMenus.ShipMethod, PermissionLevel.Update)]
    [EndpointSummary("Update a Shipping Methods record. Send the rowVersion you read; keys cannot change.")]
    [ProducesResponseType<ShipMethodDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Update(string shipCd, UpdateShipMethodRequest request, CancellationToken ct) =>
        ToActionResult(await service.UpdateAsync([shipCd], request, ct));

    [HttpDelete("{shipCd}")]
    [HasPermission(LegacyMenus.ShipMethod, PermissionLevel.Update)]
    [EndpointSummary("Deactivate a Shipping Methods record (active flag set to N). Send its rowVersion in If-Match.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Delete(string shipCd, [FromHeader(Name = "If-Match")] string? ifMatch, CancellationToken ct) =>
        ToNoContentResult(await service.DeleteAsync([shipCd], ParseRowVersion(ifMatch), ct));
}
