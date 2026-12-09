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

[Route("api/activity-types")]
[Tags("Private Activity Types")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ProblemJson)]
public sealed class ActivityTypesController(IGenericService<SchedActivityType, SchedActivityTypeDto, CreateSchedActivityTypeRequest, UpdateSchedActivityTypeRequest> service) : ApiControllerBase
{
    [HttpGet]
    [HasPermission(LegacyMenus.SchedActivityType, PermissionLevel.View)]
    [EndpointSummary("List Private Activity Types (paged; search, sort and filter by field).")]
    [ProducesResponseType<PagedResult<SchedActivityTypeDto>>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    public async Task<IActionResult> GetList([FromQuery] ListQuery query, CancellationToken ct) =>
        ToActionResult(await service.GetPageAsync(query.ToPageRequest(Request.Query), ct));

    [HttpGet("{activityType}")]
    [HasPermission(LegacyMenus.SchedActivityType, PermissionLevel.View)]
    [EndpointSummary("Get one Private Activity Types record.")]
    [ProducesResponseType<SchedActivityTypeDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> Get(string activityType, CancellationToken ct) =>
        ToActionResult(await service.GetAsync([activityType], ct));

    [HttpPost]
    [HasPermission(LegacyMenus.SchedActivityType, PermissionLevel.Update)]
    [EndpointSummary("Create a Private Activity Types record.")]
    [ProducesResponseType<SchedActivityTypeDto>(StatusCodes.Status201Created, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Create(CreateSchedActivityTypeRequest request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { activityType = result.Value.ActivityType }, result.Value)
            : ErrorResult(result.Error);
    }

    [HttpPut("{activityType}")]
    [HasPermission(LegacyMenus.SchedActivityType, PermissionLevel.Update)]
    [EndpointSummary("Update a Private Activity Types record. Send the rowVersion you read; keys cannot change.")]
    [ProducesResponseType<SchedActivityTypeDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Update(string activityType, UpdateSchedActivityTypeRequest request, CancellationToken ct) =>
        ToActionResult(await service.UpdateAsync([activityType], request, ct));

    [HttpDelete("{activityType}")]
    [HasPermission(LegacyMenus.SchedActivityType, PermissionLevel.Update)]
    [EndpointSummary("Deactivate a Private Activity Types record (active flag set to N). Send its rowVersion in If-Match.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Delete(string activityType, [FromHeader(Name = "If-Match")] string? ifMatch, CancellationToken ct) =>
        ToNoContentResult(await service.DeleteAsync([activityType], ParseRowVersion(ifMatch), ct));
}
