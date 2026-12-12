using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Labor.Contracts;
using Acuative.InsideEdge.Infrastructure.Persistence;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Labor.Queries;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>Every command of the labor rates (reads and the usp_ClientContractLaborRates writes), checked against Baselines/LaborRateQueries.sql.txt.</summary>
public sealed class LaborRateQueriesSqlTests
{
    private static readonly LaborRateCellValues[] Cells =
    [
        new(1, 8, 95.5m, 2m, [0, 0, 0, 0, 0, 1, 2, 3]),
        new(7, 23, 140m, 4.25m, null),
    ];

    [Fact]
    public async Task Labor_rate_sql_matches_its_baseline()
    {
        var baseline = new SqlBaseline("LaborRateQueries");

        await baseline.RunAsync("contract", (d, c) => Queries(d, c).FindContractAsync(12, "C-1"));
        await baseline.RunAsync("rates", (d, c) => Queries(d, c).GetRatesAsync(12, "C-1"));
        await baseline.RunAsync("clients: by id", (d, c) => Queries(d, c).SearchClientsAsync(15, null, 20));
        await baseline.RunAsync("clients: by name with LIKE characters", (d, c) => Queries(d, c).SearchClientsAsync(null, "O'Br_%[x\\", 50));
        await baseline.RunAsync("clients: neither", (d, c) => Queries(d, c).SearchClientsAsync(null, null, 10));
        await baseline.RunAsync("contracts", (d, c) => Queries(d, c).GetContractsAsync(12));
        await baseline.RunAsync("save: updated and inserted cells", (d, c) => Queries(d, c).SaveRatesAsync(12, "C-1", Cells, 99), 1, 2);
        await baseline.RunAsync("save: a cell changed by another user", (d, c) => Queries(d, c).SaveRatesAsync(12, "C-1", Cells, 99));
        await baseline.RunAsync("save: no cells", (d, c) => Queries(d, c).SaveRatesAsync(12, "C-1", [], 99));
        await baseline.RunAsync("copy", (d, c) => Queries(d, c).CopyRatesAsync(12, "C-1", 13, "C-2", 99));

        baseline.Verify();
    }

    private static LaborRateQueries Queries(IDapperContext dapper, AppDbContext context) => new(dapper, context);
}
