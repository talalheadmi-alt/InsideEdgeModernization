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

[Route("api/compensation-types")]
[Tags("Compensation Types")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ProblemJson)]
public sealed class CompensationTypesController(IGenericService<Compensation, CompensationDto, CreateCompensationRequest, UpdateCompensationRequest> service) : ApiControllerBase
{
    [HttpGet]
    [HasPermission(LegacyMenus.Compensation, PermissionLevel.View)]
    [EndpointSummary("List Compensation Types (paged; search, sort and filter by field).")]
    [ProducesResponseType<PagedResult<CompensationDto>>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    public async Task<IActionResult> GetList([FromQuery] ListQuery query, CancellationToken ct) =>
        ToActionResult(await service.GetPageAsync(query.ToPageRequest(Request.Query), ct));

    [HttpGet("{compCd}")]
    [HasPermission(LegacyMenus.Compensation, PermissionLevel.View)]
    [EndpointSummary("Get one Compensation Types record.")]
    [ProducesResponseType<CompensationDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> Get(string compCd, CancellationToken ct) =>
        ToActionResult(await service.GetAsync([compCd], ct));

    [HttpPost]
    [HasPermission(LegacyMenus.Compensation, PermissionLevel.Update)]
    [EndpointSummary("Create a Compensation Types record.")]
    [ProducesResponseType<CompensationDto>(StatusCodes.Status201Created, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Create(CreateCompensationRequest request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { compCd = result.Value.CompCd }, result.Value)
            : ErrorResult(result.Error);
    }

    [HttpPut("{compCd}")]
    [HasPermission(LegacyMenus.Compensation, PermissionLevel.Update)]
    [EndpointSummary("Update a Compensation Types record. Send the rowVersion you read; keys cannot change.")]
    [ProducesResponseType<CompensationDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Update(string compCd, UpdateCompensationRequest request, CancellationToken ct) =>
        ToActionResult(await service.UpdateAsync([compCd], request, ct));

    [HttpDelete("{compCd}")]
    [HasPermission(LegacyMenus.Compensation, PermissionLevel.Update)]
    [EndpointSummary("Deactivate a Compensation Types record (active flag set to N). Send its rowVersion in If-Match.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Delete(string compCd, [FromHeader(Name = "If-Match")] string? ifMatch, CancellationToken ct) =>
        ToNoContentResult(await service.DeleteAsync([compCd], ParseRowVersion(ifMatch), ct));
}
