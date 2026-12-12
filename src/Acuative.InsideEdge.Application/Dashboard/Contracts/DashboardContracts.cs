namespace Acuative.InsideEdge.Application.Dashboard.Contracts;

/// <summary>
/// Everything the home dashboard shows except the ticket activity chart, read in one call. A section is null when the
/// user lacks View on its screen: Clients on Client Profile; Orders, MonthlyOrders, Closure and RecentOrders (and the
/// activity chart) on Order Entry; Sites on Sites.
/// </summary>
public sealed record DashboardSummaryDto(
    DateTime GeneratedAt,
    DashboardClientsDto? Clients,
    DashboardOrdersDto? Orders,
    IReadOnlyList<DashboardMonthDto>? MonthlyOrders,
    DashboardClosureDto? Closure,
    DashboardSitesDto? Sites,
    IReadOnlyList<DashboardRecentOrderDto>? RecentOrders);

/// <summary>Active clients, and how many have an initial date in the current month.</summary>
public sealed record DashboardClientsDto(int Active, int NewThisMonth);

/// <summary>Orders entered from the first of the month to now, and in the same days of the previous month.</summary>
public sealed record DashboardOrdersDto(int ThisMonth, int LastMonthToDate);

/// <summary>Orders entered in one calendar month.</summary>
public sealed record DashboardMonthDto(int Year, int Month, int Count);

/// <summary>Status of the orders entered this month (O open, C closed, X cancelled), and the orders entered today.</summary>
public sealed record DashboardClosureDto(int Entered, int Closed, int Open, int Cancelled, int EnteredToday);

/// <summary>Active sites per country, largest first (top five), with the total of every country.</summary>
public sealed record DashboardSitesDto(int Total, IReadOnlyList<DashboardCountryDto> Countries);

public sealed record DashboardCountryDto(string Code, string Name, int Sites);

public sealed record DashboardRecentOrderDto(
    int OrderNumber,
    string SiteName,
    string? City,
    string? State,
    string? ClientName,
    DateTime EnteredDate,
    string StatusCode,
    string Status);

/// <summary>Labor and product tickets entered per day (ranges up to 62 days) or per month.</summary>
public sealed record DashboardActivityDto(DateOnly From, DateOnly To, string Granularity, IReadOnlyList<DashboardActivityPointDto> Points);

public sealed record DashboardActivityPointDto(DateOnly Period, int Labor, int Product);
