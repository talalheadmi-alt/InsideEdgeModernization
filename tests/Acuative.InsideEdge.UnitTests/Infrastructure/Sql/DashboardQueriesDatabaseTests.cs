using System.Diagnostics;
using Acuative.InsideEdge.Infrastructure.Persistence.Dashboard.Queries;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>
/// The home dashboard counts against a local copy of the legacy database. The dashboard has no legacy screen, so each
/// LINQ count is checked against a plain SQL count of the same rows instead of a recorded snapshot.
/// </summary>
[Collection(LocalDatabaseCollection.Name)]
public sealed class DashboardQueriesDatabaseTests
{
    [LocalDatabaseFact]
    public async Task Dashboard_counts_match_plain_sql_and_stay_fast()
    {
        await using var db = await LocalDatabase.OpenAsync();
        var queries = new DashboardQueries(db.Context);

        // A month the copy surely holds: the month of the newest order.
        var newest = (await db.QueryAsync<DateTime>("SELECT MAX([entered_dt]) FROM [dbo].[orders];")).Single();
        var from = new DateTime(newest.Year, newest.Month, 1, 0, 0, 0, DateTimeKind.Unspecified);
        var to = from.AddMonths(1);
        var range = $"'{from:yyyy-MM-dd}' AND [entered_dt] < '{to:yyyy-MM-dd}'";

        async Task<int> Count(string sql) => (await db.QueryAsync<int>(sql)).Single();

        var watch = Stopwatch.StartNew();

        Assert.Equal(await Count("SELECT COUNT(*) FROM [dbo].[client] WHERE [active_ind] = 'Y';"), await queries.CountActiveClientsAsync());
        Assert.Equal(
            await Count($"SELECT COUNT(*) FROM [dbo].[client] WHERE [initial_dt] >= '{from:yyyy-MM-dd}' AND [initial_dt] < '{to:yyyy-MM-dd}';"),
            await queries.CountNewClientsAsync(from, to));

        var orderDays = await queries.CountOrdersByDayAsync(from, to);
        Assert.Equal(await Count($"SELECT COUNT(*) FROM [dbo].[orders] WHERE [entered_dt] >= {range};"), orderDays.Sum(d => d.Count));
        Assert.All(orderDays, d => Assert.Equal(d.Day.Date, d.Day));

        var statuses = await queries.CountOrdersByStatusAsync(from, to);
        Assert.Equal(orderDays.Sum(d => d.Count), statuses.Sum(s => s.Count));
        Assert.Equal(
            await Count($"SELECT COUNT(*) FROM [dbo].[orders] WHERE [status_cd] = 'C' AND [entered_dt] >= {range};"),
            statuses.Where(s => s.StatusCode == "C").Sum(s => s.Count));

        Assert.Equal(
            await Count($"SELECT COUNT(*) FROM [dbo].[order_labor] WHERE [entered_dt] >= {range};"),
            (await queries.CountLaborTicketsByDayAsync(from, to)).Sum(d => d.Count));
        Assert.Equal(
            await Count($"SELECT COUNT(*) FROM [dbo].[order_product] WHERE [entered_dt] >= {range};"),
            (await queries.CountProductTicketsByDayAsync(from, to)).Sum(d => d.Count));

        var countries = await queries.CountActiveSitesByCountryAsync();
        Assert.Equal(await Count("SELECT COUNT(*) FROM [dbo].[site] WHERE [active_ind] = 'Y';"), countries.Sum(c => c.Sites));
        Assert.Equal(countries.Count, countries.Select(c => c.Code).Distinct(StringComparer.OrdinalIgnoreCase).Count());

        var recent = await queries.GetRecentOrdersAsync(5);
        var newestNumbers = await db.QueryAsync<int>("SELECT TOP (5) [order_num] FROM [dbo].[orders] ORDER BY [order_num] DESC;");
        Assert.Equal(newestNumbers, recent.Select(r => r.OrderNumber));
        Assert.All(recent, r => Assert.False(string.IsNullOrWhiteSpace(r.Status)));

        watch.Stop();
        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(10), $"The dashboard reads took {watch.Elapsed}.");
    }
}
