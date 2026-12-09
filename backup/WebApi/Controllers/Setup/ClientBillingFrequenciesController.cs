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

[Route("api/client-billing-frequencies")]
[Tags("Client Billing Frequency")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ProblemJson)]
public sealed class ClientBillingFrequenciesController(IGenericService<ClientBillingFreq, ClientBillingFreqDto, CreateClientBillingFreqRequest, UpdateClientBillingFreqRequest> service) : ApiControllerBase
{
    [HttpGet]
    [HasPermission(LegacyMenus.ClientBillingFreq, PermissionLevel.View)]
    [EndpointSummary("List Client Billing Frequency (paged; search, sort and filter by field).")]
    [ProducesResponseType<PagedResult<ClientBillingFreqDto>>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    public async Task<IActionResult> GetList([FromQuery] ListQuery query, CancellationToken ct) =>
        ToActionResult(await service.GetPageAsync(query.ToPageRequest(Request.Query), ct));

    [HttpGet("{billingFreq}")]
    [HasPermission(LegacyMenus.ClientBillingFreq, PermissionLevel.View)]
    [EndpointSummary("Get one Client Billing Frequency record.")]
    [ProducesResponseType<ClientBillingFreqDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> Get(string billingFreq, CancellationToken ct) =>
        ToActionResult(await service.GetAsync([billingFreq], ct));

    [HttpPost]
    [HasPermission(LegacyMenus.ClientBillingFreq, PermissionLevel.Update)]
    [EndpointSummary("Create a Client Billing Frequency record.")]
    [ProducesResponseType<ClientBillingFreqDto>(StatusCodes.Status201Created, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Create(CreateClientBillingFreqRequest request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { billingFreq = result.Value.BillingFreq }, result.Value)
            : ErrorResult(result.Error);
    }

    [HttpPut("{billingFreq}")]
    [HasPermission(LegacyMenus.ClientBillingFreq, PermissionLevel.Update)]
    [EndpointSummary("Update a Client Billing Frequency record. Send the rowVersion you read; keys cannot change.")]
    [ProducesResponseType<ClientBillingFreqDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Update(string billingFreq, UpdateClientBillingFreqRequest request, CancellationToken ct) =>
        ToActionResult(await service.UpdateAsync([billingFreq], request, ct));

    [HttpDelete("{billingFreq}")]
    [HasPermission(LegacyMenus.ClientBillingFreq, PermissionLevel.Update)]
    [EndpointSummary("Deactivate a Client Billing Frequency record (active flag set to N). Send its rowVersion in If-Match.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Delete(string billingFreq, [FromHeader(Name = "If-Match")] string? ifMatch, CancellationToken ct) =>
        ToNoContentResult(await service.DeleteAsync([billingFreq], ParseRowVersion(ifMatch), ct));
}
