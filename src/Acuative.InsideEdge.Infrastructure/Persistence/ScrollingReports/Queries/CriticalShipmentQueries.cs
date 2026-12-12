using System.Data;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.ScrollingReports.Persistence;
using Acuative.InsideEdge.Infrastructure.Persistence.Repositories.Rows;
using Dapper;

namespace Acuative.InsideEdge.Infrastructure.Persistence.ScrollingReports.Queries;

/// <summary>Critical Shipments (legacy TicketComponent): usp_CriticalShip_GetShipmentToday and usp_CriticalShip_GetLateShipment.</summary>
public sealed class CriticalShipmentQueries(IDapperContext dapper) : ICriticalShipmentQueries
{
    public Task<IReadOnlyList<CriticalShipmentRow>> GetTodayAsync(int warehouseId, CancellationToken ct = default) =>
        ReadAsync("dbo.usp_CriticalShip_GetShipmentToday", warehouseId, ct);

    public Task<IReadOnlyList<CriticalShipmentRow>> GetLateAsync(int warehouseId, CancellationToken ct = default) =>
        ReadAsync("dbo.usp_CriticalShip_GetLateShipment", warehouseId, ct);

    private async Task<IReadOnlyList<CriticalShipmentRow>> ReadAsync(string procedure, int warehouseId, CancellationToken ct)
    {
        var parameters = new DynamicParameters();
        parameters.Add("@WhseId", warehouseId, DbType.Int32);
        var rows = await dapper.QueryAsync<dynamic>(procedure, parameters, CommandType.StoredProcedure, ct);
        return rows.Select(item =>
            {
                var row = LegacyRow.Of((object)item);
                return new CriticalShipmentRow(
                    LegacyRow.Int(row, "ops_tkt_num"),
                    LegacyRow.Int(row, "order_num"),
                    LegacyRow.Text(row, "order_type"),
                    LegacyRow.Text(row, "status_desc"),
                    LegacyRow.Text(row, "staging_ind"),
                    LegacyRow.Text(row, "ship_to_name"),
                    LegacyRow.Text(row, "city_state"),
                    LegacyRow.Text(row, "ship_desc"),
                    LegacyRow.Date(row, "entered_dt"),
                    LegacyRow.Date(row, "due_dt"),
                    LegacyRow.Date(row, "Calculateddate"),
                    LegacyRow.IntOrNull(row, "dayslate"),
                    LegacyRow.Text(row, "escalation_ind"),
                    LegacyRow.Text(row, "hold_ind"));
            })
            .ToList();
    }
}
