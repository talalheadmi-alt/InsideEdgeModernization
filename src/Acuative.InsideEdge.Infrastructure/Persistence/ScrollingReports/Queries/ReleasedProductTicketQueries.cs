using System.Data;
using System.Globalization;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.ScrollingReports.Persistence;
using Acuative.InsideEdge.Infrastructure.Persistence.Repositories.Rows;
using Dapper;
using Microsoft.Data.SqlClient;

namespace Acuative.InsideEdge.Infrastructure.Persistence.ScrollingReports.Queries;

/// <summary>
/// Released Product Tickets (legacy TicketComponent and ReceivingComponent): the grid, picking ticket and 5 PM report
/// procedures and the write usp_releasedprodttkt_u_order_product. Ticket lists are passed as the legacy "1,2,3" text.
/// </summary>
public sealed class ReleasedProductTicketQueries(IDapperContext dapper) : IReleasedProductTicketQueries, IReleasedProductTicketStore
{
    public async Task<IReadOnlyList<ReleasedProductTicketRow>> GetTicketsAsync(int warehouseId, CancellationToken ct = default)
    {
        var parameters = new DynamicParameters();
        parameters.Add("@whse_id", warehouseId, DbType.Int32);
        var rows = await dapper.QueryAsync<dynamic>("dbo.usp_ReleasedProdtTkt_Get_ReleasedProdtTktDetails", parameters, CommandType.StoredProcedure, ct);
        return rows.Select(item =>
            {
                var row = LegacyRow.Of((object)item);
                return new ReleasedProductTicketRow(
                    LegacyRow.Int(row, "order_num"),
                    LegacyRow.Int(row, "ops_tkt_num"),
                    LegacyRow.Text(row, "site_phone_num"),
                    LegacyRow.Text(row, "contract_name"),
                    LegacyRow.Text(row, "site_name"),
                    LegacyRow.Text(row, "city_state"),
                    LegacyRow.Text(row, "status_desc"),
                    LegacyRow.Text(row, "ship_desc"),
                    LegacyRow.Date(row, "entered_dt"),
                    LegacyRow.Text(row, "due_dt"),
                    LegacyRow.Text(row, "staging_ind"),
                    LegacyRow.Text(row, "escalation_ind"),
                    LegacyRow.Text(row, "phone_mask"));
            })
            .ToList();
    }

    public async Task<IReadOnlyList<PickingTicketRow>> GetPickingTicketsAsync(int warehouseId, int ticketNumber, string mode, CancellationToken ct = default)
    {
        var parameters = new DynamicParameters();
        parameters.Add("@whse_id", warehouseId, DbType.Int32);
        parameters.Add("@ops_tkt_num", ticketNumber, DbType.Int32);
        parameters.Add("@mode", mode, DbType.AnsiStringFixedLength, size: 1);
        var rows = await dapper.QueryAsync<dynamic>("dbo.usp_ReleasedProdtTkt_Get_RptReleasedProdtTktDetail", parameters, CommandType.StoredProcedure, ct);
        return rows.Select(item =>
            {
                var row = LegacyRow.Of((object)item);
                return new PickingTicketRow(
                    LegacyRow.Int(row, "ops_tkt_num"),
                    LegacyRow.Int(row, "order_num"),
                    LegacyRow.Text(row, "status_cd"),
                    LegacyRow.Date(row, "due_dt"),
                    LegacyRow.Text(row, "order_type_name"),
                    LegacyRow.Text(row, "client_name"),
                    LegacyRow.Text(row, "contract_name"),
                    LegacyRow.Text(row, "customer_name"),
                    LegacyRow.Text(row, "client_addr_1"),
                    LegacyRow.Text(row, "client_addr_2"),
                    LegacyRow.Text(row, "client_city"),
                    LegacyRow.Text(row, "client_state"),
                    LegacyRow.Text(row, "client_zip"),
                    LegacyRow.Text(row, "client_phone_num"),
                    LegacyRow.Text(row, "client_phone_mask"),
                    LegacyRow.Text(row, "bill_to_attn_to"),
                    LegacyRow.Text(row, "ship_to_name"),
                    LegacyRow.Text(row, "ship_to_addr_1"),
                    LegacyRow.Text(row, "ship_to_addr_2"),
                    LegacyRow.Text(row, "ship_to_city"),
                    LegacyRow.Text(row, "ship_to_state"),
                    LegacyRow.Text(row, "ship_to_zip"),
                    LegacyRow.Text(row, "ship_to_contact"),
                    LegacyRow.Text(row, "ship_phone_num"),
                    LegacyRow.Text(row, "ship_phone_mask"),
                    LegacyRow.Text(row, "ship_desc"),
                    LegacyRow.Text(row, "staging_ind"),
                    LegacyRow.Text(row, "staging_status_cd"),
                    LegacyRow.Text(row, "store_num"),
                    LegacyRow.Text(row, "cust_site_cd"),
                    LegacyRow.Text(row, "cust_ref_num"),
                    LegacyRow.Text(row, "cust_po_num"),
                    LegacyRow.Text(row, "csm_emp_first_name"),
                    LegacyRow.Text(row, "csm_emp_last_name"),
                    LegacyRow.Text(row, "comments"));
            })
            .ToList();
    }

    public async Task<PickingProducts> GetPickingProductsAsync(int warehouseId, IReadOnlyList<int> ticketNumbers, string mode, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(ticketNumbers);
        var parameters = new DynamicParameters();
        parameters.Add("@whse_id", warehouseId, DbType.Int32);
        parameters.Add("@ops_tkt_num", TicketList(ticketNumbers), DbType.AnsiString, size: -1);
        parameters.Add("@mode", mode, DbType.AnsiStringFixedLength, size: 1);
        var sets = await dapper.QueryResultSetsAsync("dbo.usp_ReleasedProdtTkt_Get_RptOpsTktNumProdtTktDetail", parameters, CommandType.StoredProcedure, ct);

        var products = Set(sets, 0).Select(row => new PickingProductRow(
            LegacyRow.Int(row, "ops_tkt_num"),
            LegacyRow.Text(row, "product_id") ?? string.Empty,
            LegacyRow.Int(row, "manuf_id"),
            LegacyRow.Text(row, "product_desc"),
            LegacyRow.Text(row, "client_owned_ind"),
            LegacyRow.IntOrNull(row, "client_id"),
            LegacyRow.Text(row, "client_contract_num"),
            LegacyRow.Text(row, "type_ind"),
            LegacyRow.Int(row, "qty_ord"),
            LegacyRow.Text(row, "serial_ind"),
            LegacyRow.IntOrNull(row, "qty_qoh")));
        var comments = Set(sets, 1).Select(row => new PickingCommentRow(
            LegacyRow.Text(row, "product_id") ?? string.Empty,
            LegacyRow.Int(row, "manuf_id"),
            LegacyRow.Text(row, "prodt_int_comments"),
            LegacyRow.Date(row, "comment_dt")));
        var serials = Set(sets, 2).Select(row => new PickingSerialRow(
            LegacyRow.Int(row, "ops_tkt_num"),
            LegacyRow.Text(row, "product_id") ?? string.Empty,
            LegacyRow.Int(row, "manuf_id"),
            LegacyRow.Text(row, "type_ind"),
            LegacyRow.Text(row, "client_owned_ind"),
            LegacyRow.Text(row, "serial_num")));
        return new PickingProducts([.. products], [.. comments], [.. serials]);
    }

    public async Task<IReadOnlyList<BinLocationRow>> GetBinLocationsAsync(int warehouseId, IReadOnlyList<string> productIds, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(productIds);
        var parameters = new DynamicParameters();
        parameters.Add("@WhseId", warehouseId, DbType.Int32);

        // Legacy list: every product id followed by a comma.
        parameters.Add("@ProdId", string.Concat(productIds.Select(id => id + ",")), DbType.AnsiString, size: 5000);
        var rows = await dapper.QueryAsync<dynamic>("dbo.usp_Receiving_Rpt_ProdWhseBinDetails", parameters, CommandType.StoredProcedure, ct);
        return rows.Select(item =>
            {
                var row = LegacyRow.Of((object)item);

                // Legacy ReceivingComponent: client 0 and contract "" when not set; the contract is compared as stored.
                return new BinLocationRow(
                    LegacyRow.Text(row, "product_id") ?? string.Empty,
                    LegacyRow.Int(row, "manuf_id"),
                    LegacyRow.Int(row, "client_id"),
                    LegacyRow.Text(row, "client_contract_num") ?? string.Empty,
                    LegacyRow.Text(row, "rack"),
                    LegacyRow.Int(row, "upright"),
                    LegacyRow.Text(row, "shelf"));
            })
            .ToList();
    }

    public async Task<IReadOnlyList<After5PmTicketRow>> GetAfter5PmTicketsAsync(int warehouseId, CancellationToken ct = default)
    {
        var parameters = new DynamicParameters();
        parameters.Add("@whse_id", warehouseId, DbType.Int32);
        var rows = await dapper.QueryAsync<dynamic>("dbo.usp_ReleasedProdtTkt_Get_RptAfter5PMDetails", parameters, CommandType.StoredProcedure, ct);
        return rows.Select(item =>
            {
                var row = LegacyRow.Of((object)item);
                return new After5PmTicketRow(
                    LegacyRow.Int(row, "ops_tkt_num"),
                    LegacyRow.Int(row, "order_num"),
                    LegacyRow.Date(row, "due_dt"),
                    LegacyRow.Text(row, "staging_status_cd"),
                    LegacyRow.Text(row, "status_desc"),
                    LegacyRow.IntOrNull(row, "cust_id"),
                    LegacyRow.Text(row, "client_contract_num"),
                    LegacyRow.Text(row, "cust_name"),
                    LegacyRow.Text(row, "emp_name"),
                    LegacyRow.Text(row, "ship_desc"),
                    LegacyRow.Text(row, "comments"),
                    LegacyRow.Text(row, "order_type"));
            })
            .ToList();
    }

    public async Task<IReadOnlyList<After5PmProductRow>> GetAfter5PmProductsAsync(IReadOnlyList<int> ticketNumbers, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(ticketNumbers);
        var parameters = new DynamicParameters();
        parameters.Add("@ops_tkt_num", TicketList(ticketNumbers), DbType.AnsiString, size: -1);
        var rows = await dapper.QueryAsync<dynamic>("dbo.usp_ReleasedProdtTkt_Get_RptAfter5PMProdtDetails", parameters, CommandType.StoredProcedure, ct);
        return rows.Select(item =>
            {
                var row = LegacyRow.Of((object)item);
                return new After5PmProductRow(
                    LegacyRow.Int(row, "ops_tkt_num"),
                    LegacyRow.Text(row, "product_id") ?? string.Empty,
                    LegacyRow.Text(row, "manuf_name"),
                    LegacyRow.Text(row, "product_desc"),
                    LegacyRow.Int(row, "qty_ord"));
            })
            .ToList();
    }

    public async Task<bool> MarkPickedAsync(IReadOnlyList<int> ticketNumbers, int userId, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(ticketNumbers);
        var parameters = new DynamicParameters();
        parameters.Add("@ops_tkt_num", TicketList(ticketNumbers), DbType.AnsiString, size: -1);
        parameters.Add("@status_cd", "P", DbType.AnsiStringFixedLength, size: 3);
        parameters.Add("@last_update_userid", userId, DbType.Int32);
        try
        {
            await dapper.ExecuteAsync("dbo.usp_releasedprodttkt_u_order_product", parameters, CommandType.StoredProcedure, ct);
            return true;
        }
        catch (SqlException ex) when (ex.Message.Contains("50010", StringComparison.Ordinal))
        {
            // Legacy concurrency error: one of the tickets is no longer released; the procedure changed nothing.
            return false;
        }
    }

    private static string TicketList(IEnumerable<int> ticketNumbers) =>
        string.Join(",", ticketNumbers.Select(number => number.ToString(CultureInfo.InvariantCulture)));

    private static IEnumerable<IDictionary<string, object>> Set(IReadOnlyList<IReadOnlyList<dynamic>> sets, int index) =>
        index < sets.Count ? sets[index].Select(item => LegacyRow.Of((object)item)) : [];
}
