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

[Route("api/payroll-schedules")]
[Tags("Payroll Schedules")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ProblemJson)]
public sealed class PayrollSchedulesController(IGenericService<PayrollSchedule, PayrollScheduleDto, CreatePayrollScheduleRequest, UpdatePayrollScheduleRequest> service) : ApiControllerBase
{
    [HttpGet]
    [HasPermission(LegacyMenus.PayrollSchedule, PermissionLevel.View)]
    [EndpointSummary("List Payroll Schedules (paged; search, sort and filter by field).")]
    [ProducesResponseType<PagedResult<PayrollScheduleDto>>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    public async Task<IActionResult> GetList([FromQuery] ListQuery query, CancellationToken ct) =>
        ToActionResult(await service.GetPageAsync(query.ToPageRequest(Request.Query), ct));

    [HttpGet("{startDt:datetime}/{endDt:datetime}")]
    [HasPermission(LegacyMenus.PayrollSchedule, PermissionLevel.View)]
    [EndpointSummary("Get one Payroll Schedules record.")]
    [ProducesResponseType<PayrollScheduleDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> Get(DateTime startDt, DateTime endDt, CancellationToken ct) =>
        ToActionResult(await service.GetAsync([startDt, endDt], ct));

    [HttpPost]
    [HasPermission(LegacyMenus.PayrollSchedule, PermissionLevel.Update)]
    [EndpointSummary("Create a Payroll Schedules record.")]
    [ProducesResponseType<PayrollScheduleDto>(StatusCodes.Status201Created, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Create(CreatePayrollScheduleRequest request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { startDt = RouteDate(result.Value.StartDt), endDt = RouteDate(result.Value.EndDt) }, result.Value)
            : ErrorResult(result.Error);
    }

    [HttpPut("{startDt:datetime}/{endDt:datetime}")]
    [HasPermission(LegacyMenus.PayrollSchedule, PermissionLevel.Update)]
    [EndpointSummary("Update a Payroll Schedules record. Send the rowVersion you read; keys cannot change.")]
    [ProducesResponseType<PayrollScheduleDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Update(DateTime startDt, DateTime endDt, UpdatePayrollScheduleRequest request, CancellationToken ct) =>
        ToActionResult(await service.UpdateAsync([startDt, endDt], request, ct));
}
