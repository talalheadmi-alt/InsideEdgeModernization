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

[Route("api/carriers")]
[Tags("Carriers")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ProblemJson)]
public sealed class CarriersController(IGenericService<Carrier, CarrierDto, CreateCarrierRequest, UpdateCarrierRequest> service) : ApiControllerBase
{
    [HttpGet]
    [HasPermission(LegacyMenus.Carrier, PermissionLevel.View)]
    [EndpointSummary("List Carriers (paged; search, sort and filter by field).")]
    [ProducesResponseType<PagedResult<CarrierDto>>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    public async Task<IActionResult> GetList([FromQuery] ListQuery query, CancellationToken ct) =>
        ToActionResult(await service.GetPageAsync(query.ToPageRequest(Request.Query), ct));

    [HttpGet("{carrierId:int}")]
    [HasPermission(LegacyMenus.Carrier, PermissionLevel.View)]
    [EndpointSummary("Get one Carriers record.")]
    [ProducesResponseType<CarrierDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> Get(int carrierId, CancellationToken ct) =>
        ToActionResult(await service.GetAsync([carrierId], ct));

    [HttpPost]
    [HasPermission(LegacyMenus.Carrier, PermissionLevel.Update)]
    [EndpointSummary("Create a Carriers record.")]
    [ProducesResponseType<CarrierDto>(StatusCodes.Status201Created, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Create(CreateCarrierRequest request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { carrierId = result.Value.CarrierId }, result.Value)
            : ErrorResult(result.Error);
    }

    [HttpPut("{carrierId:int}")]
    [HasPermission(LegacyMenus.Carrier, PermissionLevel.Update)]
    [EndpointSummary("Update a Carriers record. Send the rowVersion you read; keys cannot change.")]
    [ProducesResponseType<CarrierDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Update(int carrierId, UpdateCarrierRequest request, CancellationToken ct) =>
        ToActionResult(await service.UpdateAsync([carrierId], request, ct));
}
