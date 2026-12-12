using System.Data;
using Acuative.InsideEdge.Application.Interfaces.Integrations;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Utilities.Contracts;
using Acuative.InsideEdge.Application.Utilities.Persistence;
using Acuative.InsideEdge.Application.Utilities.Services;
using Acuative.InsideEdge.Infrastructure.Persistence.Repositories.Rows;
using Dapper;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Utilities.Queries;

/// <summary>
/// Shipment Tracking (legacy GenericFormComponent): the read usp_track_get_ticket_airbills and the writes
/// usp_track_insert (FedEx) and usp_track_insert_ups (UPS), which take the carrier reply as XML (<see cref="ShipmentTrackingXml"/>).
/// </summary>
public sealed class ShipmentTrackingQueries(IDapperContext dapper) : IShipmentTrackingQueries, IShipmentTrackingStore
{
    public async Task<string?> SaveTrackingAsync(
        string carrierCode, int ticketNumber, string trackingNumber, TrackingResult result, int userId, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(result);
        var ups = carrierCode == ShipmentTrackingService.Ups;
        var parameters = new DynamicParameters();
        parameters.Add("@xml", ups ? ShipmentTrackingXml.Ups(result) : ShipmentTrackingXml.FedEx(ticketNumber, result), DbType.Xml);
        parameters.Add("@user_id", userId, DbType.Int32);
        parameters.Add("@error_message", null, DbType.AnsiString, ParameterDirection.Output, size: 1000);
        if (ups)
        {
            parameters.Add("@ops_tkt_num", ticketNumber, DbType.Int32);
            parameters.Add("@tracking_num", trackingNumber, DbType.AnsiString, size: 50);
        }

        await dapper.ExecuteAsync(ups ? "dbo.usp_track_insert_ups" : "dbo.usp_track_insert", parameters, CommandType.StoredProcedure, ct);
        return parameters.Get<string?>("@error_message");
    }

    public async Task<IReadOnlyList<ShipmentTrackingRowDto>> SearchAsync(
        string carrierCode, DateTime fromDate, DateTime toDate, int ticketNumber, int clientId, string contractCode, bool automatic, CancellationToken ct = default)
    {
        var parameters = new DynamicParameters();
        parameters.Add("@frmdt", fromDate, DbType.DateTime);
        parameters.Add("@todt", toDate, DbType.DateTime);
        parameters.Add("@ops_tkt_num", ticketNumber, DbType.Int32);
        parameters.Add("@isAuto", automatic ? "Y" : "N", DbType.AnsiStringFixedLength, size: 1);
        parameters.Add("@clientId", clientId, DbType.Int32);
        parameters.Add("@contractCd", contractCode, DbType.AnsiString, size: 30);
        parameters.Add("@carrierCode", carrierCode, DbType.AnsiString, size: 30);
        var rows = await dapper.QueryAsync<dynamic>("dbo.usp_track_get_ticket_airbills", parameters, CommandType.StoredProcedure, ct);
        return rows.Select(item =>
            {
                var row = LegacyRow.Of((object)item);
                return new ShipmentTrackingRowDto(
                    LegacyRow.IntOrNull(row, "order_num"),
                    LegacyRow.Int(row, "ops_tkt_num"),
                    LegacyRow.Text(row, "client"),
                    LegacyRow.Text(row, "contract_cd"),
                    LegacyRow.Text(row, "site_name"),
                    LegacyRow.Text(row, "store_num"),
                    LegacyRow.Date(row, "due_dt"),
                    LegacyRow.Text(row, "city"),
                    LegacyRow.Text(row, "airbill_num"),
                    LegacyRow.Text(row, "ship_cd"),
                    LegacyRow.Text(row, "ship_desc"),
                    LegacyRow.Date(row, "ship_dt"),
                    LegacyRow.Text(row, "current_status"),
                    LegacyRow.Text(row, "is_track"),
                    LegacyRow.Date(row, "last_event_dt"),
                    LegacyRow.Text(row, "last_location"),
                    LegacyRow.Date(row, "estimated_delivery_dt"),
                    LegacyRow.Text(row, "delivery_location"),
                    LegacyRow.Text(row, "delivery_signature_name"),
                    LegacyRow.Date(row, "last_update_dt"),
                    LegacyRow.Text(row, "exception_message"),
                    LegacyRow.Text(row, "carrier"))
                {
                    ExceptionCode = LegacyRow.Text(row, "exception_cd"),
                    DeliveryAttempts = LegacyRow.IntOrNull(row, "delivery_attempts"),
                };
            })
            .ToList();
    }
}
