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

[Route("api/offices")]
[Tags("Office Codes")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ProblemJson)]
public sealed class OfficesController(IGenericService<Office, OfficeDto, CreateOfficeRequest, UpdateOfficeRequest> service) : ApiControllerBase
{
    [HttpGet]
    [HasPermission(LegacyMenus.Office, PermissionLevel.View)]
    [EndpointSummary("List Office Codes (paged; search, sort and filter by field).")]
    [ProducesResponseType<PagedResult<OfficeDto>>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    public async Task<IActionResult> GetList([FromQuery] ListQuery query, CancellationToken ct) =>
        ToActionResult(await service.GetPageAsync(query.ToPageRequest(Request.Query), ct));

    [HttpGet("{officeCd}")]
    [HasPermission(LegacyMenus.Office, PermissionLevel.View)]
    [EndpointSummary("Get one Office Codes record.")]
    [ProducesResponseType<OfficeDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> Get(string officeCd, CancellationToken ct) =>
        ToActionResult(await service.GetAsync([officeCd], ct));

    [HttpPost]
    [HasPermission(LegacyMenus.Office, PermissionLevel.Update)]
    [EndpointSummary("Create a Office Codes record.")]
    [ProducesResponseType<OfficeDto>(StatusCodes.Status201Created, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Create(CreateOfficeRequest request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { officeCd = result.Value.OfficeCd }, result.Value)
            : ErrorResult(result.Error);
    }

    [HttpPut("{officeCd}")]
    [HasPermission(LegacyMenus.Office, PermissionLevel.Update)]
    [EndpointSummary("Update a Office Codes record. Send the rowVersion you read; keys cannot change.")]
    [ProducesResponseType<OfficeDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Update(string officeCd, UpdateOfficeRequest request, CancellationToken ct) =>
        ToActionResult(await service.UpdateAsync([officeCd], request, ct));

    [HttpDelete("{officeCd}")]
    [HasPermission(LegacyMenus.Office, PermissionLevel.Update)]
    [EndpointSummary("Deactivate a Office Codes record (active flag set to N). Send its rowVersion in If-Match.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Delete(string officeCd, [FromHeader(Name = "If-Match")] string? ifMatch, CancellationToken ct) =>
        ToNoContentResult(await service.DeleteAsync([officeCd], ParseRowVersion(ifMatch), ct));
}
