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

[Route("api/employee-skills")]
[Tags("Employee Skill Codes")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ProblemJson)]
public sealed class EmployeeSkillsController(IGenericService<EmpSkillSet, EmpSkillSetDto, CreateEmpSkillSetRequest, UpdateEmpSkillSetRequest> service) : ApiControllerBase
{
    [HttpGet]
    [HasPermission(LegacyMenus.EmpSkillSet, PermissionLevel.View)]
    [EndpointSummary("List Employee Skill Codes (paged; search, sort and filter by field).")]
    [ProducesResponseType<PagedResult<EmpSkillSetDto>>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    public async Task<IActionResult> GetList([FromQuery] ListQuery query, CancellationToken ct) =>
        ToActionResult(await service.GetPageAsync(query.ToPageRequest(Request.Query), ct));

    [HttpGet("{empSkillCd}")]
    [HasPermission(LegacyMenus.EmpSkillSet, PermissionLevel.View)]
    [EndpointSummary("Get one Employee Skill Codes record.")]
    [ProducesResponseType<EmpSkillSetDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> Get(string empSkillCd, CancellationToken ct) =>
        ToActionResult(await service.GetAsync([empSkillCd], ct));

    [HttpPost]
    [HasPermission(LegacyMenus.EmpSkillSet, PermissionLevel.Update)]
    [EndpointSummary("Create a Employee Skill Codes record.")]
    [ProducesResponseType<EmpSkillSetDto>(StatusCodes.Status201Created, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Create(CreateEmpSkillSetRequest request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { empSkillCd = result.Value.EmpSkillCd }, result.Value)
            : ErrorResult(result.Error);
    }

    [HttpPut("{empSkillCd}")]
    [HasPermission(LegacyMenus.EmpSkillSet, PermissionLevel.Update)]
    [EndpointSummary("Update a Employee Skill Codes record. Send the rowVersion you read; keys cannot change.")]
    [ProducesResponseType<EmpSkillSetDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Update(string empSkillCd, UpdateEmpSkillSetRequest request, CancellationToken ct) =>
        ToActionResult(await service.UpdateAsync([empSkillCd], request, ct));

    [HttpDelete("{empSkillCd}")]
    [HasPermission(LegacyMenus.EmpSkillSet, PermissionLevel.Update)]
    [EndpointSummary("Deactivate a Employee Skill Codes record (active flag set to N). Send its rowVersion in If-Match.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Delete(string empSkillCd, [FromHeader(Name = "If-Match")] string? ifMatch, CancellationToken ct) =>
        ToNoContentResult(await service.DeleteAsync([empSkillCd], ParseRowVersion(ifMatch), ct));
}
