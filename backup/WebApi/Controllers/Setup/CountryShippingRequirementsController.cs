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

[Route("api/country-shipping-requirements")]
[Tags("Country Shipping Requirements")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ProblemJson)]
public sealed class CountryShippingRequirementsController(IGenericService<CountryShippingReq, CountryShippingReqDto, CreateCountryShippingReqRequest, UpdateCountryShippingReqRequest> service) : ApiControllerBase
{
    [HttpGet]
    [HasPermission(LegacyMenus.CountryShippingReq, PermissionLevel.View)]
    [EndpointSummary("List Country Shipping Requirements (paged; search, sort and filter by field).")]
    [ProducesResponseType<PagedResult<CountryShippingReqDto>>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    public async Task<IActionResult> GetList([FromQuery] ListQuery query, CancellationToken ct) =>
        ToActionResult(await service.GetPageAsync(query.ToPageRequest(Request.Query), ct));

    [HttpGet("{shippingReqId:int}")]
    [HasPermission(LegacyMenus.CountryShippingReq, PermissionLevel.View)]
    [EndpointSummary("Get one Country Shipping Requirements record.")]
    [ProducesResponseType<CountryShippingReqDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> Get(int shippingReqId, CancellationToken ct) =>
        ToActionResult(await service.GetAsync([shippingReqId], ct));

    [HttpPost]
    [HasPermission(LegacyMenus.CountryShippingReq, PermissionLevel.Update)]
    [EndpointSummary("Create a Country Shipping Requirements record.")]
    [ProducesResponseType<CountryShippingReqDto>(StatusCodes.Status201Created, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Create(CreateCountryShippingReqRequest request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { shippingReqId = result.Value.ShippingReqId }, result.Value)
            : ErrorResult(result.Error);
    }

    [HttpPut("{shippingReqId:int}")]
    [HasPermission(LegacyMenus.CountryShippingReq, PermissionLevel.Update)]
    [EndpointSummary("Update a Country Shipping Requirements record. Send the rowVersion you read; keys cannot change.")]
    [ProducesResponseType<CountryShippingReqDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Update(int shippingReqId, UpdateCountryShippingReqRequest request, CancellationToken ct) =>
        ToActionResult(await service.UpdateAsync([shippingReqId], request, ct));

    [HttpDelete("{shippingReqId:int}")]
    [HasPermission(LegacyMenus.CountryShippingReq, PermissionLevel.Update)]
    [EndpointSummary("Deactivate a Country Shipping Requirements record (active flag set to N). Send its rowVersion in If-Match.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Delete(int shippingReqId, [FromHeader(Name = "If-Match")] string? ifMatch, CancellationToken ct) =>
        ToNoContentResult(await service.DeleteAsync([shippingReqId], ParseRowVersion(ifMatch), ct));
}
