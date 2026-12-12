using Acuative.InsideEdge.Application.Dashboard.Contracts;

namespace Acuative.InsideEdge.Application.Dashboard.Persistence;

/// <summary>
/// Read-only counts of the home dashboard. Every date range is [from, to): from inclusive, to exclusive.
/// </summary>
public interface IDashboardQueries
{
    Task<int> CountActiveClientsAsync(CancellationToken ct = default);

    /// <summary>Clients whose initial date is in the range.</summary>
    Task<int> CountNewClientsAsync(DateTime from, DateTime to, CancellationToken ct = default);

    /// <summary>Orders entered in the range, per day.</summary>
    Task<IReadOnlyList<DashboardDayCount>> CountOrdersByDayAsync(DateTime from, DateTime to, CancellationToken ct = default);

    /// <summary>Orders entered in the range, per status code (trimmed).</summary>
    Task<IReadOnlyList<DashboardStatusCount>> CountOrdersByStatusAsync(DateTime from, DateTime to, CancellationToken ct = default);

    /// <summary>Labor tickets entered in the range, per day.</summary>
    Task<IReadOnlyList<DashboardDayCount>> CountLaborTicketsByDayAsync(DateTime from, DateTime to, CancellationToken ct = default);

    /// <summary>Product tickets entered in the range, per day.</summary>
    Task<IReadOnlyList<DashboardDayCount>> CountProductTicketsByDayAsync(DateTime from, DateTime to, CancellationToken ct = default);

    /// <summary>Active sites per country code (trimmed) with the country name, in no particular order.</summary>
    Task<IReadOnlyList<DashboardCountryDto>> CountActiveSitesByCountryAsync(CancellationToken ct = default);

    /// <summary>The newest orders by order number, with client name and status description.</summary>
    Task<IReadOnlyList<DashboardRecentOrderDto>> GetRecentOrdersAsync(int count, CancellationToken ct = default);
}

public sealed record DashboardDayCount(DateTime Day, int Count);

public sealed record DashboardStatusCount(string StatusCode, int Count);
