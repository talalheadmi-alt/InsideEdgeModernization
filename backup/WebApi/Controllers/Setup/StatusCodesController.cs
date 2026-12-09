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

[Route("api/status-codes")]
[Tags("Status Codes")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ProblemJson)]
public sealed class StatusCodesController(IGenericService<Status, StatusDto, CreateStatusRequest, UpdateStatusRequest> service) : ApiControllerBase
{
    [HttpGet]
    [HasPermission(LegacyMenus.Status, PermissionLevel.View)]
    [EndpointSummary("List Status Codes (paged; search, sort and filter by field).")]
    [ProducesResponseType<PagedResult<StatusDto>>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    public async Task<IActionResult> GetList([FromQuery] ListQuery query, CancellationToken ct) =>
        ToActionResult(await service.GetPageAsync(query.ToPageRequest(Request.Query), ct));

    [HttpGet("{statusCd}/{statusTypeInd}")]
    [HasPermission(LegacyMenus.Status, PermissionLevel.View)]
    [EndpointSummary("Get one Status Codes record.")]
    [ProducesResponseType<StatusDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> Get(string statusCd, string statusTypeInd, CancellationToken ct) =>
        ToActionResult(await service.GetAsync([statusCd, statusTypeInd], ct));

    [HttpPost]
    [HasPermission(LegacyMenus.Status, PermissionLevel.Update)]
    [EndpointSummary("Create a Status Codes record.")]
    [ProducesResponseType<StatusDto>(StatusCodes.Status201Created, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Create(CreateStatusRequest request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { statusCd = result.Value.StatusCd, statusTypeInd = result.Value.StatusTypeInd }, result.Value)
            : ErrorResult(result.Error);
    }

    [HttpPut("{statusCd}/{statusTypeInd}")]
    [HasPermission(LegacyMenus.Status, PermissionLevel.Update)]
    [EndpointSummary("Update a Status Codes record. Send the rowVersion you read; keys cannot change.")]
    [ProducesResponseType<StatusDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Update(string statusCd, string statusTypeInd, UpdateStatusRequest request, CancellationToken ct) =>
        ToActionResult(await service.UpdateAsync([statusCd, statusTypeInd], request, ct));

    [HttpDelete("{statusCd}/{statusTypeInd}")]
    [HasPermission(LegacyMenus.Status, PermissionLevel.Update)]
    [EndpointSummary("Deactivate a Status Codes record (active flag set to N). Send its rowVersion in If-Match.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Delete(string statusCd, string statusTypeInd, [FromHeader(Name = "If-Match")] string? ifMatch, CancellationToken ct) =>
        ToNoContentResult(await service.DeleteAsync([statusCd, statusTypeInd], ParseRowVersion(ifMatch), ct));
}
