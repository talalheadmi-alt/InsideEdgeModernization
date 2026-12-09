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

[Route("api/vendor-types")]
[Tags("Vendor Types")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ProblemJson)]
public sealed class VendorTypesController(IGenericService<VndrType, VndrTypeDto, CreateVndrTypeRequest, UpdateVndrTypeRequest> service) : ApiControllerBase
{
    [HttpGet]
    [HasPermission(LegacyMenus.VndrType, PermissionLevel.View)]
    [EndpointSummary("List Vendor Types (paged; search, sort and filter by field).")]
    [ProducesResponseType<PagedResult<VndrTypeDto>>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    public async Task<IActionResult> GetList([FromQuery] ListQuery query, CancellationToken ct) =>
        ToActionResult(await service.GetPageAsync(query.ToPageRequest(Request.Query), ct));

    [HttpGet("{vndrTypeCd}")]
    [HasPermission(LegacyMenus.VndrType, PermissionLevel.View)]
    [EndpointSummary("Get one Vendor Types record.")]
    [ProducesResponseType<VndrTypeDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> Get(string vndrTypeCd, CancellationToken ct) =>
        ToActionResult(await service.GetAsync([vndrTypeCd], ct));

    [HttpPost]
    [HasPermission(LegacyMenus.VndrType, PermissionLevel.Update)]
    [EndpointSummary("Create a Vendor Types record.")]
    [ProducesResponseType<VndrTypeDto>(StatusCodes.Status201Created, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Create(CreateVndrTypeRequest request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { vndrTypeCd = result.Value.VndrTypeCd }, result.Value)
            : ErrorResult(result.Error);
    }

    [HttpPut("{vndrTypeCd}")]
    [HasPermission(LegacyMenus.VndrType, PermissionLevel.Update)]
    [EndpointSummary("Update a Vendor Types record. Send the rowVersion you read; keys cannot change.")]
    [ProducesResponseType<VndrTypeDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Update(string vndrTypeCd, UpdateVndrTypeRequest request, CancellationToken ct) =>
        ToActionResult(await service.UpdateAsync([vndrTypeCd], request, ct));

    [HttpDelete("{vndrTypeCd}")]
    [HasPermission(LegacyMenus.VndrType, PermissionLevel.Update)]
    [EndpointSummary("Deactivate a Vendor Types record (active flag set to N). Send its rowVersion in If-Match.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Delete(string vndrTypeCd, [FromHeader(Name = "If-Match")] string? ifMatch, CancellationToken ct) =>
        ToNoContentResult(await service.DeleteAsync([vndrTypeCd], ParseRowVersion(ifMatch), ct));
}
