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

[Route("api/equipment-mountings")]
[Tags("Equipment Mounting")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ProblemJson)]
public sealed class EquipmentMountingsController(IGenericService<EquipMounting, EquipMountingDto, CreateEquipMountingRequest, UpdateEquipMountingRequest> service) : ApiControllerBase
{
    [HttpGet]
    [HasPermission(LegacyMenus.EquipMounting, PermissionLevel.View)]
    [EndpointSummary("List Equipment Mounting (paged; search, sort and filter by field).")]
    [ProducesResponseType<PagedResult<EquipMountingDto>>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    public async Task<IActionResult> GetList([FromQuery] ListQuery query, CancellationToken ct) =>
        ToActionResult(await service.GetPageAsync(query.ToPageRequest(Request.Query), ct));

    [HttpGet("{equipMountingCd}")]
    [HasPermission(LegacyMenus.EquipMounting, PermissionLevel.View)]
    [EndpointSummary("Get one Equipment Mounting record.")]
    [ProducesResponseType<EquipMountingDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> Get(string equipMountingCd, CancellationToken ct) =>
        ToActionResult(await service.GetAsync([equipMountingCd], ct));

    [HttpPost]
    [HasPermission(LegacyMenus.EquipMounting, PermissionLevel.Update)]
    [EndpointSummary("Create a Equipment Mounting record.")]
    [ProducesResponseType<EquipMountingDto>(StatusCodes.Status201Created, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Create(CreateEquipMountingRequest request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { equipMountingCd = result.Value.EquipMountingCd }, result.Value)
            : ErrorResult(result.Error);
    }

    [HttpPut("{equipMountingCd}")]
    [HasPermission(LegacyMenus.EquipMounting, PermissionLevel.Update)]
    [EndpointSummary("Update a Equipment Mounting record. Send the rowVersion you read; keys cannot change.")]
    [ProducesResponseType<EquipMountingDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Update(string equipMountingCd, UpdateEquipMountingRequest request, CancellationToken ct) =>
        ToActionResult(await service.UpdateAsync([equipMountingCd], request, ct));
}
