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

[Route("api/employee-titles")]
[Tags("Employee Title Codes")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ProblemJson)]
public sealed class EmployeeTitlesController(IGenericService<EmpTitle, EmpTitleDto, CreateEmpTitleRequest, UpdateEmpTitleRequest> service) : ApiControllerBase
{
    [HttpGet]
    [HasPermission(LegacyMenus.EmpTitle, PermissionLevel.View)]
    [EndpointSummary("List Employee Title Codes (paged; search, sort and filter by field).")]
    [ProducesResponseType<PagedResult<EmpTitleDto>>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    public async Task<IActionResult> GetList([FromQuery] ListQuery query, CancellationToken ct) =>
        ToActionResult(await service.GetPageAsync(query.ToPageRequest(Request.Query), ct));

    [HttpGet("{empTitleCd}")]
    [HasPermission(LegacyMenus.EmpTitle, PermissionLevel.View)]
    [EndpointSummary("Get one Employee Title Codes record.")]
    [ProducesResponseType<EmpTitleDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> Get(string empTitleCd, CancellationToken ct) =>
        ToActionResult(await service.GetAsync([empTitleCd], ct));

    [HttpPost]
    [HasPermission(LegacyMenus.EmpTitle, PermissionLevel.Update)]
    [EndpointSummary("Create a Employee Title Codes record.")]
    [ProducesResponseType<EmpTitleDto>(StatusCodes.Status201Created, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Create(CreateEmpTitleRequest request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { empTitleCd = result.Value.EmpTitleCd }, result.Value)
            : ErrorResult(result.Error);
    }

    [HttpPut("{empTitleCd}")]
    [HasPermission(LegacyMenus.EmpTitle, PermissionLevel.Update)]
    [EndpointSummary("Update a Employee Title Codes record. Send the rowVersion you read; keys cannot change.")]
    [ProducesResponseType<EmpTitleDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Update(string empTitleCd, UpdateEmpTitleRequest request, CancellationToken ct) =>
        ToActionResult(await service.UpdateAsync([empTitleCd], request, ct));

    [HttpDelete("{empTitleCd}")]
    [HasPermission(LegacyMenus.EmpTitle, PermissionLevel.Update)]
    [EndpointSummary("Deactivate a Employee Title Codes record (active flag set to N). Send its rowVersion in If-Match.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Delete(string empTitleCd, [FromHeader(Name = "If-Match")] string? ifMatch, CancellationToken ct) =>
        ToNoContentResult(await service.DeleteAsync([empTitleCd], ParseRowVersion(ifMatch), ct));
}
