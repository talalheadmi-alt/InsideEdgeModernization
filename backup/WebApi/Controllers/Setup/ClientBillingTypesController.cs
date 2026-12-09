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

[Route("api/client-billing-types")]
[Tags("Client Billing Types")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ProblemJson)]
public sealed class ClientBillingTypesController(IGenericService<ClientBillingType, ClientBillingTypeDto, CreateClientBillingTypeRequest, UpdateClientBillingTypeRequest> service) : ApiControllerBase
{
    [HttpGet]
    [HasPermission(LegacyMenus.ClientBillingType, PermissionLevel.View)]
    [EndpointSummary("List Client Billing Types (paged; search, sort and filter by field).")]
    [ProducesResponseType<PagedResult<ClientBillingTypeDto>>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    public async Task<IActionResult> GetList([FromQuery] ListQuery query, CancellationToken ct) =>
        ToActionResult(await service.GetPageAsync(query.ToPageRequest(Request.Query), ct));

    [HttpGet("{billingTypeCd}")]
    [HasPermission(LegacyMenus.ClientBillingType, PermissionLevel.View)]
    [EndpointSummary("Get one Client Billing Types record.")]
    [ProducesResponseType<ClientBillingTypeDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> Get(string billingTypeCd, CancellationToken ct) =>
        ToActionResult(await service.GetAsync([billingTypeCd], ct));

    [HttpPost]
    [HasPermission(LegacyMenus.ClientBillingType, PermissionLevel.Update)]
    [EndpointSummary("Create a Client Billing Types record.")]
    [ProducesResponseType<ClientBillingTypeDto>(StatusCodes.Status201Created, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Create(CreateClientBillingTypeRequest request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { billingTypeCd = result.Value.BillingTypeCd }, result.Value)
            : ErrorResult(result.Error);
    }

    [HttpPut("{billingTypeCd}")]
    [HasPermission(LegacyMenus.ClientBillingType, PermissionLevel.Update)]
    [EndpointSummary("Update a Client Billing Types record. Send the rowVersion you read; keys cannot change.")]
    [ProducesResponseType<ClientBillingTypeDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Update(string billingTypeCd, UpdateClientBillingTypeRequest request, CancellationToken ct) =>
        ToActionResult(await service.UpdateAsync([billingTypeCd], request, ct));

    [HttpDelete("{billingTypeCd}")]
    [HasPermission(LegacyMenus.ClientBillingType, PermissionLevel.Update)]
    [EndpointSummary("Deactivate a Client Billing Types record (active flag set to N). Send its rowVersion in If-Match.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Delete(string billingTypeCd, [FromHeader(Name = "If-Match")] string? ifMatch, CancellationToken ct) =>
        ToNoContentResult(await service.DeleteAsync([billingTypeCd], ParseRowVersion(ifMatch), ct));
}
