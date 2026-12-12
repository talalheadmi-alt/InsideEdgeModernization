using Acuative.InsideEdge.Application.Setup.Shipping.Contracts;
using Acuative.InsideEdge.Application.Setup.Shipping.Persistence;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Shipping.Queries;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Shipping.Repositories;
using Acuative.InsideEdge.SharedKernel.Paging;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>Every read of the Ship Method Markup screen against a local copy of the legacy database (see <see cref="ResultSnapshot"/>).</summary>
[Collection(LocalDatabaseCollection.Name)]
public sealed class CcShipMethodQueriesDatabaseTests
{
    [LocalDatabaseFact]
    public async Task Ship_method_markup_reads_return_the_recorded_rows()
    {
        await using var db = await LocalDatabase.OpenAsync();
        var queries = new CcShipMethodQueries(db.Dapper, db.Context);
        var repository = new CcShipMethodReadRepository(db.Context, db.Dapper);
        var snapshot = new ResultSnapshot("CcShipMethodQueries");

        var keys = await db.QueryAsync<(int ClientId, string ContractCd, string ShipCd)>(
            "SELECT TOP (10) [client_id], ISNULL(RTRIM([contract_cd]), ''), RTRIM([ship_cd]) FROM [dbo].[cc_ship_method] ORDER BY 1, 2, 3;");
        var contracts = await db.QueryAsync<(int ClientId, string ContractCd)>(
            "SELECT TOP (8) [client_id], RTRIM([contract_cd]) FROM [dbo].[client_contract] ORDER BY [client_id], [contract_cd];");
        var shipCodes = await db.QueryAsync<string>("SELECT TOP (6) RTRIM([ship_cd]) FROM [dbo].[ship_method] ORDER BY [ship_cd];");
        Assert.NotEmpty(contracts);
        Assert.NotEmpty(shipCodes);

        foreach (var (clientId, contractCd, shipCd) in keys.Append((contracts[0].ClientId, string.Empty, shipCodes[0])))
        {
            var key = new CcShipMethodKey(clientId, contractCd, shipCd);
            snapshot.Add($"exists {key}", await queries.ExistsAsync(key));
            snapshot.Add($"row {key}", await repository.GetByKeyAsync<CcShipMethodDto>([clientId, contractCd, shipCd]));
        }

        foreach (var (clientId, contractCd) in contracts.Append((-1, "NONE")))
        {
            snapshot.Add($"contract {clientId} {contractCd} exists", await queries.ContractExistsAsync(clientId, contractCd));
        }

        foreach (var clientId in contracts.Select(c => c.ClientId).Distinct().Append(-1))
        {
            snapshot.Add($"client {clientId} exists", await queries.ClientExistsAsync(clientId));
            snapshot.Add($"contracts of {clientId}", await queries.GetContractsAsync(clientId));
        }

        foreach (var shipCd in shipCodes.Append("ZZ"))
        {
            snapshot.Add($"ship method {shipCd} exists", await queries.ShipMethodExistsAsync(shipCd));
        }

        snapshot.Add("clients", await queries.GetClientsAsync());
        snapshot.Add("contracts", await queries.GetContractsAsync(null));
        snapshot.Add("ship methods", await queries.GetShipMethodsAsync());
        snapshot.Add("page", (await repository.GetPageAsync<CcShipMethodDto>(new PageRequest())).Value);
        snapshot.Add("page 2 by markup", (await repository.GetPageAsync<CcShipMethodDto>(new PageRequest { Page = 2, PageSize = 5, SortBy = "markupPct" })).Value);

        snapshot.Verify();
    }
}
