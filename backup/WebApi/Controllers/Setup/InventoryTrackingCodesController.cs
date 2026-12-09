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

[Route("api/inventory-tracking-codes")]
[Tags("Inventory Tracking Codes")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ProblemJson)]
public sealed class InventoryTrackingCodesController(IGenericService<ProdInvType, ProdInvTypeDto, CreateProdInvTypeRequest, UpdateProdInvTypeRequest> service) : ApiControllerBase
{
    [HttpGet]
    [HasPermission(LegacyMenus.ProdInvType, PermissionLevel.View)]
    [EndpointSummary("List Inventory Tracking Codes (paged; search, sort and filter by field).")]
    [ProducesResponseType<PagedResult<ProdInvTypeDto>>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    public async Task<IActionResult> GetList([FromQuery] ListQuery query, CancellationToken ct) =>
        ToActionResult(await service.GetPageAsync(query.ToPageRequest(Request.Query), ct));

    [HttpGet("{prodInvTypeCd}")]
    [HasPermission(LegacyMenus.ProdInvType, PermissionLevel.View)]
    [EndpointSummary("Get one Inventory Tracking Codes record.")]
    [ProducesResponseType<ProdInvTypeDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> Get(string prodInvTypeCd, CancellationToken ct) =>
        ToActionResult(await service.GetAsync([prodInvTypeCd], ct));

    [HttpPost]
    [HasPermission(LegacyMenus.ProdInvType, PermissionLevel.Update)]
    [EndpointSummary("Create a Inventory Tracking Codes record.")]
    [ProducesResponseType<ProdInvTypeDto>(StatusCodes.Status201Created, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Create(CreateProdInvTypeRequest request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { prodInvTypeCd = result.Value.ProdInvTypeCd }, result.Value)
            : ErrorResult(result.Error);
    }

    [HttpPut("{prodInvTypeCd}")]
    [HasPermission(LegacyMenus.ProdInvType, PermissionLevel.Update)]
    [EndpointSummary("Update a Inventory Tracking Codes record. Send the rowVersion you read; keys cannot change.")]
    [ProducesResponseType<ProdInvTypeDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Update(string prodInvTypeCd, UpdateProdInvTypeRequest request, CancellationToken ct) =>
        ToActionResult(await service.UpdateAsync([prodInvTypeCd], request, ct));
}
