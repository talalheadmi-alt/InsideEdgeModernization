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

[Route("api/appointment-types")]
[Tags("Appointment Types")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ProblemJson)]
public sealed class AppointmentTypesController(IGenericService<ConfirmedApptmt, ConfirmedApptmtDto, CreateConfirmedApptmtRequest, UpdateConfirmedApptmtRequest> service) : ApiControllerBase
{
    [HttpGet]
    [HasPermission(LegacyMenus.ConfirmedApptmt, PermissionLevel.View)]
    [EndpointSummary("List Appointment Types (paged; search, sort and filter by field).")]
    [ProducesResponseType<PagedResult<ConfirmedApptmtDto>>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    public async Task<IActionResult> GetList([FromQuery] ListQuery query, CancellationToken ct) =>
        ToActionResult(await service.GetPageAsync(query.ToPageRequest(Request.Query), ct));

    [HttpGet("{confirmedApptmtInd}")]
    [HasPermission(LegacyMenus.ConfirmedApptmt, PermissionLevel.View)]
    [EndpointSummary("Get one Appointment Types record.")]
    [ProducesResponseType<ConfirmedApptmtDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> Get(string confirmedApptmtInd, CancellationToken ct) =>
        ToActionResult(await service.GetAsync([confirmedApptmtInd], ct));

    [HttpPost]
    [HasPermission(LegacyMenus.ConfirmedApptmt, PermissionLevel.Update)]
    [EndpointSummary("Create a Appointment Types record.")]
    [ProducesResponseType<ConfirmedApptmtDto>(StatusCodes.Status201Created, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Create(CreateConfirmedApptmtRequest request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { confirmedApptmtInd = result.Value.ConfirmedApptmtInd }, result.Value)
            : ErrorResult(result.Error);
    }

    [HttpPut("{confirmedApptmtInd}")]
    [HasPermission(LegacyMenus.ConfirmedApptmt, PermissionLevel.Update)]
    [EndpointSummary("Update a Appointment Types record. Send the rowVersion you read; keys cannot change.")]
    [ProducesResponseType<ConfirmedApptmtDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Update(string confirmedApptmtInd, UpdateConfirmedApptmtRequest request, CancellationToken ct) =>
        ToActionResult(await service.UpdateAsync([confirmedApptmtInd], request, ct));

    [HttpDelete("{confirmedApptmtInd}")]
    [HasPermission(LegacyMenus.ConfirmedApptmt, PermissionLevel.Update)]
    [EndpointSummary("Deactivate a Appointment Types record (active flag set to N). Send its rowVersion in If-Match.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Delete(string confirmedApptmtInd, [FromHeader(Name = "If-Match")] string? ifMatch, CancellationToken ct) =>
        ToNoContentResult(await service.DeleteAsync([confirmedApptmtInd], ParseRowVersion(ifMatch), ct));
}
