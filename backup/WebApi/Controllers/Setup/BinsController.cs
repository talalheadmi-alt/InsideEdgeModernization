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

[Route("api/bins")]
[Tags("Bins")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ProblemJson)]
public sealed class BinsController(IGenericService<Bin, BinDto, CreateBinRequest, UpdateBinRequest> service) : ApiControllerBase
{
    [HttpGet]
    [HasPermission(LegacyMenus.Bin, PermissionLevel.View)]
    [EndpointSummary("List Bins (paged; search, sort and filter by field).")]
    [ProducesResponseType<PagedResult<BinDto>>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    public async Task<IActionResult> GetList([FromQuery] ListQuery query, CancellationToken ct) =>
        ToActionResult(await service.GetPageAsync(query.ToPageRequest(Request.Query), ct));

    [HttpGet("{rack}/{upright:int}/{shelf}")]
    [HasPermission(LegacyMenus.Bin, PermissionLevel.View)]
    [EndpointSummary("Get one Bins record.")]
    [ProducesResponseType<BinDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> Get(string rack, byte upright, string shelf, CancellationToken ct) =>
        ToActionResult(await service.GetAsync([rack, upright, shelf], ct));

    [HttpPost]
    [HasPermission(LegacyMenus.Bin, PermissionLevel.Update)]
    [EndpointSummary("Create a Bins record.")]
    [ProducesResponseType<BinDto>(StatusCodes.Status201Created, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Create(CreateBinRequest request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { rack = result.Value.Rack, upright = result.Value.Upright, shelf = result.Value.Shelf }, result.Value)
            : ErrorResult(result.Error);
    }

    [HttpPut("{rack}/{upright:int}/{shelf}")]
    [HasPermission(LegacyMenus.Bin, PermissionLevel.Update)]
    [EndpointSummary("Update a Bins record. Send the rowVersion you read; keys cannot change.")]
    [ProducesResponseType<BinDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Update(string rack, byte upright, string shelf, UpdateBinRequest request, CancellationToken ct) =>
        ToActionResult(await service.UpdateAsync([rack, upright, shelf], request, ct));
}
