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

[Route("api/labor-types")]
[Tags("Labor Code Types")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ProblemJson)]
public sealed class LaborTypesController(IGenericService<LaborType, LaborTypeDto, CreateLaborTypeRequest, UpdateLaborTypeRequest> service) : ApiControllerBase
{
    [HttpGet]
    [HasPermission(LegacyMenus.LaborType, PermissionLevel.View)]
    [EndpointSummary("List Labor Code Types (paged; search, sort and filter by field).")]
    [ProducesResponseType<PagedResult<LaborTypeDto>>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    public async Task<IActionResult> GetList([FromQuery] ListQuery query, CancellationToken ct) =>
        ToActionResult(await service.GetPageAsync(query.ToPageRequest(Request.Query), ct));

    [HttpGet("{laborTypeCd}")]
    [HasPermission(LegacyMenus.LaborType, PermissionLevel.View)]
    [EndpointSummary("Get one Labor Code Types record.")]
    [ProducesResponseType<LaborTypeDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> Get(string laborTypeCd, CancellationToken ct) =>
        ToActionResult(await service.GetAsync([laborTypeCd], ct));

    [HttpPost]
    [HasPermission(LegacyMenus.LaborType, PermissionLevel.Update)]
    [EndpointSummary("Create a Labor Code Types record.")]
    [ProducesResponseType<LaborTypeDto>(StatusCodes.Status201Created, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Create(CreateLaborTypeRequest request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { laborTypeCd = result.Value.LaborTypeCd }, result.Value)
            : ErrorResult(result.Error);
    }

    [HttpPut("{laborTypeCd}")]
    [HasPermission(LegacyMenus.LaborType, PermissionLevel.Update)]
    [EndpointSummary("Update a Labor Code Types record. Send the rowVersion you read; keys cannot change.")]
    [ProducesResponseType<LaborTypeDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Update(string laborTypeCd, UpdateLaborTypeRequest request, CancellationToken ct) =>
        ToActionResult(await service.UpdateAsync([laborTypeCd], request, ct));

    [HttpDelete("{laborTypeCd}")]
    [HasPermission(LegacyMenus.LaborType, PermissionLevel.Update)]
    [EndpointSummary("Deactivate a Labor Code Types record (active flag set to N). Send its rowVersion in If-Match.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Delete(string laborTypeCd, [FromHeader(Name = "If-Match")] string? ifMatch, CancellationToken ct) =>
        ToNoContentResult(await service.DeleteAsync([laborTypeCd], ParseRowVersion(ifMatch), ct));
}
