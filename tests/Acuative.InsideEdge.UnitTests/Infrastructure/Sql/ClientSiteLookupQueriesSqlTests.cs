using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Infrastructure.Persistence;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Sites.Queries;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>Every command of the Client Site Lookups screen, checked against Baselines/ClientSiteLookupQueries.sql.txt.</summary>
public sealed class ClientSiteLookupQueriesSqlTests
{
    [Fact]
    public async Task Client_site_lookup_sql_matches_its_baseline()
    {
        var baseline = new SqlBaseline("ClientSiteLookupQueries");

        await baseline.RunAsync("cherwell clients", (d, c) => Queries(d, c).GetCherwellClientsAsync());
        await baseline.RunAsync("cherwell client", (d, c) => Queries(d, c).FindCherwellClientAsync(12, "ACME"));
        await baseline.RunAsync("site statuses", (d, c) => Queries(d, c).GetSiteStatusesAsync());
        await baseline.RunAsync("site types", (d, c) => Queries(d, c).GetSiteTypesAsync());
        await baseline.RunAsync("client statuses", (d, c) => Queries(d, c).GetClientStatusesAsync(12, "ACME"));
        await baseline.RunAsync("client types", (d, c) => Queries(d, c).GetClientTypesAsync(12, "ACME"));

        baseline.Verify();
    }

    private static ClientSiteLookupQueries Queries(IDapperContext dapper, AppDbContext context) => new(context);
}
