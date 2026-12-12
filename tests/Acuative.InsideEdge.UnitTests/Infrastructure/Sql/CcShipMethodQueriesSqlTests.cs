using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Shipping.Contracts;
using Acuative.InsideEdge.Application.Setup.Shipping.Persistence;
using Acuative.InsideEdge.Infrastructure.Persistence;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Shipping.Queries;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Shipping.Repositories;
using Acuative.InsideEdge.SharedKernel.Paging;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>
/// Every command of the Ship Method Markup screen (CcShipMethodQueries and CcShipMethodReadRepository), checked against
/// Baselines/CcShipMethodQueries.sql.txt and Baselines/CcShipMethodReadRepository.sql.txt.
/// </summary>
public sealed class CcShipMethodQueriesSqlTests
{
    private static readonly byte[] Version = [0, 0, 0, 0, 0, 1, 2, 3];
    private static readonly DateTime UpdatedAt = new(2026, 3, 4, 5, 6, 7, 890);
    private static readonly CcShipMethodKey Key = new(12, "C-1", "UPS");
    private static readonly CcShipMethodKey KeyWithoutContract = new(12, string.Empty, "FDX");

    [Fact]
    public async Task Ship_method_markup_sql_matches_its_baseline()
    {
        var baseline = new SqlBaseline("CcShipMethodQueries");

        await baseline.RunAsync("exists", (d, c) => Queries(d, c).ExistsAsync(Key));
        await baseline.RunAsync("exists: no contract", (d, c) => Queries(d, c).ExistsAsync(KeyWithoutContract));
        await baseline.RunAsync("insert", (d, c) => Queries(d, c).InsertAsync(Key, 12.5m, 99, UpdatedAt));
        await baseline.RunAsync("insert: no contract", (d, c) => Queries(d, c).InsertAsync(KeyWithoutContract, 0m, 99, UpdatedAt));
        await baseline.RunAsync("update markup", (d, c) => Queries(d, c).UpdateMarkupAsync(Key, 7.25m, Version, 99, UpdatedAt));
        await baseline.RunAsync("update markup: no contract", (d, c) => Queries(d, c).UpdateMarkupAsync(KeyWithoutContract, 100m, Version, 99, UpdatedAt));
        await baseline.RunAsync("client exists", (d, c) => Queries(d, c).ClientExistsAsync(12), false);
        await baseline.RunAsync("contract exists", (d, c) => Queries(d, c).ContractExistsAsync(12, "C-1"), false);
        await baseline.RunAsync("ship method exists", (d, c) => Queries(d, c).ShipMethodExistsAsync("UPS"), false);
        await baseline.RunAsync("clients", (d, c) => Queries(d, c).GetClientsAsync());
        await baseline.RunAsync("contracts: all clients", (d, c) => Queries(d, c).GetContractsAsync(null));
        await baseline.RunAsync("contracts: one client", (d, c) => Queries(d, c).GetContractsAsync(12));
        await baseline.RunAsync("ship methods", (d, c) => Queries(d, c).GetShipMethodsAsync());

        baseline.Verify();
    }

    [Fact]
    public async Task Ship_method_markup_reads_match_their_baseline()
    {
        var baseline = new SqlBaseline("CcShipMethodReadRepository");
        var rows = SqlBaseline.Rows(
            new { ClientId = 12, ContractCd = (string?)"C-1", ShipCd = "UPS", MarkupPct = 12.5m, LastUpdateUserId = 99, LastUpdateDt = UpdatedAt },
            new { ClientId = 13, ContractCd = (string?)null, ShipCd = "FDX", MarkupPct = 0m, LastUpdateUserId = 98, LastUpdateDt = UpdatedAt });
        var noContract = SqlBaseline.Rows(
            new { ClientId = 13, ContractCd = (string?)null, ShipCd = "FDX", MarkupPct = 0m, LastUpdateUserId = 98, LastUpdateDt = UpdatedAt });

        await baseline.RunAsync("page: empty", (d, c) => Repository(d, c).GetPageAsync<CcShipMethodDto>(new PageRequest()));
        await baseline.RunAsync("page: rows with and without a contract", (d, c) => Repository(d, c).GetPageAsync<CcShipMethodDto>(new PageRequest()), 2, rows);
        await baseline.RunAsync("page: rows without a contract", (d, c) => Repository(d, c).GetPageAsync<CcShipMethodDto>(new PageRequest { Page = 2, PageSize = 1 }), 2, noContract);
        await baseline.RunAsync("key: not found", (d, c) => Repository(d, c).GetByKeyAsync<CcShipMethodDto>([12, string.Empty, "FDX"]));
        await baseline.RunAsync("key: found", (d, c) => Repository(d, c).GetByKeyAsync<CcShipMethodDto>([12, "C-1", "UPS"]), rows);
        await baseline.RunAsync("key: wrong count", (d, c) => Repository(d, c).GetByKeyAsync<CcShipMethodDto>([12, "C-1"]));

        baseline.Verify();
    }

    private static CcShipMethodQueries Queries(IDapperContext dapper, AppDbContext context) => new(dapper, context);

    private static CcShipMethodReadRepository Repository(IDapperContext dapper, AppDbContext context) => new(context, dapper);
}
