using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Setup.Clients.Contracts;
using Acuative.InsideEdge.Application.Setup.Clients.Services;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.WebApi.Authorization;
using Acuative.InsideEdge.WebApi.Http;
using Acuative.InsideEdge.WebApi.Models;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Acuative.InsideEdge.WebApi.Endpoints.Setup.Clients;

internal sealed class PeriodEndpoints : IEndpointGroup
{
    private const string GetName = "GetPeriod";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/billing-periods")
            .WithTags("Billing Periods")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetPeriodList")
            .WithSummary("List Billing Periods (paged; search, sort and filter by field).")
            .RequirePermission(LegacyMenus.Period, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{periodMo:decimal}/{periodYr:decimal}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one Billing Periods record.")
            .RequirePermission(LegacyMenus.Period, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreatePeriod")
            .WithSummary("Create a Billing Periods record.")
            .RequirePermission(LegacyMenus.Period, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{periodMo:decimal}/{periodYr:decimal}", UpdateAsync)
            .WithName("UpdatePeriod")
            .WithSummary("Update a Billing Periods record. Send the rowVersion you read; keys cannot change.")
            .RequirePermission(LegacyMenus.Period, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<PagedResult<PeriodDto>>, ProblemHttpResult>> GetListAsync(
        [AsParameters] ListQuery query, HttpRequest httpRequest, IPeriodService service, CancellationToken ct) =>
        (await service.GetPageAsync(query.ToPageRequest(httpRequest.Query), ct)).ToOk();

    private static async Task<Results<Ok<PeriodDto>, ProblemHttpResult>> GetAsync(
        decimal periodMo, decimal periodYr, IPeriodService service, CancellationToken ct) =>
        (await service.GetAsync([periodMo, periodYr], ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<PeriodDto>, ProblemHttpResult>> CreateAsync(
        CreatePeriodRequest request, IPeriodService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { periodMo = dto.PeriodMo, periodYr = dto.PeriodYr });

    private static async Task<Results<Ok<PeriodDto>, ProblemHttpResult>> UpdateAsync(
        decimal periodMo, decimal periodYr, UpdatePeriodRequest request, IPeriodService service, CancellationToken ct) =>
        (await service.UpdateAsync([periodMo, periodYr], request, ct)).ToOk();
}
