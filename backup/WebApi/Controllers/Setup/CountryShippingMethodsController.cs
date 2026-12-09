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

[Route("api/country-shipping-methods")]
[Tags("Country Shipping Methods")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ProblemJson)]
public sealed class CountryShippingMethodsController(IGenericService<CountryShipMethod, CountryShipMethodDto, CreateCountryShipMethodRequest, UpdateCountryShipMethodRequest> service) : ApiControllerBase
{
    [HttpGet]
    [HasPermission(LegacyMenus.CountryShipMethod, PermissionLevel.View)]
    [EndpointSummary("List Country Shipping Methods (paged; search, sort and filter by field).")]
    [ProducesResponseType<PagedResult<CountryShipMethodDto>>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    public async Task<IActionResult> GetList([FromQuery] ListQuery query, CancellationToken ct) =>
        ToActionResult(await service.GetPageAsync(query.ToPageRequest(Request.Query), ct));

    [HttpGet("{shipMethodId:int}")]
    [HasPermission(LegacyMenus.CountryShipMethod, PermissionLevel.View)]
    [EndpointSummary("Get one Country Shipping Methods record.")]
    [ProducesResponseType<CountryShipMethodDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> Get(int shipMethodId, CancellationToken ct) =>
        ToActionResult(await service.GetAsync([shipMethodId], ct));

    [HttpPost]
    [HasPermission(LegacyMenus.CountryShipMethod, PermissionLevel.Update)]
    [EndpointSummary("Create a Country Shipping Methods record.")]
    [ProducesResponseType<CountryShipMethodDto>(StatusCodes.Status201Created, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Create(CreateCountryShipMethodRequest request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { shipMethodId = result.Value.ShipMethodId }, result.Value)
            : ErrorResult(result.Error);
    }

    [HttpPut("{shipMethodId:int}")]
    [HasPermission(LegacyMenus.CountryShipMethod, PermissionLevel.Update)]
    [EndpointSummary("Update a Country Shipping Methods record. Send the rowVersion you read; keys cannot change.")]
    [ProducesResponseType<CountryShipMethodDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Update(int shipMethodId, UpdateCountryShipMethodRequest request, CancellationToken ct) =>
        ToActionResult(await service.UpdateAsync([shipMethodId], request, ct));

    [HttpDelete("{shipMethodId:int}")]
    [HasPermission(LegacyMenus.CountryShipMethod, PermissionLevel.Update)]
    [EndpointSummary("Deactivate a Country Shipping Methods record (active flag set to N). Send its rowVersion in If-Match.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Delete(int shipMethodId, [FromHeader(Name = "If-Match")] string? ifMatch, CancellationToken ct) =>
        ToNoContentResult(await service.DeleteAsync([shipMethodId], ParseRowVersion(ifMatch), ct));
}
