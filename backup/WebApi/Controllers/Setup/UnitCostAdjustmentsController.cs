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

[Route("api/unit-cost-adjustments")]
[Tags("Unit Cost Adjustment Codes")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ProblemJson)]
public sealed class UnitCostAdjustmentsController(IGenericService<UnitCostAdj, UnitCostAdjDto, CreateUnitCostAdjRequest, UpdateUnitCostAdjRequest> service) : ApiControllerBase
{
    [HttpGet]
    [HasPermission(LegacyMenus.UnitCostAdj, PermissionLevel.View)]
    [EndpointSummary("List Unit Cost Adjustment Codes (paged; search, sort and filter by field).")]
    [ProducesResponseType<PagedResult<UnitCostAdjDto>>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    public async Task<IActionResult> GetList([FromQuery] ListQuery query, CancellationToken ct) =>
        ToActionResult(await service.GetPageAsync(query.ToPageRequest(Request.Query), ct));

    [HttpGet("{unitCostAdjCd:int}")]
    [HasPermission(LegacyMenus.UnitCostAdj, PermissionLevel.View)]
    [EndpointSummary("Get one Unit Cost Adjustment Codes record.")]
    [ProducesResponseType<UnitCostAdjDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> Get(byte unitCostAdjCd, CancellationToken ct) =>
        ToActionResult(await service.GetAsync([unitCostAdjCd], ct));

    [HttpPost]
    [HasPermission(LegacyMenus.UnitCostAdj, PermissionLevel.Update)]
    [EndpointSummary("Create a Unit Cost Adjustment Codes record.")]
    [ProducesResponseType<UnitCostAdjDto>(StatusCodes.Status201Created, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Create(CreateUnitCostAdjRequest request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { unitCostAdjCd = result.Value.UnitCostAdjCd }, result.Value)
            : ErrorResult(result.Error);
    }

    [HttpPut("{unitCostAdjCd:int}")]
    [HasPermission(LegacyMenus.UnitCostAdj, PermissionLevel.Update)]
    [EndpointSummary("Update a Unit Cost Adjustment Codes record. Send the rowVersion you read; keys cannot change.")]
    [ProducesResponseType<UnitCostAdjDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Update(byte unitCostAdjCd, UpdateUnitCostAdjRequest request, CancellationToken ct) =>
        ToActionResult(await service.UpdateAsync([unitCostAdjCd], request, ct));

    [HttpDelete("{unitCostAdjCd:int}")]
    [HasPermission(LegacyMenus.UnitCostAdj, PermissionLevel.Update)]
    [EndpointSummary("Deactivate a Unit Cost Adjustment Codes record (active flag set to N). Send its rowVersion in If-Match.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Delete(byte unitCostAdjCd, [FromHeader(Name = "If-Match")] string? ifMatch, CancellationToken ct) =>
        ToNoContentResult(await service.DeleteAsync([unitCostAdjCd], ParseRowVersion(ifMatch), ct));
}
