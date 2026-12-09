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

[Route("api/billing-periods")]
[Tags("Billing Periods")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ProblemJson)]
public sealed class BillingPeriodsController(IGenericService<Period, PeriodDto, CreatePeriodRequest, UpdatePeriodRequest> service) : ApiControllerBase
{
    [HttpGet]
    [HasPermission(LegacyMenus.Period, PermissionLevel.View)]
    [EndpointSummary("List Billing Periods (paged; search, sort and filter by field).")]
    [ProducesResponseType<PagedResult<PeriodDto>>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    public async Task<IActionResult> GetList([FromQuery] ListQuery query, CancellationToken ct) =>
        ToActionResult(await service.GetPageAsync(query.ToPageRequest(Request.Query), ct));

    [HttpGet("{periodMo:decimal}/{periodYr:decimal}")]
    [HasPermission(LegacyMenus.Period, PermissionLevel.View)]
    [EndpointSummary("Get one Billing Periods record.")]
    [ProducesResponseType<PeriodDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> Get(decimal periodMo, decimal periodYr, CancellationToken ct) =>
        ToActionResult(await service.GetAsync([periodMo, periodYr], ct));

    [HttpPost]
    [HasPermission(LegacyMenus.Period, PermissionLevel.Update)]
    [EndpointSummary("Create a Billing Periods record.")]
    [ProducesResponseType<PeriodDto>(StatusCodes.Status201Created, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Create(CreatePeriodRequest request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { periodMo = result.Value.PeriodMo, periodYr = result.Value.PeriodYr }, result.Value)
            : ErrorResult(result.Error);
    }

    [HttpPut("{periodMo:decimal}/{periodYr:decimal}")]
    [HasPermission(LegacyMenus.Period, PermissionLevel.Update)]
    [EndpointSummary("Update a Billing Periods record. Send the rowVersion you read; keys cannot change.")]
    [ProducesResponseType<PeriodDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Update(decimal periodMo, decimal periodYr, UpdatePeriodRequest request, CancellationToken ct) =>
        ToActionResult(await service.UpdateAsync([periodMo, periodYr], request, ct));
}
