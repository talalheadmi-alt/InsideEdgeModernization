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

[Route("api/billing-terms")]
[Tags("Billing Terms")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ProblemJson)]
public sealed class BillingTermsController(IGenericService<TermsOfBilling, TermsOfBillingDto, CreateTermsOfBillingRequest, UpdateTermsOfBillingRequest> service) : ApiControllerBase
{
    [HttpGet]
    [HasPermission(LegacyMenus.TermsOfBilling, PermissionLevel.View)]
    [EndpointSummary("List Billing Terms (paged; search, sort and filter by field).")]
    [ProducesResponseType<PagedResult<TermsOfBillingDto>>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    public async Task<IActionResult> GetList([FromQuery] ListQuery query, CancellationToken ct) =>
        ToActionResult(await service.GetPageAsync(query.ToPageRequest(Request.Query), ct));

    [HttpGet("{termsCd}")]
    [HasPermission(LegacyMenus.TermsOfBilling, PermissionLevel.View)]
    [EndpointSummary("Get one Billing Terms record.")]
    [ProducesResponseType<TermsOfBillingDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> Get(string termsCd, CancellationToken ct) =>
        ToActionResult(await service.GetAsync([termsCd], ct));

    [HttpPost]
    [HasPermission(LegacyMenus.TermsOfBilling, PermissionLevel.Update)]
    [EndpointSummary("Create a Billing Terms record.")]
    [ProducesResponseType<TermsOfBillingDto>(StatusCodes.Status201Created, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Create(CreateTermsOfBillingRequest request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { termsCd = result.Value.TermsCd }, result.Value)
            : ErrorResult(result.Error);
    }

    [HttpPut("{termsCd}")]
    [HasPermission(LegacyMenus.TermsOfBilling, PermissionLevel.Update)]
    [EndpointSummary("Update a Billing Terms record. Send the rowVersion you read; keys cannot change.")]
    [ProducesResponseType<TermsOfBillingDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Update(string termsCd, UpdateTermsOfBillingRequest request, CancellationToken ct) =>
        ToActionResult(await service.UpdateAsync([termsCd], request, ct));

    [HttpDelete("{termsCd}")]
    [HasPermission(LegacyMenus.TermsOfBilling, PermissionLevel.Update)]
    [EndpointSummary("Deactivate a Billing Terms record (active flag set to N). Send its rowVersion in If-Match.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Delete(string termsCd, [FromHeader(Name = "If-Match")] string? ifMatch, CancellationToken ct) =>
        ToNoContentResult(await service.DeleteAsync([termsCd], ParseRowVersion(ifMatch), ct));
}
