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

[Route("api/countries")]
[Tags("Country Codes")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ProblemJson)]
public sealed class CountriesController(IGenericService<Country, CountryDto, CreateCountryRequest, UpdateCountryRequest> service) : ApiControllerBase
{
    [HttpGet]
    [HasPermission(LegacyMenus.Country, PermissionLevel.View)]
    [EndpointSummary("List Country Codes (paged; search, sort and filter by field).")]
    [ProducesResponseType<PagedResult<CountryDto>>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    public async Task<IActionResult> GetList([FromQuery] ListQuery query, CancellationToken ct) =>
        ToActionResult(await service.GetPageAsync(query.ToPageRequest(Request.Query), ct));

    [HttpGet("{countryCode}")]
    [HasPermission(LegacyMenus.Country, PermissionLevel.View)]
    [EndpointSummary("Get one Country Codes record.")]
    [ProducesResponseType<CountryDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> Get(string countryCode, CancellationToken ct) =>
        ToActionResult(await service.GetAsync([countryCode], ct));

    [HttpPost]
    [HasPermission(LegacyMenus.Country, PermissionLevel.Update)]
    [EndpointSummary("Create a Country Codes record.")]
    [ProducesResponseType<CountryDto>(StatusCodes.Status201Created, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Create(CreateCountryRequest request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { countryCode = result.Value.CountryCode }, result.Value)
            : ErrorResult(result.Error);
    }

    [HttpPut("{countryCode}")]
    [HasPermission(LegacyMenus.Country, PermissionLevel.Update)]
    [EndpointSummary("Update a Country Codes record. Send the rowVersion you read; keys cannot change.")]
    [ProducesResponseType<CountryDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Update(string countryCode, UpdateCountryRequest request, CancellationToken ct) =>
        ToActionResult(await service.UpdateAsync([countryCode], request, ct));

    [HttpDelete("{countryCode}")]
    [HasPermission(LegacyMenus.Country, PermissionLevel.Update)]
    [EndpointSummary("Deactivate a Country Codes record (active flag set to N). Send its rowVersion in If-Match.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Delete(string countryCode, [FromHeader(Name = "If-Match")] string? ifMatch, CancellationToken ct) =>
        ToNoContentResult(await service.DeleteAsync([countryCode], ParseRowVersion(ifMatch), ct));
}
