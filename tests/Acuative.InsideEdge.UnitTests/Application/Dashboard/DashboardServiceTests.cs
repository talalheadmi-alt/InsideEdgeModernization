using Acuative.InsideEdge.Application.Dashboard.Contracts;
using Acuative.InsideEdge.Application.Dashboard.Persistence;
using Acuative.InsideEdge.Application.Dashboard.Services;
using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Identity.Models;
using Acuative.InsideEdge.Application.Interfaces.Caching;
using Acuative.InsideEdge.Domain.Identity;

namespace Acuative.InsideEdge.UnitTests.Application.Dashboard;

public sealed class DashboardServiceTests
{
    // Wednesday 2026-12-16 10:30 server time.
    private static readonly DateTimeOffset Now = new(2026, 12, 16, 10, 30, 0, TimeSpan.Zero);

    private static DateTime Day(int year, int month, int day) => new(year, month, day, 0, 0, 0, DateTimeKind.Unspecified);

    [Fact]
    public async Task Summary_counts_this_month_against_the_same_days_of_last_month()
    {
        var queries = new FakeDashboardQueries
        {
            Orders =
            [
                new(Day(2026, 12, 1), 10),
                new(Day(2026, 12, 16), 4),
                new(Day(2026, 11, 16), 7),
                new(Day(2026, 11, 17), 100), // after the 16th: not in last month to date
                new(Day(2026, 1, 31), 3),
                new(Day(2025, 12, 31), 50), // before the 12-month window
            ],
        };

        var summary = (await Service(queries).GetSummaryAsync()).Value;

        Assert.Equal(new DashboardOrdersDto(14, 7), summary.Orders);
        Assert.Equal(12, summary.MonthlyOrders.Count);
        Assert.Equal(new DashboardMonthDto(2026, 1, 3), summary.MonthlyOrders[0]);
        Assert.Equal(new DashboardMonthDto(2026, 11, 107), summary.MonthlyOrders[10]);
        Assert.Equal(new DashboardMonthDto(2026, 12, 14), summary.MonthlyOrders[11]);
        Assert.Equal(4, summary.Closure.EnteredToday);
        Assert.Equal((Day(2026, 1, 1), Day(2026, 12, 17)), queries.OrderRange);
    }

    [Fact]
    public async Task Summary_splits_this_months_orders_by_status_and_ranks_countries()
    {
        var queries = new FakeDashboardQueries
        {
            ActiveClients = 1688,
            NewClients = 2,
            Statuses = [new("O", 30), new("C", 15), new("X", 5)],
            Countries =
            [
                new("PR", "Puerto Rico", 10), new("US", "United States", 900), new("CA", "Canada", 80),
                new("GB", "United Kingdom", 10), new("DE", "Germany", 4), new("MX", "Mexico", 1),
            ],
        };

        var summary = (await Service(queries).GetSummaryAsync()).Value;

        Assert.Equal(new DashboardClientsDto(1688, 2), summary.Clients);
        Assert.Equal(new DashboardClosureDto(50, 15, 30, 5, 0), summary.Closure);
        Assert.Equal(1005, summary.Sites.Total);
        Assert.Equal(["US", "CA", "GB", "PR", "DE"], summary.Sites.Countries.Select(c => c.Code));
        Assert.Equal((Day(2026, 12, 1), Day(2027, 1, 1)), queries.NewClientRange);
        Assert.Equal((Day(2026, 12, 1), Day(2026, 12, 17)), queries.StatusRange);
        Assert.Equal(DashboardService.RecentOrderCount, queries.RecentCount);
    }

    [Fact]
    public async Task Summary_is_read_through_the_cache_for_thirty_seconds()
    {
        var cache = new KeyCache();

        await Service(new FakeDashboardQueries(), cache).GetSummaryAsync();

        Assert.Equal(("dashboard:summary", TimeSpan.FromSeconds(30)), Assert.Single(cache.Keys));
    }

    [Fact]
    public async Task Activity_defaults_to_the_last_twelve_months_per_month()
    {
        var queries = new FakeDashboardQueries
        {
            Labor = [new(Day(2026, 1, 5), 2), new(Day(2026, 1, 20), 3), new(Day(2026, 12, 16), 1)],
            Products = [new(Day(2026, 6, 1), 4)],
        };

        var activity = (await Service(queries).GetActivityAsync(null, null)).Value;

        Assert.Equal((new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 16), "month"), (activity.From, activity.To, activity.Granularity));
        Assert.Equal(12, activity.Points.Count);
        Assert.Equal(new DashboardActivityPointDto(new DateOnly(2026, 1, 1), 5, 0), activity.Points[0]);
        Assert.Equal(new DashboardActivityPointDto(new DateOnly(2026, 6, 1), 0, 4), activity.Points[5]);
        Assert.Equal(new DashboardActivityPointDto(new DateOnly(2026, 12, 1), 1, 0), activity.Points[11]);
        Assert.Equal((Day(2026, 1, 1), Day(2026, 12, 17)), queries.LaborRange);
    }

    [Fact]
    public async Task Activity_of_a_short_range_is_per_day_and_a_reversed_range_is_swapped()
    {
        var queries = new FakeDashboardQueries { Labor = [new(Day(2026, 11, 2), 6)] };

        var activity = (await Service(queries).GetActivityAsync(new DateOnly(2026, 11, 30), new DateOnly(2026, 11, 1))).Value;

        Assert.Equal("day", activity.Granularity);
        Assert.Equal(30, activity.Points.Count);
        Assert.Equal(new DashboardActivityPointDto(new DateOnly(2026, 11, 2), 6, 0), activity.Points[1]);
    }

    [Fact]
    public async Task Activity_keeps_at_most_three_years()
    {
        var activity = (await Service(new FakeDashboardQueries()).GetActivityAsync(new DateOnly(2000, 1, 1), new DateOnly(2026, 6, 30))).Value;

        Assert.Equal(new DateOnly(2023, 7, 1), activity.From);
        Assert.Equal(36, activity.Points.Count);
    }

    [Fact]
    public async Task Summary_leaves_out_the_sections_whose_screen_the_user_may_not_view()
    {
        var queries = new FakeDashboardQueries { ActiveClients = 5, Countries = [new("US", "United States", 9)] };

        var ordersOnly = (await Service(queries, viewable: [LegacyMenus.OrderEntry]).GetSummaryAsync()).Value;
        Assert.Null(ordersOnly.Clients);
        Assert.Null(ordersOnly.Sites);
        Assert.NotNull(ordersOnly.Orders);
        Assert.NotNull(ordersOnly.MonthlyOrders);
        Assert.NotNull(ordersOnly.Closure);
        Assert.NotNull(ordersOnly.RecentOrders);

        var clientsAndSites = (await Service(queries, viewable: [LegacyMenus.ClientProfile, LegacyMenus.Site]).GetSummaryAsync()).Value;
        Assert.Equal(5, clientsAndSites.Clients!.Active);
        Assert.Equal(9, clientsAndSites.Sites!.Total);
        Assert.Null(clientsAndSites.Orders);
        Assert.Null(clientsAndSites.MonthlyOrders);
        Assert.Null(clientsAndSites.Closure);
        Assert.Null(clientsAndSites.RecentOrders);

        var nothing = (await Service(queries, viewable: []).GetSummaryAsync()).Value;
        Assert.True(nothing is { Clients: null, Orders: null, MonthlyOrders: null, Closure: null, Sites: null, RecentOrders: null });
    }

    [Fact]
    public async Task Activity_needs_view_on_order_entry()
    {
        var queries = new FakeDashboardQueries();

        var result = await Service(queries, viewable: [LegacyMenus.ClientProfile, LegacyMenus.Site]).GetActivityAsync(null, null);

        Assert.True(result.IsFailure);
        Assert.Equal(DashboardService.ForbiddenCode, result.Error.Code);
        Assert.Equal(default, queries.LaborRange);
    }

    private static readonly string[] AllMenus = [LegacyMenus.ClientProfile, LegacyMenus.OrderEntry, LegacyMenus.Site];

    /// <summary>The user may view <paramref name="viewable"/> (default: every dashboard source screen).</summary>
    private static DashboardService Service(FakeDashboardQueries queries, ICacheService? cache = null, string[]? viewable = null) =>
        new(queries, cache ?? new RecordingCache(), new FixedTimeProvider(Now), new MenuPermissions(viewable ?? AllMenus), new FakeCurrentUser(7));

    /// <summary>View on the given menus, nothing on the others.</summary>
    private sealed class MenuPermissions(IEnumerable<string> viewable) : IPermissionService
    {
        private readonly UserPermissions permissions = new([], [.. viewable.Select(m => new OperationPermission(0, 0, m, m, PermissionLevel.View))]);

        public Task<UserPermissions> GetAsync(int employeeId, CancellationToken ct = default) => Task.FromResult(permissions);

        public Task<PermissionLevel> GetFormLevelAsync(int employeeId, string menuName, CancellationToken ct = default) =>
            Task.FromResult(permissions.GetFormLevel(menuName));

        public Task<PermissionLevel> GetOperationLevelAsync(int employeeId, string menuName, string operationName, CancellationToken ct = default) =>
            Task.FromResult(permissions.GetOperationLevel(menuName, operationName));
    }

    private sealed class KeyCache : ICacheService
    {
        public List<(string Key, TimeSpan? Expiration)> Keys { get; } = [];

        public Task<T> GetOrCreateAsync<T>(string key, Func<CancellationToken, Task<T>> factory, TimeSpan? expiration = null, IReadOnlyCollection<string>? tags = null, CancellationToken ct = default)
        {
            Keys.Add((key, expiration));
            return factory(ct);
        }

        public Task SetAsync<T>(string key, T value, TimeSpan? expiration = null, IReadOnlyCollection<string>? tags = null, CancellationToken ct = default) => Task.CompletedTask;

        public Task RemoveAsync(string key, CancellationToken ct = default) => Task.CompletedTask;

        public Task RemoveByTagAsync(string tag, CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class FakeDashboardQueries : IDashboardQueries
    {
        public int ActiveClients { get; init; }
        public int NewClients { get; init; }
        public List<DashboardDayCount> Orders { get; init; } = [];
        public List<DashboardStatusCount> Statuses { get; init; } = [];
        public List<DashboardDayCount> Labor { get; init; } = [];
        public List<DashboardDayCount> Products { get; init; } = [];
        public List<DashboardCountryDto> Countries { get; init; } = [];

        public (DateTime, DateTime) NewClientRange { get; private set; }
        public (DateTime, DateTime) OrderRange { get; private set; }
        public (DateTime, DateTime) StatusRange { get; private set; }
        public (DateTime, DateTime) LaborRange { get; private set; }
        public int RecentCount { get; private set; }

        public Task<int> CountActiveClientsAsync(CancellationToken ct = default) => Task.FromResult(ActiveClients);

        public Task<int> CountNewClientsAsync(DateTime from, DateTime to, CancellationToken ct = default)
        {
            NewClientRange = (from, to);
            return Task.FromResult(NewClients);
        }

        public Task<IReadOnlyList<DashboardDayCount>> CountOrdersByDayAsync(DateTime from, DateTime to, CancellationToken ct = default)
        {
            OrderRange = (from, to);
            return In(Orders, from, to);
        }

        public Task<IReadOnlyList<DashboardStatusCount>> CountOrdersByStatusAsync(DateTime from, DateTime to, CancellationToken ct = default)
        {
            StatusRange = (from, to);
            return Task.FromResult<IReadOnlyList<DashboardStatusCount>>(Statuses);
        }

        public Task<IReadOnlyList<DashboardDayCount>> CountLaborTicketsByDayAsync(DateTime from, DateTime to, CancellationToken ct = default)
        {
            LaborRange = (from, to);
            return In(Labor, from, to);
        }

        public Task<IReadOnlyList<DashboardDayCount>> CountProductTicketsByDayAsync(DateTime from, DateTime to, CancellationToken ct = default) =>
            In(Products, from, to);

        public Task<IReadOnlyList<DashboardCountryDto>> CountActiveSitesByCountryAsync(CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<DashboardCountryDto>>(Countries);

        public Task<IReadOnlyList<DashboardRecentOrderDto>> GetRecentOrdersAsync(int count, CancellationToken ct = default)
        {
            RecentCount = count;
            return Task.FromResult<IReadOnlyList<DashboardRecentOrderDto>>([]);
        }

        private static Task<IReadOnlyList<DashboardDayCount>> In(List<DashboardDayCount> days, DateTime from, DateTime to) =>
            Task.FromResult<IReadOnlyList<DashboardDayCount>>(days.Where(d => d.Day >= from && d.Day < to).ToList());
    }
}
