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

[Route("api/states")]
[Tags("State Codes")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ProblemJson)]
public sealed class StatesController(IGenericService<State, StateDto, CreateStateRequest, UpdateStateRequest> service) : ApiControllerBase
{
    [HttpGet]
    [HasPermission(LegacyMenus.State, PermissionLevel.View)]
    [EndpointSummary("List State Codes (paged; search, sort and filter by field).")]
    [ProducesResponseType<PagedResult<StateDto>>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    public async Task<IActionResult> GetList([FromQuery] ListQuery query, CancellationToken ct) =>
        ToActionResult(await service.GetPageAsync(query.ToPageRequest(Request.Query), ct));

    [HttpGet("{stateCode}")]
    [HasPermission(LegacyMenus.State, PermissionLevel.View)]
    [EndpointSummary("Get one State Codes record.")]
    [ProducesResponseType<StateDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> Get(string stateCode, CancellationToken ct) =>
        ToActionResult(await service.GetAsync([stateCode], ct));

    [HttpPost]
    [HasPermission(LegacyMenus.State, PermissionLevel.Update)]
    [EndpointSummary("Create a State Codes record.")]
    [ProducesResponseType<StateDto>(StatusCodes.Status201Created, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Create(CreateStateRequest request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { stateCode = result.Value.StateCode }, result.Value)
            : ErrorResult(result.Error);
    }

    [HttpPut("{stateCode}")]
    [HasPermission(LegacyMenus.State, PermissionLevel.Update)]
    [EndpointSummary("Update a State Codes record. Send the rowVersion you read; keys cannot change.")]
    [ProducesResponseType<StateDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Update(string stateCode, UpdateStateRequest request, CancellationToken ct) =>
        ToActionResult(await service.UpdateAsync([stateCode], request, ct));

    [HttpDelete("{stateCode}")]
    [HasPermission(LegacyMenus.State, PermissionLevel.Update)]
    [EndpointSummary("Deactivate a State Codes record (active flag set to N). Send its rowVersion in If-Match.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Delete(string stateCode, [FromHeader(Name = "If-Match")] string? ifMatch, CancellationToken ct) =>
        ToNoContentResult(await service.DeleteAsync([stateCode], ParseRowVersion(ifMatch), ct));
}
