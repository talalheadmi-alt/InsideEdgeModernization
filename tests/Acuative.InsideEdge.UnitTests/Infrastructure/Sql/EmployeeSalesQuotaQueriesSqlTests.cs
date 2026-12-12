using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using Acuative.InsideEdge.Application.Setup.Employees.Persistence;
using Acuative.InsideEdge.Infrastructure.Persistence;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Employees.Queries;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>Every command of the Employee Sales Quota screen, checked against Baselines/EmployeeSalesQuotaQueries.sql.txt.</summary>
public sealed class EmployeeSalesQuotaQueriesSqlTests
{
    private static readonly byte[] Version = [0, 0, 0, 0, 0, 1, 2, 3];
    private static readonly DateTime Effective = new(2026, 4, 1);

    /// <summary>The database time the inserts read first (GETDATE()).</summary>
    private static readonly DateTime Stamp = new(2026, 4, 2, 9, 30, 15, 123);

    /// <summary>The OUTPUT row of the quota insert: the defaulted multipliers and the row version, in the order EF reads them.</summary>
    private static readonly System.Data.DataTable QuotaDefaults = SqlBaseline.Rows(new
    {
        MaintenanceGrowthMultiplier = 1.5m,
        MaintenanceNewClientMultiplier = 2m,
        MaintenanceOldClientMultiplier = 0.5m,
        MaintenanceVnetMultiplier = 1m,
        MaintenanceVnetPlusMultiplier = 0.65m,
        RowVersion = Version,
        ServiceGrowthMultiplier = 1.25m,
        ServiceNewClientMultiplier = 1.5m,
        ServiceOldClientMultiplier = 1m,
    });

    [Fact]
    public async Task Employee_sales_quota_sql_matches_its_baseline()
    {
        var baseline = new SqlBaseline("EmployeeSalesQuotaQueries");
        var key = new QuotaPercentageKey(0m, 99.99m, 12.5m);

        await baseline.RunAsync("employee", (d, c) => Queries(d, c).FindEmployeeAsync(15));
        await baseline.RunAsync("quotas", (d, c) => Queries(d, c).GetQuotasAsync(15));
        await baseline.RunAsync("percentages", (d, c) => Queries(d, c).GetPercentagesAsync(15));
        await baseline.RunAsync("commission payable", (d, c) => Queries(d, c).UpdateCommissionPayableAsync(15, "Y", Version, 99), 1);
        await baseline.RunAsync("commission payable: changed by another user", (d, c) => Queries(d, c).UpdateCommissionPayableAsync(15, "N", Version, 99));
        await baseline.RunAsync("quota delete", (d, c) => Queries(d, c).DeleteQuotaAsync(15, Effective, Version), 1);
        await baseline.RunAsync("quota delete: changed by another user", (d, c) => Queries(d, c).DeleteQuotaAsync(15, Effective, Version));
        await baseline.RunAsync("quota insert", (d, c) => Queries(d, c).InsertQuotaAsync(15, Effective, 125000.5m, 99), Stamp, QuotaDefaults);
        await baseline.RunAsync("percentage delete", (d, c) => Queries(d, c).DeletePercentageAsync(15, key, Version), 1);
        await baseline.RunAsync("percentage delete: changed by another user", (d, c) => Queries(d, c).DeletePercentageAsync(15, key, Version));
        await baseline.RunAsync("percentage insert", (d, c) => Queries(d, c).InsertPercentageAsync(15, new SalesQuotaPercentageValues(100m, 149.99m, 25m, Effective), 99), Stamp, Version);

        baseline.Verify();
    }

    private static EmployeeSalesQuotaQueries Queries(IDapperContext dapper, AppDbContext context) => new(dapper, context);
}
