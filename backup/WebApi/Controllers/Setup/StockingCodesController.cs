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

[Route("api/stocking-codes")]
[Tags("Stocking Codes")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ProblemJson)]
public sealed class StockingCodesController(IGenericService<StockingStatus, StockingStatusDto, CreateStockingStatusRequest, UpdateStockingStatusRequest> service) : ApiControllerBase
{
    [HttpGet]
    [HasPermission(LegacyMenus.StockingStatus, PermissionLevel.View)]
    [EndpointSummary("List Stocking Codes (paged; search, sort and filter by field).")]
    [ProducesResponseType<PagedResult<StockingStatusDto>>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    public async Task<IActionResult> GetList([FromQuery] ListQuery query, CancellationToken ct) =>
        ToActionResult(await service.GetPageAsync(query.ToPageRequest(Request.Query), ct));

    [HttpGet("{stockingCd}")]
    [HasPermission(LegacyMenus.StockingStatus, PermissionLevel.View)]
    [EndpointSummary("Get one Stocking Codes record.")]
    [ProducesResponseType<StockingStatusDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> Get(string stockingCd, CancellationToken ct) =>
        ToActionResult(await service.GetAsync([stockingCd], ct));

    [HttpPost]
    [HasPermission(LegacyMenus.StockingStatus, PermissionLevel.Update)]
    [EndpointSummary("Create a Stocking Codes record.")]
    [ProducesResponseType<StockingStatusDto>(StatusCodes.Status201Created, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Create(CreateStockingStatusRequest request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { stockingCd = result.Value.StockingCd }, result.Value)
            : ErrorResult(result.Error);
    }

    [HttpPut("{stockingCd}")]
    [HasPermission(LegacyMenus.StockingStatus, PermissionLevel.Update)]
    [EndpointSummary("Update a Stocking Codes record. Send the rowVersion you read; keys cannot change.")]
    [ProducesResponseType<StockingStatusDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Update(string stockingCd, UpdateStockingStatusRequest request, CancellationToken ct) =>
        ToActionResult(await service.UpdateAsync([stockingCd], request, ct));

    [HttpDelete("{stockingCd}")]
    [HasPermission(LegacyMenus.StockingStatus, PermissionLevel.Update)]
    [EndpointSummary("Deactivate a Stocking Codes record (active flag set to N). Send its rowVersion in If-Match.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Delete(string stockingCd, [FromHeader(Name = "If-Match")] string? ifMatch, CancellationToken ct) =>
        ToNoContentResult(await service.DeleteAsync([stockingCd], ParseRowVersion(ifMatch), ct));
}
