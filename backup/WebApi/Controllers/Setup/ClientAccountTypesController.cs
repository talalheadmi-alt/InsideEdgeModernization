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

[Route("api/client-account-types")]
[Tags("Client Account Types")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ProblemJson)]
public sealed class ClientAccountTypesController(IGenericService<ClientAcctType, ClientAcctTypeDto, CreateClientAcctTypeRequest, UpdateClientAcctTypeRequest> service) : ApiControllerBase
{
    [HttpGet]
    [HasPermission(LegacyMenus.ClientAcctType, PermissionLevel.View)]
    [EndpointSummary("List Client Account Types (paged; search, sort and filter by field).")]
    [ProducesResponseType<PagedResult<ClientAcctTypeDto>>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    public async Task<IActionResult> GetList([FromQuery] ListQuery query, CancellationToken ct) =>
        ToActionResult(await service.GetPageAsync(query.ToPageRequest(Request.Query), ct));

    [HttpGet("{acctTypeCd}")]
    [HasPermission(LegacyMenus.ClientAcctType, PermissionLevel.View)]
    [EndpointSummary("Get one Client Account Types record.")]
    [ProducesResponseType<ClientAcctTypeDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> Get(string acctTypeCd, CancellationToken ct) =>
        ToActionResult(await service.GetAsync([acctTypeCd], ct));

    [HttpPost]
    [HasPermission(LegacyMenus.ClientAcctType, PermissionLevel.Update)]
    [EndpointSummary("Create a Client Account Types record.")]
    [ProducesResponseType<ClientAcctTypeDto>(StatusCodes.Status201Created, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Create(CreateClientAcctTypeRequest request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { acctTypeCd = result.Value.AcctTypeCd }, result.Value)
            : ErrorResult(result.Error);
    }

    [HttpPut("{acctTypeCd}")]
    [HasPermission(LegacyMenus.ClientAcctType, PermissionLevel.Update)]
    [EndpointSummary("Update a Client Account Types record. Send the rowVersion you read; keys cannot change.")]
    [ProducesResponseType<ClientAcctTypeDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Update(string acctTypeCd, UpdateClientAcctTypeRequest request, CancellationToken ct) =>
        ToActionResult(await service.UpdateAsync([acctTypeCd], request, ct));

    [HttpDelete("{acctTypeCd}")]
    [HasPermission(LegacyMenus.ClientAcctType, PermissionLevel.Update)]
    [EndpointSummary("Deactivate a Client Account Types record (active flag set to N). Send its rowVersion in If-Match.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Delete(string acctTypeCd, [FromHeader(Name = "If-Match")] string? ifMatch, CancellationToken ct) =>
        ToNoContentResult(await service.DeleteAsync([acctTypeCd], ParseRowVersion(ifMatch), ct));
}
