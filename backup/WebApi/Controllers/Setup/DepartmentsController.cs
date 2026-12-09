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

[Route("api/departments")]
[Tags("Department Codes")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ProblemJson)]
public sealed class DepartmentsController(IGenericService<Department, DepartmentDto, CreateDepartmentRequest, UpdateDepartmentRequest> service) : ApiControllerBase
{
    [HttpGet]
    [HasPermission(LegacyMenus.Department, PermissionLevel.View)]
    [EndpointSummary("List Department Codes (paged; search, sort and filter by field).")]
    [ProducesResponseType<PagedResult<DepartmentDto>>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    public async Task<IActionResult> GetList([FromQuery] ListQuery query, CancellationToken ct) =>
        ToActionResult(await service.GetPageAsync(query.ToPageRequest(Request.Query), ct));

    [HttpGet("{deptId}")]
    [HasPermission(LegacyMenus.Department, PermissionLevel.View)]
    [EndpointSummary("Get one Department Codes record.")]
    [ProducesResponseType<DepartmentDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> Get(string deptId, CancellationToken ct) =>
        ToActionResult(await service.GetAsync([deptId], ct));

    [HttpPost]
    [HasPermission(LegacyMenus.Department, PermissionLevel.Update)]
    [EndpointSummary("Create a Department Codes record.")]
    [ProducesResponseType<DepartmentDto>(StatusCodes.Status201Created, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Create(CreateDepartmentRequest request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { deptId = result.Value.DeptId }, result.Value)
            : ErrorResult(result.Error);
    }

    [HttpPut("{deptId}")]
    [HasPermission(LegacyMenus.Department, PermissionLevel.Update)]
    [EndpointSummary("Update a Department Codes record. Send the rowVersion you read; keys cannot change.")]
    [ProducesResponseType<DepartmentDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Update(string deptId, UpdateDepartmentRequest request, CancellationToken ct) =>
        ToActionResult(await service.UpdateAsync([deptId], request, ct));

    [HttpDelete("{deptId}")]
    [HasPermission(LegacyMenus.Department, PermissionLevel.Update)]
    [EndpointSummary("Deactivate a Department Codes record (active flag set to N). Send its rowVersion in If-Match.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Delete(string deptId, [FromHeader(Name = "If-Match")] string? ifMatch, CancellationToken ct) =>
        ToNoContentResult(await service.DeleteAsync([deptId], ParseRowVersion(ifMatch), ct));
}
