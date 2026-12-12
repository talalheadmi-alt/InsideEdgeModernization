using Acuative.InsideEdge.Application.Dashboard.Contracts;
using Acuative.InsideEdge.Application.Dashboard.Persistence;
using Acuative.InsideEdge.Domain.Setup.Geography;
using Acuative.InsideEdge.Domain.Setup.ReferenceCodes;
using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.EntityFrameworkCore;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Dashboard.Queries;

/// <summary>
/// Home dashboard counts: LINQ on client, orders, order_labor, order_product, site, country and status. The date counts
/// group by day in SQL (CONVERT(date, entered_dt)), so only a few hundred rows come back; existing covering indexes that
/// include entered_dt serve them.
/// </summary>
public sealed class DashboardQueries(AppDbContext context) : IDashboardQueries
{
    public Task<int> CountActiveClientsAsync(CancellationToken ct = default) =>
        context.Set<Client>().AsNoTracking().CountAsync(c => c.ActiveIndicator == "Y", ct);

    public Task<int> CountNewClientsAsync(DateTime from, DateTime to, CancellationToken ct = default) =>
        context.Set<Client>().AsNoTracking().CountAsync(c => c.InitialDate >= from && c.InitialDate < to, ct);

    public async Task<IReadOnlyList<DashboardDayCount>> CountOrdersByDayAsync(DateTime from, DateTime to, CancellationToken ct = default) =>
        await context.Set<Order>().AsNoTracking()
            .Where(o => o.EnteredDate >= from && o.EnteredDate < to)
            .GroupBy(o => o.EnteredDate.Date)
            .Select(g => new DashboardDayCount(g.Key, g.Count()))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<DashboardStatusCount>> CountOrdersByStatusAsync(DateTime from, DateTime to, CancellationToken ct = default) =>
        (await context.Set<Order>().AsNoTracking()
            .Where(o => o.EnteredDate >= from && o.EnteredDate < to)
            .GroupBy(o => o.StatusCode)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToListAsync(ct))
        .Select(s => new DashboardStatusCount(s.Key.Trim(), s.Count))
        .ToList();

    public async Task<IReadOnlyList<DashboardDayCount>> CountLaborTicketsByDayAsync(DateTime from, DateTime to, CancellationToken ct = default) =>
        await context.Set<OrderLabor>().AsNoTracking()
            .Where(l => l.EnteredDate >= from && l.EnteredDate < to)
            .GroupBy(l => l.EnteredDate.Date)
            .Select(g => new DashboardDayCount(g.Key, g.Count()))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<DashboardDayCount>> CountProductTicketsByDayAsync(DateTime from, DateTime to, CancellationToken ct = default) =>
        await context.Set<OrderProduct>().AsNoTracking()
            .Where(p => p.EnteredDate >= from && p.EnteredDate < to)
            .GroupBy(p => p.EnteredDate.Date)
            .Select(g => new DashboardDayCount(g.Key, g.Count()))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<DashboardCountryDto>> CountActiveSitesByCountryAsync(CancellationToken ct = default)
    {
        var counts = await context.Set<Site>().AsNoTracking()
            .Where(s => s.ActiveIndicator == "Y")
            .GroupBy(s => s.SiteCountry)
            .Select(g => new { Code = g.Key, Sites = g.Count() })
            .ToListAsync(ct);
        var names = await context.Set<Country>().AsNoTracking()
            .Select(c => new { c.CountryCode, c.CountryName })
            .ToListAsync(ct);
        var byCode = names
            .GroupBy(c => c.CountryCode.Trim(), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First().CountryName.Trim(), StringComparer.OrdinalIgnoreCase);

        return counts
            .GroupBy(c => c.Code.Trim(), StringComparer.OrdinalIgnoreCase)
            .Select(g => new DashboardCountryDto(g.Key, byCode.GetValueOrDefault(g.Key, g.Key), g.Sum(c => c.Sites)))
            .ToList();
    }

    public async Task<IReadOnlyList<DashboardRecentOrderDto>> GetRecentOrdersAsync(int count, CancellationToken ct = default)
    {
        var rows = await (
                from o in context.Set<Order>().AsNoTracking()
                orderby o.OrderNumber descending
                select new
                {
                    o.OrderNumber,
                    o.SiteName,
                    o.SiteCity,
                    o.SiteState,
                    ClientName = context.Set<Client>().Where(c => c.ClientId == o.ClientId).Select(c => c.ClientName).FirstOrDefault(),
                    o.EnteredDate,
                    o.StatusCode,
                    Status = context.Set<Status>()
                        .Where(s => s.StatusCd == o.StatusCode && s.StatusTypeInd == o.StatusTypeIndicator)
                        .Select(s => s.StatusDesc)
                        .FirstOrDefault(),
                })
            .Take(count)
            .ToListAsync(ct);

        return rows
            .Select(r => new DashboardRecentOrderDto(
                r.OrderNumber,
                r.SiteName.Trim(),
                r.SiteCity.Trim(),
                r.SiteState?.Trim(),
                r.ClientName?.Trim(),
                r.EnteredDate,
                r.StatusCode.Trim(),
                (r.Status ?? r.StatusCode).Trim()))
            .ToList();
    }
}
