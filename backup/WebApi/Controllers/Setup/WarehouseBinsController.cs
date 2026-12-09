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

[Route("api/warehouse-bins")]
[Tags("Warehouse Bin Locations")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ProblemJson)]
public sealed class WarehouseBinsController(IGenericService<WhseBin, WhseBinDto, CreateWhseBinRequest, UpdateWhseBinRequest> service) : ApiControllerBase
{
    [HttpGet]
    [HasPermission(LegacyMenus.WhseBin, PermissionLevel.View)]
    [EndpointSummary("List Warehouse Bin Locations (paged; search, sort and filter by field).")]
    [ProducesResponseType<PagedResult<WhseBinDto>>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    public async Task<IActionResult> GetList([FromQuery] ListQuery query, CancellationToken ct) =>
        ToActionResult(await service.GetPageAsync(query.ToPageRequest(Request.Query), ct));

    [HttpGet("{whseId:int}/{rack}/{upright:int}/{shelf}")]
    [HasPermission(LegacyMenus.WhseBin, PermissionLevel.View)]
    [EndpointSummary("Get one Warehouse Bin Locations record.")]
    [ProducesResponseType<WhseBinDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> Get(int whseId, string rack, byte upright, string shelf, CancellationToken ct) =>
        ToActionResult(await service.GetAsync([whseId, rack, upright, shelf], ct));

    [HttpPost]
    [HasPermission(LegacyMenus.WhseBin, PermissionLevel.Update)]
    [EndpointSummary("Create a Warehouse Bin Locations record.")]
    [ProducesResponseType<WhseBinDto>(StatusCodes.Status201Created, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Create(CreateWhseBinRequest request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { whseId = result.Value.WhseId, rack = result.Value.Rack, upright = result.Value.Upright, shelf = result.Value.Shelf }, result.Value)
            : ErrorResult(result.Error);
    }

    [HttpPut("{whseId:int}/{rack}/{upright:int}/{shelf}")]
    [HasPermission(LegacyMenus.WhseBin, PermissionLevel.Update)]
    [EndpointSummary("Update a Warehouse Bin Locations record. Send the rowVersion you read; keys cannot change.")]
    [ProducesResponseType<WhseBinDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Update(int whseId, string rack, byte upright, string shelf, UpdateWhseBinRequest request, CancellationToken ct) =>
        ToActionResult(await service.UpdateAsync([whseId, rack, upright, shelf], request, ct));

    [HttpDelete("{whseId:int}/{rack}/{upright:int}/{shelf}")]
    [HasPermission(LegacyMenus.WhseBin, PermissionLevel.Update)]
    [EndpointSummary("Deactivate a Warehouse Bin Locations record (active flag set to N). Send its rowVersion in If-Match.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Delete(int whseId, string rack, byte upright, string shelf, [FromHeader(Name = "If-Match")] string? ifMatch, CancellationToken ct) =>
        ToNoContentResult(await service.DeleteAsync([whseId, rack, upright, shelf], ParseRowVersion(ifMatch), ct));
}
