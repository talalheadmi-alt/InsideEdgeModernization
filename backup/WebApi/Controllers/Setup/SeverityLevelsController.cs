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

[Route("api/severity-levels")]
[Tags("Severity Levels")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ProblemJson)]
public sealed class SeverityLevelsController(IGenericService<SeverityLevel, SeverityLevelDto, CreateSeverityLevelRequest, UpdateSeverityLevelRequest> service) : ApiControllerBase
{
    [HttpGet]
    [HasPermission(LegacyMenus.SeverityLevel, PermissionLevel.View)]
    [EndpointSummary("List Severity Levels (paged; search, sort and filter by field).")]
    [ProducesResponseType<PagedResult<SeverityLevelDto>>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    public async Task<IActionResult> GetList([FromQuery] ListQuery query, CancellationToken ct) =>
        ToActionResult(await service.GetPageAsync(query.ToPageRequest(Request.Query), ct));

    [HttpGet("{severityLevelId:int}")]
    [HasPermission(LegacyMenus.SeverityLevel, PermissionLevel.View)]
    [EndpointSummary("Get one Severity Levels record.")]
    [ProducesResponseType<SeverityLevelDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> Get(byte severityLevelId, CancellationToken ct) =>
        ToActionResult(await service.GetAsync([severityLevelId], ct));

    [HttpPost]
    [HasPermission(LegacyMenus.SeverityLevel, PermissionLevel.Update)]
    [EndpointSummary("Create a Severity Levels record.")]
    [ProducesResponseType<SeverityLevelDto>(StatusCodes.Status201Created, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Create(CreateSeverityLevelRequest request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { severityLevelId = result.Value.SeverityLevelId }, result.Value)
            : ErrorResult(result.Error);
    }

    [HttpPut("{severityLevelId:int}")]
    [HasPermission(LegacyMenus.SeverityLevel, PermissionLevel.Update)]
    [EndpointSummary("Update a Severity Levels record. Send the rowVersion you read; keys cannot change.")]
    [ProducesResponseType<SeverityLevelDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Update(byte severityLevelId, UpdateSeverityLevelRequest request, CancellationToken ct) =>
        ToActionResult(await service.UpdateAsync([severityLevelId], request, ct));

    [HttpDelete("{severityLevelId:int}")]
    [HasPermission(LegacyMenus.SeverityLevel, PermissionLevel.Update)]
    [EndpointSummary("Deactivate a Severity Levels record (active flag set to N). Send its rowVersion in If-Match.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Delete(byte severityLevelId, [FromHeader(Name = "If-Match")] string? ifMatch, CancellationToken ct) =>
        ToNoContentResult(await service.DeleteAsync([severityLevelId], ParseRowVersion(ifMatch), ct));
}
