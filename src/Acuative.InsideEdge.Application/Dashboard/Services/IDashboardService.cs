using Acuative.InsideEdge.Application.Dashboard.Contracts;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.Application.Dashboard.Services;

/// <summary>The home dashboard (portal start page). It has no legacy screen.</summary>
public interface IDashboardService
{
    /// <summary>The figures, without the sections whose screen the signed-in user may not view.</summary>
    Task<Result<DashboardSummaryDto>> GetSummaryAsync(CancellationToken ct = default);

    /// <summary>
    /// Tickets entered from <paramref name="from"/> to <paramref name="to"/> (both inclusive; default the last 12 months).
    /// Forbidden without View on Order Entry.
    /// </summary>
    Task<Result<DashboardActivityDto>> GetActivityAsync(DateOnly? from, DateOnly? to, CancellationToken ct = default);
}
