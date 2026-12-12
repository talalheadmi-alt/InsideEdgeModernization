using Acuative.InsideEdge.Application.Dashboard.Contracts;
using Acuative.InsideEdge.Application.Dashboard.Services;
using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.WebApi.Authorization;
using Acuative.InsideEdge.WebApi.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Acuative.InsideEdge.WebApi.Endpoints;

/// <summary>The portal home dashboard, guarded by the permission-only "Dashboard" menu (View).</summary>
internal sealed class DashboardEndpoints : IEndpointGroup
{
    private const string Menu = LegacyMenus.Dashboard;

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/dashboard")
            .WithTags("Dashboard")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetSummaryAsync)
            .WithName("GetDashboardSummary")
            .WithSummary("Active clients, orders this month, orders per month, this month's order statuses, active sites per country and the newest orders (cached 30 seconds). A section is null without View on its screen (Client Profile, Order Entry, Sites).")
            .RequirePermission(Menu, PermissionLevel.View);

        group.MapGet("activity", GetActivityAsync)
            .WithName("GetDashboardActivity")
            .WithSummary("Labor and product tickets entered per day (ranges up to 62 days) or per month, from and to inclusive (default the last 12 months, at most 3 years). Needs View on Order Entry too.")
            .RequirePermission(Menu, PermissionLevel.View);
    }

    private static async Task<Results<Ok<DashboardSummaryDto>, ProblemHttpResult>> GetSummaryAsync(IDashboardService service, CancellationToken ct) =>
        (await service.GetSummaryAsync(ct)).ToOk();

    private static async Task<Results<Ok<DashboardActivityDto>, ProblemHttpResult>> GetActivityAsync(
        DateOnly? from, DateOnly? to, IDashboardService service, CancellationToken ct) =>
        (await service.GetActivityAsync(from, to, ct)).ToOk();
}
