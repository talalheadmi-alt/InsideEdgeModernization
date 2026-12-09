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

[Route("api/credit-card-types")]
[Tags("Credit Card Types")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ProblemJson)]
public sealed class CreditCardTypesController(IGenericService<CorpCreditCards, CorpCreditCardsDto, CreateCorpCreditCardsRequest, UpdateCorpCreditCardsRequest> service) : ApiControllerBase
{
    [HttpGet]
    [HasPermission(LegacyMenus.CorpCreditCards, PermissionLevel.View)]
    [EndpointSummary("List Credit Card Types (paged; search, sort and filter by field).")]
    [ProducesResponseType<PagedResult<CorpCreditCardsDto>>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    public async Task<IActionResult> GetList([FromQuery] ListQuery query, CancellationToken ct) =>
        ToActionResult(await service.GetPageAsync(query.ToPageRequest(Request.Query), ct));

    [HttpGet("{creditCardTypeCd}")]
    [HasPermission(LegacyMenus.CorpCreditCards, PermissionLevel.View)]
    [EndpointSummary("Get one Credit Card Types record.")]
    [ProducesResponseType<CorpCreditCardsDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> Get(string creditCardTypeCd, CancellationToken ct) =>
        ToActionResult(await service.GetAsync([creditCardTypeCd], ct));

    [HttpPost]
    [HasPermission(LegacyMenus.CorpCreditCards, PermissionLevel.Update)]
    [EndpointSummary("Create a Credit Card Types record.")]
    [ProducesResponseType<CorpCreditCardsDto>(StatusCodes.Status201Created, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Create(CreateCorpCreditCardsRequest request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { creditCardTypeCd = result.Value.CreditCardTypeCd }, result.Value)
            : ErrorResult(result.Error);
    }

    [HttpPut("{creditCardTypeCd}")]
    [HasPermission(LegacyMenus.CorpCreditCards, PermissionLevel.Update)]
    [EndpointSummary("Update a Credit Card Types record. Send the rowVersion you read; keys cannot change.")]
    [ProducesResponseType<CorpCreditCardsDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Update(string creditCardTypeCd, UpdateCorpCreditCardsRequest request, CancellationToken ct) =>
        ToActionResult(await service.UpdateAsync([creditCardTypeCd], request, ct));

    [HttpDelete("{creditCardTypeCd}")]
    [HasPermission(LegacyMenus.CorpCreditCards, PermissionLevel.Update)]
    [EndpointSummary("Deactivate a Credit Card Types record (active flag set to N). Send its rowVersion in If-Match.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Delete(string creditCardTypeCd, [FromHeader(Name = "If-Match")] string? ifMatch, CancellationToken ct) =>
        ToNoContentResult(await service.DeleteAsync([creditCardTypeCd], ParseRowVersion(ifMatch), ct));
}
