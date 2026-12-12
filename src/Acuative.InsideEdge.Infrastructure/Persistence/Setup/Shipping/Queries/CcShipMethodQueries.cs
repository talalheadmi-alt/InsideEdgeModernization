using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Shipping.Contracts;
using Acuative.InsideEdge.Application.Setup.Shipping.Persistence;
using Acuative.InsideEdge.Domain.Setup.Shipping;
using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Dapper;
using Microsoft.EntityFrameworkCore;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Shipping.Queries;

/// <summary>
/// Data access for dbo.cc_ship_method (no primary key) and its lookups. Rows are matched on client_id,
/// ISNULL(contract_cd, '') and ship_cd, the WHERE clause of the legacy generic form; an empty contract is written as NULL
/// like the legacy INSERT did. The lookups are LINQ queries; the cc_ship_method statements stay inline SQL (see
/// <see cref="MarkupKey"/>).
/// </summary>
public sealed class CcShipMethodQueries(IDapperContext dapper, AppDbContext context) : ICcShipMethodQueries
{
    /// <summary>
    /// Raw SQL kept for cc_ship_method: contract_cd holds NULL for "every contract" but the generated CcShipMethod key
    /// maps it non-nullable, so EF would drop the ISNULL and could neither match, read nor insert the NULL rows.
    /// </summary>
    internal const string MarkupKey = "[client_id] = @clientId AND ISNULL([contract_cd], '') = @contractCd AND [ship_cd] = @shipCd";

    private const string CountMarkup = "SELECT COUNT(*) FROM [dbo].[cc_ship_method] WHERE " + MarkupKey + ";";

    private const string InsertMarkup =
        "INSERT INTO [dbo].[cc_ship_method] ([client_id], [contract_cd], [ship_cd], [markup_pct], [last_update_userid], [last_update_dt]) " +
        "VALUES (@clientId, @contractValue, @shipCd, @markupPct, @userId, @updatedAt);";

    private const string UpdateMarkup =
        "UPDATE [dbo].[cc_ship_method] SET [markup_pct] = @markupPct, [last_update_userid] = @userId, [last_update_dt] = @updatedAt " +
        "WHERE " + MarkupKey + " AND [curr_timestamp] = @rowVersion;";

    public async Task<bool> ExistsAsync(CcShipMethodKey key, CancellationToken ct = default) =>
        await dapper.ExecuteScalarAsync<int>(CountMarkup, KeyParameters(key), ct: ct) > 0;

    public Task<int> InsertAsync(CcShipMethodKey key, decimal markupPct, int lastUpdateUserId, DateTime lastUpdateDt, CancellationToken ct = default)
    {
        var parameters = KeyParameters(key);
        parameters.Add("contractValue", key.ContractCd.Length == 0 ? null : Ansi(key.ContractCd, 18));
        parameters.Add("markupPct", markupPct, System.Data.DbType.Decimal, precision: 5, scale: 2);
        parameters.Add("userId", lastUpdateUserId);
        parameters.Add("updatedAt", lastUpdateDt, System.Data.DbType.DateTime);
        return dapper.ExecuteAsync(InsertMarkup, parameters, ct: ct);
    }

    public Task<int> UpdateMarkupAsync(
        CcShipMethodKey key, decimal markupPct, byte[] rowVersion, int lastUpdateUserId, DateTime lastUpdateDt, CancellationToken ct = default)
    {
        var parameters = KeyParameters(key);
        parameters.Add("markupPct", markupPct, System.Data.DbType.Decimal, precision: 5, scale: 2);
        parameters.Add("userId", lastUpdateUserId);
        parameters.Add("updatedAt", lastUpdateDt, System.Data.DbType.DateTime);
        parameters.Add("rowVersion", rowVersion, System.Data.DbType.Binary, size: 8);
        return dapper.ExecuteAsync(UpdateMarkup, parameters, ct: ct);
    }

    public Task<bool> ClientExistsAsync(int clientId, CancellationToken ct = default) =>
        context.Set<Client>().AnyAsync(c => c.ClientId == clientId, ct);

    public Task<bool> ContractExistsAsync(int clientId, string contractCd, CancellationToken ct = default) =>
        context.Set<ClientContract>().AnyAsync(c => c.ClientId == clientId && c.ContractCode == contractCd, ct);

    public Task<bool> ShipMethodExistsAsync(string shipCd, CancellationToken ct = default) =>
        context.Set<ShipMethod>().AnyAsync(m => m.ShipCd == shipCd, ct);

    /// <summary>Legacy SQL_CLIENT_ID: active clients ordered by id.</summary>
    public async Task<IReadOnlyList<ShipMarkupClientOption>> GetClientsAsync(CancellationToken ct = default) =>
        await context.Set<Client>()
            .Where(c => c.ActiveIndicator == "Y")
            .OrderBy(c => c.ClientId)
            .ThenBy(c => c.ClientName)
            .Select(c => new ShipMarkupClientOption(c.ClientId, c.ClientName.TrimEnd()))
            .ToListAsync(ct);

    /// <summary>Legacy SQL_CONTRACT_NAME: contracts of active clients, optionally of one client.</summary>
    public async Task<IReadOnlyList<ShipMarkupContractOption>> GetContractsAsync(int? clientId, CancellationToken ct = default) =>
        await (from contract in context.Set<ClientContract>()
               join client in context.Set<Client>() on contract.ClientId equals client.ClientId
               where client.ActiveIndicator == "Y" && (clientId == null || contract.ClientId == clientId)
               orderby contract.ClientId, client.ClientName, contract.ContractCode
               select new ShipMarkupContractOption(contract.ClientId, client.ClientName.TrimEnd(), contract.ContractCode.TrimEnd(), contract.ContractName))
            .ToListAsync(ct);

    /// <summary>Legacy SQL_ALL_SHIP_TO_CODE: every shipping method.</summary>
    public async Task<IReadOnlyList<ShipMarkupMethodOption>> GetShipMethodsAsync(CancellationToken ct = default) =>
        await context.Set<ShipMethod>()
            .OrderBy(m => m.ShipCd)
            .Select(m => new ShipMarkupMethodOption(m.ShipCd.TrimEnd(), m.ShipDesc.TrimEnd(), m.CarrierCd!.TrimEnd(), m.ActiveInd.TrimEnd()))
            .ToListAsync(ct);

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
