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

[Route("api/employee-phone-types")]
[Tags("Employee Phone Types")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ProblemJson)]
public sealed class EmployeePhoneTypesController(IGenericService<EmpPhoneType, EmpPhoneTypeDto, CreateEmpPhoneTypeRequest, UpdateEmpPhoneTypeRequest> service) : ApiControllerBase
{
    [HttpGet]
    [HasPermission(LegacyMenus.EmpPhoneType, PermissionLevel.View)]
    [EndpointSummary("List Employee Phone Types (paged; search, sort and filter by field).")]
    [ProducesResponseType<PagedResult<EmpPhoneTypeDto>>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    public async Task<IActionResult> GetList([FromQuery] ListQuery query, CancellationToken ct) =>
        ToActionResult(await service.GetPageAsync(query.ToPageRequest(Request.Query), ct));

    [HttpGet("{empPhoneTypeCd}")]
    [HasPermission(LegacyMenus.EmpPhoneType, PermissionLevel.View)]
    [EndpointSummary("Get one Employee Phone Types record.")]
    [ProducesResponseType<EmpPhoneTypeDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> Get(string empPhoneTypeCd, CancellationToken ct) =>
        ToActionResult(await service.GetAsync([empPhoneTypeCd], ct));

    [HttpPost]
    [HasPermission(LegacyMenus.EmpPhoneType, PermissionLevel.Update)]
    [EndpointSummary("Create a Employee Phone Types record.")]
    [ProducesResponseType<EmpPhoneTypeDto>(StatusCodes.Status201Created, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Create(CreateEmpPhoneTypeRequest request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { empPhoneTypeCd = result.Value.EmpPhoneTypeCd }, result.Value)
            : ErrorResult(result.Error);
    }

    [HttpPut("{empPhoneTypeCd}")]
    [HasPermission(LegacyMenus.EmpPhoneType, PermissionLevel.Update)]
    [EndpointSummary("Update a Employee Phone Types record. Send the rowVersion you read; keys cannot change.")]
    [ProducesResponseType<EmpPhoneTypeDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Update(string empPhoneTypeCd, UpdateEmpPhoneTypeRequest request, CancellationToken ct) =>
        ToActionResult(await service.UpdateAsync([empPhoneTypeCd], request, ct));

    [HttpDelete("{empPhoneTypeCd}")]
    [HasPermission(LegacyMenus.EmpPhoneType, PermissionLevel.Update)]
    [EndpointSummary("Deactivate a Employee Phone Types record (active flag set to N). Send its rowVersion in If-Match.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Delete(string empPhoneTypeCd, [FromHeader(Name = "If-Match")] string? ifMatch, CancellationToken ct) =>
        ToNoContentResult(await service.DeleteAsync([empPhoneTypeCd], ParseRowVersion(ifMatch), ct));
}
