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

[Route("api/employee-types")]
[Tags("Employee Types")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ProblemJson)]
public sealed class EmployeeTypesController(IGenericService<EmpType, EmpTypeDto, CreateEmpTypeRequest, UpdateEmpTypeRequest> service) : ApiControllerBase
{
    [HttpGet]
    [HasPermission(LegacyMenus.EmpType, PermissionLevel.View)]
    [EndpointSummary("List Employee Types (paged; search, sort and filter by field).")]
    [ProducesResponseType<PagedResult<EmpTypeDto>>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    public async Task<IActionResult> GetList([FromQuery] ListQuery query, CancellationToken ct) =>
        ToActionResult(await service.GetPageAsync(query.ToPageRequest(Request.Query), ct));

    [HttpGet("{empTypeCd}")]
    [HasPermission(LegacyMenus.EmpType, PermissionLevel.View)]
    [EndpointSummary("Get one Employee Types record.")]
    [ProducesResponseType<EmpTypeDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> Get(string empTypeCd, CancellationToken ct) =>
        ToActionResult(await service.GetAsync([empTypeCd], ct));

    [HttpPost]
    [HasPermission(LegacyMenus.EmpType, PermissionLevel.Update)]
    [EndpointSummary("Create a Employee Types record.")]
    [ProducesResponseType<EmpTypeDto>(StatusCodes.Status201Created, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Create(CreateEmpTypeRequest request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { empTypeCd = result.Value.EmpTypeCd }, result.Value)
            : ErrorResult(result.Error);
    }

    [HttpPut("{empTypeCd}")]
    [HasPermission(LegacyMenus.EmpType, PermissionLevel.Update)]
    [EndpointSummary("Update a Employee Types record. Send the rowVersion you read; keys cannot change.")]
    [ProducesResponseType<EmpTypeDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Update(string empTypeCd, UpdateEmpTypeRequest request, CancellationToken ct) =>
        ToActionResult(await service.UpdateAsync([empTypeCd], request, ct));

    [HttpDelete("{empTypeCd}")]
    [HasPermission(LegacyMenus.EmpType, PermissionLevel.Update)]
    [EndpointSummary("Deactivate a Employee Types record (active flag set to N). Send its rowVersion in If-Match.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Delete(string empTypeCd, [FromHeader(Name = "If-Match")] string? ifMatch, CancellationToken ct) =>
        ToNoContentResult(await service.DeleteAsync([empTypeCd], ParseRowVersion(ifMatch), ct));
}
