using Acuative.InsideEdge.Application.Setup.Shipping.Contracts;

namespace Acuative.InsideEdge.Application.Setup.Shipping.Persistence;

/// <summary>The legacy logical key of a cc_ship_method row; ContractCd is "" when the column is NULL.</summary>
public sealed record CcShipMethodKey(int ClientId, string ContractCd, string ShipCd);

/// <summary>
/// Parameterized SQL over dbo.cc_ship_method. The table has no primary key and a nullable contract_cd, so rows are found
/// with "ISNULL(contract_cd, '') = @contractCd" like the legacy generic form, and written here instead of through EF.
/// </summary>
public interface ICcShipMethodQueries
{
    Task<bool> ExistsAsync(CcShipMethodKey key, CancellationToken ct = default);

    /// <summary>Inserts the row (an empty contract is stored as NULL). Returns the rows written.</summary>
    Task<int> InsertAsync(CcShipMethodKey key, decimal markupPct, int lastUpdateUserId, DateTime lastUpdateDt, CancellationToken ct = default);

    /// <summary>Updates the markup when curr_timestamp still equals <paramref name="rowVersion"/>. Returns the rows written.</summary>
    Task<int> UpdateMarkupAsync(
        CcShipMethodKey key, decimal markupPct, byte[] rowVersion, int lastUpdateUserId, DateTime lastUpdateDt, CancellationToken ct = default);

    Task<bool> ClientExistsAsync(int clientId, CancellationToken ct = default);

    Task<bool> ContractExistsAsync(int clientId, string contractCd, CancellationToken ct = default);

    Task<bool> ShipMethodExistsAsync(string shipCd, CancellationToken ct = default);

    Task<IReadOnlyList<ShipMarkupClientOption>> GetClientsAsync(CancellationToken ct = default);

    Task<IReadOnlyList<ShipMarkupContractOption>> GetContractsAsync(int? clientId, CancellationToken ct = default);

    Task<IReadOnlyList<ShipMarkupMethodOption>> GetShipMethodsAsync(CancellationToken ct = default);
}
