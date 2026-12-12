using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Setup.Payroll.Contracts;
using Acuative.InsideEdge.Application.Setup.Payroll.Services;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.WebApi.Authorization;
using Acuative.InsideEdge.WebApi.Http;
using Acuative.InsideEdge.WebApi.Models;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Acuative.InsideEdge.WebApi.Endpoints.Setup.Payroll;

internal sealed class PayrollScheduleEndpoints : IEndpointGroup
{
    private const string GetName = "GetPayrollSchedule";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/payroll-schedules")
            .WithTags("Payroll Schedules")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetPayrollScheduleList")
            .WithSummary("List Payroll Schedules (paged; search, sort and filter by field).")
            .RequirePermission(LegacyMenus.PayrollSchedule, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{startDt:datetime}/{endDt:datetime}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one Payroll Schedules record.")
            .RequirePermission(LegacyMenus.PayrollSchedule, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreatePayrollSchedule")
            .WithSummary("Create a Payroll Schedules record.")
            .RequirePermission(LegacyMenus.PayrollSchedule, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{startDt:datetime}/{endDt:datetime}", UpdateAsync)
            .WithName("UpdatePayrollSchedule")
            .WithSummary("Update a Payroll Schedules record. Send the rowVersion you read; keys cannot change.")
            .RequirePermission(LegacyMenus.PayrollSchedule, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<PagedResult<PayrollScheduleDto>>, ProblemHttpResult>> GetListAsync(
        [AsParameters] ListQuery query, HttpRequest httpRequest, IPayrollScheduleService service, CancellationToken ct) =>
        (await service.GetPageAsync(query.ToPageRequest(httpRequest.Query), ct)).ToOk();

    private static async Task<Results<Ok<PayrollScheduleDto>, ProblemHttpResult>> GetAsync(
        DateTime startDt, DateTime endDt, IPayrollScheduleService service, CancellationToken ct) =>
        (await service.GetAsync([startDt, endDt], ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<PayrollScheduleDto>, ProblemHttpResult>> CreateAsync(
        CreatePayrollScheduleRequest request, IPayrollScheduleService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { startDt = RouteDate.Format(dto.StartDt), endDt = RouteDate.Format(dto.EndDt) });

    private static async Task<Results<Ok<PayrollScheduleDto>, ProblemHttpResult>> UpdateAsync(
        DateTime startDt, DateTime endDt, UpdatePayrollScheduleRequest request, IPayrollScheduleService service, CancellationToken ct) =>
        (await service.UpdateAsync([startDt, endDt], request, ct)).ToOk();
}
