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

internal sealed class HolidayEndpoints : IEndpointGroup
{
    private const string GetName = "GetHoliday";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/holidays")
            .WithTags("Holidays")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetHolidayList")
            .WithSummary("List Holidays (paged; search, sort and filter by field).")
            .RequirePermission(LegacyMenus.Holiday, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{holidayDt:datetime}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one Holidays record.")
            .RequirePermission(LegacyMenus.Holiday, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateHoliday")
            .WithSummary("Create a Holidays record.")
            .RequirePermission(LegacyMenus.Holiday, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{holidayDt:datetime}", UpdateAsync)
            .WithName("UpdateHoliday")
            .WithSummary("Update a Holidays record. Send the rowVersion you read; keys cannot change.")
            .RequirePermission(LegacyMenus.Holiday, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<PagedResult<HolidayDto>>, ProblemHttpResult>> GetListAsync(
        [AsParameters] ListQuery query, HttpRequest httpRequest, IHolidayService service, CancellationToken ct) =>
        (await service.GetPageAsync(query.ToPageRequest(httpRequest.Query), ct)).ToOk();

    private static async Task<Results<Ok<HolidayDto>, ProblemHttpResult>> GetAsync(
        DateTime holidayDt, IHolidayService service, CancellationToken ct) =>
        (await service.GetAsync([holidayDt], ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<HolidayDto>, ProblemHttpResult>> CreateAsync(
        CreateHolidayRequest request, IHolidayService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { holidayDt = RouteDate.Format(dto.HolidayDt) });

    private static async Task<Results<Ok<HolidayDto>, ProblemHttpResult>> UpdateAsync(
        DateTime holidayDt, UpdateHolidayRequest request, IHolidayService service, CancellationToken ct) =>
        (await service.UpdateAsync([holidayDt], request, ct)).ToOk();
}
