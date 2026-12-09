using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.Domain.Setup;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.SharedKernel.Results;
using Dapper;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Repositories.Setup;

/// <summary>
/// Reads of dbo.cc_ship_method. The page is the generic one; one row is found with ISNULL(contract_cd, '') because the
/// table has no primary key and contract_cd is NULL for "every contract" (see <see cref="CcShipMethod"/>). Display names
/// (client, contract, shipping method, last updater) are read for the rows returned only.
/// </summary>
public sealed class CcShipMethodReadRepository(AppDbContext context, IDapperContext dapper) : DapperReadRepository<CcShipMethod>(context, dapper)
{
    private const string SelectList =
        "[client_id] AS ClientId, NULLIF(RTRIM([contract_cd]), '') AS ContractCd, RTRIM([ship_cd]) AS ShipCd, [markup_pct] AS MarkupPct, " +
        "[last_update_userid] AS LastUpdateUserId, [last_update_dt] AS LastUpdateDt, [curr_timestamp] AS RowVersion";

    public override async Task<Result<PagedResult<TDto>>> GetPageAsync<TDto>(PageRequest request, CancellationToken ct = default)
    {
        var page = await base.GetPageAsync<TDto>(request, ct);
        if (page.IsSuccess && page.Value.Items is IReadOnlyList<CcShipMethodDto> rows)
        {
            foreach (var row in rows)
            {
                row.ContractCd = string.IsNullOrWhiteSpace(row.ContractCd) ? null : row.ContractCd.Trim();
            }

            await EnrichAsync(rows, ct);
        }

        return page;
    }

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
            $"SELECT TOP (1) {SelectList} FROM [dbo].[cc_ship_method] " +
            "WHERE [client_id] = @clientId AND ISNULL([contract_cd], '') = @contractCd AND [ship_cd] = @shipCd;",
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

    private async Task EnrichAsync(IReadOnlyList<CcShipMethodDto> rows, CancellationToken ct)
    {
        if (rows.Count == 0)
        {
            return;
        }

        var users = await EmployeeNames.LoadAsync(Dapper, rows.Select(r => r.LastUpdateUserId), ct);
        var clients = await ClientNames.LoadAsync(Dapper, rows.Select(r => r.ClientId), ct);
        var shipCodes = rows.Select(r => r.ShipCd).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var methods = (await Dapper.QueryAsync<ShipRow>(
                "SELECT RTRIM([ship_cd]) AS ShipCd, [ship_desc] AS ShipDesc, RTRIM([carrier_cd]) AS CarrierCd FROM [dbo].[ship_method] WHERE [ship_cd] IN @codes;",
                new { codes = shipCodes },
                ct: ct))
            .ToDictionary(m => m.ShipCd, StringComparer.OrdinalIgnoreCase);
        var clientIds = rows.Where(r => r.ContractCd is not null).Select(r => r.ClientId).Distinct().ToList();
        var contracts = clientIds.Count == 0
            ? []
            : await Dapper.QueryAsync<ContractRow>(
                "SELECT [client_id] AS ClientId, RTRIM([contract_cd]) AS ContractCd, [contract_name] AS ContractName FROM [dbo].[client_contract] WHERE [client_id] IN @ids;",
                new { ids = clientIds },
                ct: ct);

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

    private sealed class ShipRow
    {
        public string ShipCd { get; set; } = string.Empty;

        public string? ShipDesc { get; set; }

        public string? CarrierCd { get; set; }
    }

    private sealed class ContractRow
    {
        public int ClientId { get; set; }

        public string ContractCd { get; set; } = string.Empty;

        public string? ContractName { get; set; }
    }
}
