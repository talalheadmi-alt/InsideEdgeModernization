using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Dapper;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Repositories.Setup;

/// <summary>
/// Parameterized SQL over dbo.cc_ship_method (no primary key) and its lookups. Rows are matched on
/// client_id, ISNULL(contract_cd, '') and ship_cd, the WHERE clause of the legacy generic form; an empty contract is
/// written as NULL like the legacy INSERT did.
/// </summary>
public sealed class CcShipMethodQueries(IDapperContext dapper) : ICcShipMethodQueries
{
    private const string KeyCondition =
        "[client_id] = @clientId AND ISNULL([contract_cd], '') = @contractCd AND [ship_cd] = @shipCd";

    public async Task<bool> ExistsAsync(CcShipMethodKey key, CancellationToken ct = default) =>
        await dapper.ExecuteScalarAsync<int>($"SELECT COUNT(*) FROM [dbo].[cc_ship_method] WHERE {KeyCondition};", KeyParameters(key), ct: ct) > 0;

    public Task<int> InsertAsync(CcShipMethodKey key, decimal markupPct, int lastUpdateUserId, DateTime lastUpdateDt, CancellationToken ct = default)
    {
        var parameters = KeyParameters(key);
        parameters.Add("contractValue", key.ContractCd.Length == 0 ? null : Ansi(key.ContractCd, 18));
        parameters.Add("markupPct", markupPct, System.Data.DbType.Decimal, precision: 5, scale: 2);
        parameters.Add("userId", lastUpdateUserId);
        parameters.Add("updatedAt", lastUpdateDt, System.Data.DbType.DateTime);
        return dapper.ExecuteAsync(
            "INSERT INTO [dbo].[cc_ship_method] ([client_id], [contract_cd], [ship_cd], [markup_pct], [last_update_userid], [last_update_dt]) " +
            "VALUES (@clientId, @contractValue, @shipCd, @markupPct, @userId, @updatedAt);",
            parameters,
            ct: ct);
    }

    public Task<int> UpdateMarkupAsync(
        CcShipMethodKey key, decimal markupPct, byte[] rowVersion, int lastUpdateUserId, DateTime lastUpdateDt, CancellationToken ct = default)
    {
        var parameters = KeyParameters(key);
        parameters.Add("markupPct", markupPct, System.Data.DbType.Decimal, precision: 5, scale: 2);
        parameters.Add("userId", lastUpdateUserId);
        parameters.Add("updatedAt", lastUpdateDt, System.Data.DbType.DateTime);
        parameters.Add("rowVersion", rowVersion, System.Data.DbType.Binary, size: 8);
        return dapper.ExecuteAsync(
            "UPDATE [dbo].[cc_ship_method] SET [markup_pct] = @markupPct, [last_update_userid] = @userId, [last_update_dt] = @updatedAt " +
            $"WHERE {KeyCondition} AND [curr_timestamp] = @rowVersion;",
            parameters,
            ct: ct);
    }

    public async Task<bool> ClientExistsAsync(int clientId, CancellationToken ct = default) =>
        await dapper.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM [dbo].[client] WHERE [client_id] = @clientId;", new { clientId }, ct: ct) > 0;

    public async Task<bool> ContractExistsAsync(int clientId, string contractCd, CancellationToken ct = default) =>
        await dapper.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM [dbo].[client_contract] WHERE [client_id] = @clientId AND [contract_cd] = @contractCd;",
            new { clientId, contractCd = Ansi(contractCd, 18) },
            ct: ct) > 0;

    public async Task<bool> ShipMethodExistsAsync(string shipCd, CancellationToken ct = default) =>
        await dapper.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM [dbo].[ship_method] WHERE [ship_cd] = @shipCd;", new { shipCd = Ansi(shipCd, 3) }, ct: ct) > 0;

    /// <summary>Legacy SQL_CLIENT_ID: active clients ordered by id.</summary>
    public Task<IReadOnlyList<ShipMarkupClientOption>> GetClientsAsync(CancellationToken ct = default) =>
        dapper.QueryAsync<ShipMarkupClientOption>(
            "SELECT [client_id] AS ClientId, RTRIM(ISNULL([client_name], '')) AS ClientName FROM [dbo].[client] " +
            "WHERE [active_ind] = 'Y' ORDER BY [client_id], [client_name];",
            ct: ct);

    /// <summary>Legacy SQL_CONTRACT_NAME: contracts of active clients, optionally of one client.</summary>
    public Task<IReadOnlyList<ShipMarkupContractOption>> GetContractsAsync(int? clientId, CancellationToken ct = default) =>
        dapper.QueryAsync<ShipMarkupContractOption>(
            "SELECT cc.[client_id] AS ClientId, RTRIM(ISNULL(c.[client_name], '')) AS ClientName, RTRIM(cc.[contract_cd]) AS ContractCd, " +
            "cc.[contract_name] AS ContractName " +
            "FROM [dbo].[client_contract] cc INNER JOIN [dbo].[client] c ON c.[client_id] = cc.[client_id] " +
            "WHERE c.[active_ind] = 'Y' AND (@clientId IS NULL OR cc.[client_id] = @clientId) " +
            "ORDER BY cc.[client_id], c.[client_name], cc.[contract_cd];",
            new { clientId },
            ct: ct);

    /// <summary>Legacy SQL_ALL_SHIP_TO_CODE: every shipping method.</summary>
    public Task<IReadOnlyList<ShipMarkupMethodOption>> GetShipMethodsAsync(CancellationToken ct = default) =>
        dapper.QueryAsync<ShipMarkupMethodOption>(
            "SELECT RTRIM([ship_cd]) AS ShipCd, RTRIM(ISNULL([ship_desc], '')) AS ShipDesc, RTRIM([carrier_cd]) AS CarrierCd, " +
            "ISNULL(RTRIM([active_ind]), 'N') AS ActiveInd FROM [dbo].[ship_method] ORDER BY [ship_cd];",
            ct: ct);

    private static DynamicParameters KeyParameters(CcShipMethodKey key)
    {
        var parameters = new DynamicParameters();
        parameters.Add("clientId", key.ClientId);
        parameters.Add("contractCd", Ansi(key.ContractCd, 18));
        parameters.Add("shipCd", Ansi(key.ShipCd, 3));
        return parameters;
    }

    private static DbString Ansi(string value, int length) => new() { Value = value, IsAnsi = true, Length = length };
}
