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

[Route("api/automated-reports/project-status")]
[Tags("Project Status Report")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ProblemJson)]
public sealed class AutomatedReportsProjectStatusController(IGenericService<CcRptProjectStatus, CcRptProjectStatusDto, CreateCcRptProjectStatusRequest, UpdateCcRptProjectStatusRequest> service) : ApiControllerBase
{
    [HttpGet]
    [HasPermission(LegacyMenus.CcRptProjectStatus, PermissionLevel.View)]
    [EndpointSummary("List Project Status Report (paged; search, sort and filter by field).")]
    [ProducesResponseType<PagedResult<CcRptProjectStatusDto>>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    public async Task<IActionResult> GetList([FromQuery] ListQuery query, CancellationToken ct) =>
        ToActionResult(await service.GetPageAsync(query.ToPageRequest(Request.Query), ct));

    [HttpGet("{recordId:int}")]
    [HasPermission(LegacyMenus.CcRptProjectStatus, PermissionLevel.View)]
    [EndpointSummary("Get one Project Status Report record.")]
    [ProducesResponseType<CcRptProjectStatusDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> Get(int recordId, CancellationToken ct) =>
        ToActionResult(await service.GetAsync([recordId], ct));

    [HttpPost]
    [HasPermission(LegacyMenus.CcRptProjectStatus, PermissionLevel.Update)]
    [EndpointSummary("Create a Project Status Report record.")]
    [ProducesResponseType<CcRptProjectStatusDto>(StatusCodes.Status201Created, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Create(CreateCcRptProjectStatusRequest request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { recordId = result.Value.RecordId }, result.Value)
            : ErrorResult(result.Error);
    }

    [HttpPut("{recordId:int}")]
    [HasPermission(LegacyMenus.CcRptProjectStatus, PermissionLevel.Update)]
    [EndpointSummary("Update a Project Status Report record. Send the rowVersion you read; keys cannot change.")]
    [ProducesResponseType<CcRptProjectStatusDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Update(int recordId, UpdateCcRptProjectStatusRequest request, CancellationToken ct) =>
        ToActionResult(await service.UpdateAsync([recordId], request, ct));

    [HttpDelete("{recordId:int}")]
    [HasPermission(LegacyMenus.CcRptProjectStatus, PermissionLevel.Update)]
    [EndpointSummary("Delete a Project Status Report record. Send its rowVersion in If-Match.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Delete(int recordId, [FromHeader(Name = "If-Match")] string? ifMatch, CancellationToken ct) =>
        ToNoContentResult(await service.DeleteAsync([recordId], ParseRowVersion(ifMatch), ct));
}
