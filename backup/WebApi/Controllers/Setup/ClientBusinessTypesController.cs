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

[Route("api/client-business-types")]
[Tags("Client Business Types")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ProblemJson)]
public sealed class ClientBusinessTypesController(IGenericService<ClientBusType, ClientBusTypeDto, CreateClientBusTypeRequest, UpdateClientBusTypeRequest> service) : ApiControllerBase
{
    [HttpGet]
    [HasPermission(LegacyMenus.ClientBusType, PermissionLevel.View)]
    [EndpointSummary("List Client Business Types (paged; search, sort and filter by field).")]
    [ProducesResponseType<PagedResult<ClientBusTypeDto>>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    public async Task<IActionResult> GetList([FromQuery] ListQuery query, CancellationToken ct) =>
        ToActionResult(await service.GetPageAsync(query.ToPageRequest(Request.Query), ct));

    [HttpGet("{busTypeCd}")]
    [HasPermission(LegacyMenus.ClientBusType, PermissionLevel.View)]
    [EndpointSummary("Get one Client Business Types record.")]
    [ProducesResponseType<ClientBusTypeDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> Get(string busTypeCd, CancellationToken ct) =>
        ToActionResult(await service.GetAsync([busTypeCd], ct));

    [HttpPost]
    [HasPermission(LegacyMenus.ClientBusType, PermissionLevel.Update)]
    [EndpointSummary("Create a Client Business Types record.")]
    [ProducesResponseType<ClientBusTypeDto>(StatusCodes.Status201Created, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Create(CreateClientBusTypeRequest request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { busTypeCd = result.Value.BusTypeCd }, result.Value)
            : ErrorResult(result.Error);
    }

    [HttpPut("{busTypeCd}")]
    [HasPermission(LegacyMenus.ClientBusType, PermissionLevel.Update)]
    [EndpointSummary("Update a Client Business Types record. Send the rowVersion you read; keys cannot change.")]
    [ProducesResponseType<ClientBusTypeDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Update(string busTypeCd, UpdateClientBusTypeRequest request, CancellationToken ct) =>
        ToActionResult(await service.UpdateAsync([busTypeCd], request, ct));

    [HttpDelete("{busTypeCd}")]
    [HasPermission(LegacyMenus.ClientBusType, PermissionLevel.Update)]
    [EndpointSummary("Deactivate a Client Business Types record (active flag set to N). Send its rowVersion in If-Match.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Delete(string busTypeCd, [FromHeader(Name = "If-Match")] string? ifMatch, CancellationToken ct) =>
        ToNoContentResult(await service.DeleteAsync([busTypeCd], ParseRowVersion(ifMatch), ct));
}
