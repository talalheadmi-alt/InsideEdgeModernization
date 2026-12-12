using System.Data;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.ScrollingReports.Contracts;
using Acuative.InsideEdge.Application.ScrollingReports.Persistence;
using Acuative.InsideEdge.Infrastructure.Persistence.Repositories.Rows;
using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Dapper;
using Microsoft.EntityFrameworkCore;

namespace Acuative.InsideEdge.Infrastructure.Persistence.ScrollingReports.Queries;

/// <summary>
/// Pending Cabinet Assemblies: a LINQ port of the legacy TicketSql\SR_PendingCabinetAssemblies.sql, the contract list
/// usp_BillingAssurance_GetClientContractDetails ('NONE') and the products dialog usp_ViewProducts.
/// </summary>
public sealed class PendingCabinetAssemblyQueries(AppDbContext context, IDapperContext dapper) : IPendingCabinetAssemblyQueries
{
    /// <summary>The hold reasons of a missing or back-ordered cabinet (legacy list).</summary>
    private static readonly string[] MissingReasons = ["18", "21", "22", "30", "31", "32", "33", "237", "238", "249", "252", "259", "282"];

    public async Task<IReadOnlyList<PendingCabinetAssemblyDto>> SearchAsync(int warehouseId, int clientId, string contractCode, CancellationToken ct = default)
    {
        var changes = context.Set<OrderProductChange>();

        // The latest hold ('H') change of each product ticket.
        var latestHolds =
            from change in changes
            where change.ReasonCodeType == "H"
            group change.LastChangedDate by change.OpsTicketNumber into g
            select new { OpsTicketNumber = g.Key, LastChangedDate = g.Max() };

        // The last receipt of each warehouse, owner, product and serial (serial null for a line without serials).
        var lastReceipts =
            from receipt in context.Set<Receiving>()
            join line in context.Set<ReceivingSegment>() on receipt.ReceivingNumber equals line.ReceivingNumber
            join lineSerial in context.Set<ReceivingSegmentSerial>()
                on new { line.ReceivingNumber, line.ProductId, line.ManufacturerId, line.ClientOwnedIndicator, line.LineItemNumber }
                equals new { lineSerial.ReceivingNumber, lineSerial.ProductId, lineSerial.ManufacturerId, lineSerial.ClientOwnedIndicator, lineSerial.LineItemNumber }
                into lineSerials
            from lineSerial in lineSerials.DefaultIfEmpty()
            group receipt.ReceivingNumber by new
            {
                receipt.WarehouseId,
                line.ClientId,
                line.ContractCode,
                line.ProductId,
                line.ManufacturerId,
                SerialNumber = lineSerial == null ? null : lineSerial.SerialNumber,
            }
            into g
            select new
            {
                ReceivingNumber = g.Max(),
                g.Key.WarehouseId,
                g.Key.ClientId,
                g.Key.ContractCode,
                g.Key.ProductId,
                g.Key.ManufacturerId,
                g.Key.SerialNumber,
            };

        var query =
            from op in context.Set<OrderProduct>()
            join o in context.Set<Order>() on op.OrderNumber equals o.OrderNumber
            join ops in context.Set<OrderProductSegment>() on op.OpsTicketNumber equals ops.OpsTicketNumber
            join p in context.Set<Product>() on new { ops.ProductId, ops.ManufacturerId } equals new { p.ProductId, p.ManufacturerId }
            join ol in context.Set<OrderLabor>() on op.OlsTicketNumber equals ol.OlsTicketNumber
            join ols in context.Set<OrderLaborSegment>() on ol.OlsTicketNumber equals ols.OlsTicketNumber
            join opss in context.Set<OrderProductSegmentSerial>()
                on new { ops.ProductId, ops.OpsTicketNumber, ops.ManufacturerId, ops.ClientOwnedIndicator, ops.RentalYears, ops.ProductTypeCode }
                equals new { opss.ProductId, opss.OpsTicketNumber, opss.ManufacturerId, opss.ClientOwnedIndicator, opss.RentalYears, opss.ProductTypeCode }
                into serials
            from opss in serials.DefaultIfEmpty()
            join cc in context.Set<ClientContract>()
                on new { ClientId = o.ClientId, ContractCode = o.ContractCode }
                equals new { ClientId = (int?)cc.ClientId, ContractCode = (string?)cc.ContractCode }
                into contracts
            from cc in contracts.DefaultIfEmpty()
            join hold in latestHolds on op.OpsTicketNumber equals hold.OpsTicketNumber into holds
            from hold in holds.DefaultIfEmpty()
            join holdChange in changes
                on new { OpsTicketNumber = (int?)hold.OpsTicketNumber, LastChangedDate = (DateTime?)hold.LastChangedDate }
                equals new { OpsTicketNumber = (int?)holdChange.OpsTicketNumber, LastChangedDate = (DateTime?)holdChange.LastChangedDate }
                into holdChanges
            from holdChange in holdChanges.DefaultIfEmpty()
            from last in lastReceipts
                .Where(r => ops.ClientId == (r.ClientId ?? 0)
                    && ops.ContractCode == (r.ContractCode ?? "0")
                    && op.WarehouseId == r.WarehouseId
                    && p.ProductId == r.ProductId
                    && p.ManufacturerId == r.ManufacturerId
                    && (p.SerialIndicator == "N" || (r.SerialNumber != null && opss.SerialNumber == r.SerialNumber)))
                .DefaultIfEmpty()
            join received in context.Set<Receiving>() on last.ReceivingNumber equals received.ReceivingNumber into receipts
            from received in receipts.DefaultIfEmpty()
            where op.StatusCode != "C" && op.StatusCode != "X"
                && p.ProductClassCode == "CAB"
                && ols.LaborCode == "T-EFI-INSTALL"
                && ol.StatusCode == "H"
                && op.WarehouseId == warehouseId
                && (clientId == 0 || o.ClientId == clientId)
                && (contractCode == "" || o.ContractCode == contractCode)
            orderby op.DueDate, received.ReceivedDate
            select new
            {
                ops.ProductId,
                p.ProductDescription,
                SerialNumber = opss.SerialNumber,
                op.DueDate,
                Inventoried = op.StagingIndicator == "Y" && op.StagingStatusCode == "S" && op.StagingDate != null ? "YES" : "NO",
                MissingBackOrder = op.HoldIndicator == "Y" && MissingReasons.Contains(holdChange.ReasonCode) ? "YES" : null,
                o.OrderNumber,
                op.OpsTicketNumber,
                ContractName = DatabaseFunctions.Concat(DatabaseFunctions.Concat(cc.ClientId.ToString(), ": ", cc.ContractCode), " - ", cc.ContractName),
                o.SiteName,
                SiteCity = DatabaseFunctions.Concat(DatabaseFunctions.Concat(o.SiteCity, ", ", o.SiteState), ", ", o.SiteCountry),
            };

        var rows = await query.AsNoTracking().ToListAsync(ct);
        return rows.Select(row => new PendingCabinetAssemblyDto(
                row.ProductId,
                row.ProductDescription,
                row.SerialNumber?.TrimEnd(),
                row.DueDate,
                row.Inventoried,
                row.MissingBackOrder,
                row.OrderNumber,
                row.OpsTicketNumber,
                row.ContractName,
                row.SiteName,
                row.SiteCity))
            .ToList();
    }

    public async Task<IReadOnlyList<CabinetContractOption>> GetContractsAsync(int clientId, CancellationToken ct = default)
    {
        var parameters = new DynamicParameters();
        parameters.Add("@searchContract", string.Empty, DbType.AnsiString, size: 60);
        parameters.Add("@searchTypeInd", "NONE", DbType.AnsiStringFixedLength, size: 5);
        parameters.Add("@clientId", clientId, DbType.Int32);
        var rows = await dapper.QueryAsync<dynamic>("dbo.usp_BillingAssurance_GetClientContractDetails", parameters, CommandType.StoredProcedure, ct);
        return rows.Select(item =>
            {
                var row = LegacyRow.Of((object)item);
                return new CabinetContractOption(
                    LegacyRow.Text(row, "contract_cd") ?? string.Empty,
                    LegacyRow.Text(row, "contract_name"),
                    LegacyRow.Int(row, "client_id"),
                    LegacyRow.Text(row, "client_name") ?? string.Empty);
            })
            .ToList();
    }

    public async Task<IReadOnlyList<CabinetProductRow>> GetProductsAsync(int ticketNumber, CancellationToken ct = default)
    {
        var parameters = new DynamicParameters();
        parameters.Add("@iTicketNum", ticketNumber, DbType.Int32);
        parameters.Add("@strScreenName", "PendingCabinetAssemblies", DbType.AnsiString, size: 100);
        var rows = await dapper.QueryAsync<dynamic>("dbo.usp_ViewProducts", parameters, CommandType.StoredProcedure, ct);
        return rows.Select(item =>
            {
                var row = LegacyRow.Of((object)item);
                return new CabinetProductRow(
                    LegacyRow.Text(row, "product_id") ?? string.Empty,
                    LegacyRow.Text(row, "manuf_name"),
                    LegacyRow.Text(row, "client_owned_ind"),
                    LegacyRow.Text(row, "prod_type_cd"),
                    LegacyRow.Int(row, "qty_ord"),
                    LegacyRow.Text(row, "comments"));
            })
            .ToList();
    }
}
