using System.Globalization;
using Acuative.InsideEdge.Application.Common.Resources;
using Acuative.InsideEdge.Application.Dashboard.Contracts;
using Acuative.InsideEdge.Application.Dashboard.Persistence;
using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Interfaces.Caching;
using Acuative.InsideEdge.Application.Interfaces.Identity;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.Application.Dashboard.Services;

/// <summary>
/// The home dashboard. Every figure is counted from the legacy tables (client, orders, order_labor, order_product, site)
/// and cached for <see cref="CacheLifetime"/>, so a busy portal reads the database at most once per lifetime per figure set
/// while the page, which refreshes itself, never shows data older than about twice that.
/// "This month" and "today" follow the server's local clock, as the legacy entered dates do.
/// The cached figures are the same for everyone; each caller gets only the sections whose screen they may view
/// (Client Profile, Order Entry, Sites).
/// </summary>
public sealed class DashboardService(
    IDashboardQueries queries,
    ICacheService cache,
    TimeProvider timeProvider,
    IPermissionService permissions,
    ICurrentUser currentUser) : IDashboardService
{
    public const string ForbiddenCode = "dashboard.forbidden";
    public const string CacheTag = "dashboard";
    public const int RecentOrderCount = 5;
    public const int TopCountryCount = 5;
    public const int DailyRangeMaxDays = 62;
    public const int MaxRangeYears = 3;

    public static readonly TimeSpan CacheLifetime = TimeSpan.FromSeconds(30);

    private static readonly string[] Tags = [CacheTag];

    public async Task<Result<DashboardSummaryDto>> GetSummaryAsync(CancellationToken ct = default)
    {
        if (currentUser.EmployeeId is not { } employeeId)
        {
            return AuthErrors.NotAuthenticated;
        }

        var access = await permissions.GetAsync(employeeId, ct);
        bool CanView(string menu) => access.GetFormLevel(menu) >= PermissionLevel.View;
        var clients = CanView(LegacyMenus.ClientProfile);
        var orders = CanView(LegacyMenus.OrderEntry);
        var sites = CanView(LegacyMenus.Site);

        var all = await cache.GetOrCreateAsync("dashboard:summary", BuildSummaryAsync, CacheLifetime, Tags, ct);
        return all with
        {
            Clients = clients ? all.Clients : null,
            Orders = orders ? all.Orders : null,
            MonthlyOrders = orders ? all.MonthlyOrders : null,
            Closure = orders ? all.Closure : null,
            RecentOrders = orders ? all.RecentOrders : null,
            Sites = sites ? all.Sites : null,
        };
    }

    public async Task<Result<DashboardActivityDto>> GetActivityAsync(DateOnly? from, DateOnly? to, CancellationToken ct = default)
    {
        if (currentUser.EmployeeId is not { } employeeId)
        {
            return AuthErrors.NotAuthenticated;
        }

        if (await permissions.GetFormLevelAsync(employeeId, LegacyMenus.OrderEntry, ct) < PermissionLevel.View)
        {
            return Error.Forbidden(ForbiddenCode, ErrorMessages.DashboardOrdersForbidden);
        }

        var (start, end) = NormalizeRange(from, to, Today());
        var key = string.Create(CultureInfo.InvariantCulture, $"dashboard:activity:{start:yyyyMMdd}:{end:yyyyMMdd}");
        return await cache.GetOrCreateAsync(key, token => BuildActivityAsync(start, end, token), CacheLifetime, Tags, ct);
    }

    /// <summary>
    /// Defaults to the first of the month eleven months back through today; swaps a reversed range and keeps at most
    /// <see cref="MaxRangeYears"/> years (ending at <c>to</c>).
    /// </summary>
    private static (DateOnly From, DateOnly To) NormalizeRange(DateOnly? from, DateOnly? to, DateOnly today)
    {
        var end = to ?? today;
        var start = from ?? new DateOnly(end.Year, end.Month, 1).AddMonths(-11);
        if (start > end)
        {
            (start, end) = (end, start);
        }

        var earliest = end.AddYears(-MaxRangeYears).AddDays(1);
        return (start < earliest ? earliest : start, end);
    }

    private async Task<DashboardSummaryDto> BuildSummaryAsync(CancellationToken ct)
    {
        var now = timeProvider.GetLocalNow().DateTime;
        var today = now.Date;
        var monthStart = new DateTime(today.Year, today.Month, 1, 0, 0, 0, DateTimeKind.Unspecified);
        var nextMonth = monthStart.AddMonths(1);
        var tomorrow = today.AddDays(1);
        var chartStart = monthStart.AddMonths(-11);

        // One DbContext serves the request, so the reads run one after another; each is a narrow index scan.
        var activeClients = await queries.CountActiveClientsAsync(ct);
        var newClients = await queries.CountNewClientsAsync(monthStart, nextMonth, ct);
        var orderDays = await queries.CountOrdersByDayAsync(chartStart, tomorrow, ct);
        var statuses = await queries.CountOrdersByStatusAsync(monthStart, tomorrow, ct);
        var countries = await queries.CountActiveSitesByCountryAsync(ct);
        var recent = await queries.GetRecentOrdersAsync(RecentOrderCount, ct);

        // The same days of last month (1st to today's day number), cut at the end of a shorter month.
        var lastMonthStart = monthStart.AddMonths(-1);
        var lastMonthEnd = lastMonthStart.AddDays(today.Day);
        var thisMonth = Sum(orderDays, monthStart, tomorrow);
        var lastMonthToDate = Sum(orderDays, lastMonthStart, lastMonthEnd < monthStart ? lastMonthEnd : monthStart);

        var monthly = Enumerable.Range(0, 12)
            .Select(i => chartStart.AddMonths(i))
            .Select(m => new DashboardMonthDto(m.Year, m.Month, Sum(orderDays, m, m.AddMonths(1))))
            .ToList();

        int Status(string code) => statuses.Where(s => s.StatusCode == code).Sum(s => s.Count);
        var closure = new DashboardClosureDto(
            statuses.Sum(s => s.Count),
            Status("C"),
            Status("O"),
            Status("X"),
            Sum(orderDays, today, tomorrow));

        var sites = new DashboardSitesDto(
            countries.Sum(c => c.Sites),
            countries.OrderByDescending(c => c.Sites).ThenBy(c => c.Code, StringComparer.Ordinal).Take(TopCountryCount).ToList());

        return new DashboardSummaryDto(
            now,
            new DashboardClientsDto(activeClients, newClients),
            new DashboardOrdersDto(thisMonth, lastMonthToDate),
            monthly,
            closure,
            sites,
            recent);
    }

    private async Task<DashboardActivityDto> BuildActivityAsync(DateOnly from, DateOnly to, CancellationToken ct)
    {
        var start = from.ToDateTime(TimeOnly.MinValue);
        var end = to.AddDays(1).ToDateTime(TimeOnly.MinValue);
        var labor = await queries.CountLaborTicketsByDayAsync(start, end, ct);
        var product = await queries.CountProductTicketsByDayAsync(start, end, ct);

        var daily = to.DayNumber - from.DayNumber + 1 <= DailyRangeMaxDays;
        var periods = daily ? Days(from, to) : Months(from, to);
        var points = periods
            .Select(p =>
            {
                var periodStart = p.ToDateTime(TimeOnly.MinValue);
                var periodEnd = daily ? periodStart.AddDays(1) : periodStart.AddMonths(1);
                return new DashboardActivityPointDto(p, Sum(labor, periodStart, periodEnd), Sum(product, periodStart, periodEnd));
            })
            .ToList();

        return new DashboardActivityDto(from, to, daily ? "day" : "month", points);
    }

    private static IEnumerable<DateOnly> Days(DateOnly from, DateOnly to)
    {
        for (var d = from; d <= to; d = d.AddDays(1))
        {
            yield return d;
        }
    }

    private static IEnumerable<DateOnly> Months(DateOnly from, DateOnly to)
    {
        for (var m = new DateOnly(from.Year, from.Month, 1); m <= to; m = m.AddMonths(1))
        {
            yield return m;
        }
    }

    private static int Sum(IReadOnlyList<DashboardDayCount> days, DateTime from, DateTime to) =>
        days.Where(d => d.Day >= from && d.Day < to).Sum(d => d.Count);

    private DateOnly Today() => DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime);
}
