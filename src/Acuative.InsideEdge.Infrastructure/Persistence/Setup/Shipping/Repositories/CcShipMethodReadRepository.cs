using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Shipping.Contracts;
using Acuative.InsideEdge.Domain.Setup.Shipping;
using Acuative.InsideEdge.Infrastructure.Persistence.Repositories;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Shipping.Queries;
using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Dapper;
using Microsoft.EntityFrameworkCore;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Shipping.Repositories;

/// <summary>
/// Reads of dbo.cc_ship_method. The page is the generic one; one row is found with ISNULL(contract_cd, '') because the
/// table has no primary key and contract_cd is NULL for "every contract" (see <see cref="CcShipMethod"/>). Display names
/// (client, contract, shipping method, last updater) are read for the rows returned only, with LINQ. The single-row
/// read stays inline SQL for the reason given on <see cref="CcShipMethodQueries.MarkupKey"/>.
/// </summary>
public sealed class CcShipMethodReadRepository(AppDbContext context, IDapperContext dapper) : EnrichedReadRepository<CcShipMethod, CcShipMethodDto>(context, dapper)
{
    /// <summary>Raw SQL kept: see <see cref="CcShipMethodQueries.MarkupKey"/> (NULL contract_cd under a non-nullable key).</summary>
    private const string SelectMarkup =
        "SELECT TOP (1) [client_id] AS ClientId, NULLIF(RTRIM([contract_cd]), '') AS ContractCd, RTRIM([ship_cd]) AS ShipCd, " +
        "[markup_pct] AS MarkupPct, [last_update_userid] AS LastUpdateUserId, [last_update_dt] AS LastUpdateDt, [curr_timestamp] AS RowVersion " +
        "FROM [dbo].[cc_ship_method] WHERE " + CcShipMethodQueries.MarkupKey + ";";

    /// <summary>Key values: client id, contract code ("" for none), shipping code.</summary>
    public override async Task<TDto?> GetByKeyAsync<TDto>(object[] keyValues, CancellationToken ct = default) where TDto : class
    {
        ArgumentNullException.ThrowIfNull(keyValues);
        if (typeof(TDto) != typeof(CcShipMethodDto))
        {
            return await base.GetByKeyAsync<TDto>(keyValues, ct);
        }

        if (keyValues.Length != 3)
        {
            throw new ArgumentException("Expected client id, contract code and shipping code.", nameof(keyValues));
        }

        var rows = await Dapper.QueryAsync<CcShipMethodDto>(
            SelectMarkup,
            new
            {
                clientId = Convert.ToInt32(keyValues[0], System.Globalization.CultureInfo.InvariantCulture),
                contractCd = new DbString { Value = keyValues[1] as string ?? string.Empty, IsAnsi = true, Length = 18 },
                shipCd = new DbString { Value = keyValues[2] as string ?? string.Empty, IsAnsi = true, IsFixedLength = true, Length = 3 }
            },
            ct: ct);
        var row = rows.FirstOrDefault();
        if (row is null)
        {
            return null;
        }

        await EnrichAsync([row], ct);
        return row as TDto;
    }

    /// <summary>Blank contract codes of the generic page read as "every contract" (null); the keyed read already returns null.</summary>
    protected override async Task EnrichAsync(IReadOnlyList<CcShipMethodDto> rows, CancellationToken ct)
    {
        foreach (var row in rows)
        {
            row.ContractCd = string.IsNullOrWhiteSpace(row.ContractCd) ? null : row.ContractCd.Trim();
        }

        var users = await EmployeeNames.LoadAsync(Context, rows.Select(r => r.LastUpdateUserId), ct);
        var clients = await ClientNames.LoadAsync(Context, rows.Select(r => r.ClientId), ct);
        var shipCodes = rows.Select(r => r.ShipCd).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var methods = await Context.Set<ShipMethod>()
            .Where(m => shipCodes.Contains(m.ShipCd))
            .Select(m => new ShipRow(m.ShipCd.TrimEnd(), m.ShipDesc, m.CarrierCd!.TrimEnd()))
            .ToDictionaryAsync(m => m.ShipCd, StringComparer.OrdinalIgnoreCase, ct);
        var clientIds = rows.Where(r => r.ContractCd is not null).Select(r => r.ClientId).Distinct().ToList();
        var contracts = clientIds.Count == 0
            ? []
            : await Context.Set<ClientContract>()
                .Where(c => clientIds.Contains(c.ClientId))
                .Select(c => new ContractRow(c.ClientId, c.ContractCode.TrimEnd(), c.ContractName))
                .ToListAsync(ct);

        foreach (var row in rows)
        {
            row.ClientName = clients.GetValueOrDefault(row.ClientId);
            row.ShipDesc = methods.GetValueOrDefault(row.ShipCd)?.ShipDesc;
            row.CarrierCd = methods.GetValueOrDefault(row.ShipCd)?.CarrierCd;
            row.ContractName = row.ContractCd is null
                ? null
                : contracts.FirstOrDefault(c => c.ClientId == row.ClientId && string.Equals(c.ContractCd, row.ContractCd, StringComparison.OrdinalIgnoreCase))?.ContractName;
            row.LastUpdateUserName = EmployeeNames.AuditName(row.LastUpdateUserId, users);
        }
    }

    private sealed record ShipRow(string ShipCd, string? ShipDesc, string? CarrierCd);

    private sealed record ContractRow(int ClientId, string ContractCd, string? ContractName);
}
