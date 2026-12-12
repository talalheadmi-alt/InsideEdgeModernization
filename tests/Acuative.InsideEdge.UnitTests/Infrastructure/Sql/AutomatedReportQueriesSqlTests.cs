using Acuative.InsideEdge.Infrastructure.Persistence;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.AutomatedReports.Queries;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>Every command of the Client Inventory / Client Receiving report screens, checked against Baselines/AutomatedReportQueries.sql.txt.</summary>
public sealed class AutomatedReportQueriesSqlTests
{
    [Fact]
    public async Task Automated_report_sql_matches_its_baseline()
    {
        var baseline = new SqlBaseline("AutomatedReportQueries");

        await baseline.RunAsync("clients", (_, c) => Queries(c).GetClientsAsync());
        await baseline.RunAsync("client exists", (_, c) => Queries(c).ClientExistsAsync(1201), false);
        await baseline.RunAsync("active contracts", (_, c) => Queries(c).GetActiveContractsAsync(1201));
        await baseline.RunAsync("contract codes", (_, c) => Queries(c).GetContractCodesAsync(1201));
        await baseline.RunAsync("active subclients", (_, c) => Queries(c).GetActiveSubclientsAsync(1201));
        await baseline.RunAsync("subclient ids", (_, c) => Queries(c).GetSubclientIdsAsync(1201));
        await baseline.RunAsync("serial attributes", (_, c) => Queries(c).GetSerialAttributesAsync());
        await baseline.RunAsync("app lookup", (_, c) => Queries(c).GetAppLookupAsync("RPT_FREQ"));

        baseline.Verify();
    }

    private static AutomatedReportQueries Queries(AppDbContext context) => new(context);
}
