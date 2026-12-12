using System.Data;
using System.Xml.Linq;
using Acuative.InsideEdge.Application.Interfaces.Integrations;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Invoicing.Contracts;
using Acuative.InsideEdge.Application.Invoicing.Persistence;
using Dapper;
using Microsoft.EntityFrameworkCore;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Invoicing.Queries;

/// <summary>
/// The procedures of the legacy invoice tax run, called as legacy calls them. The tax procedures read the tickets from
/// the XML that legacy wrote with DataTable.WriteXml: DocumentElement/AvaTaxResult and DocumentElement/AvaTaxDetails.
/// </summary>
public sealed class InvoiceTaxQueries(AppDbContext db, IDapperContext dapper, IUnitOfWork unitOfWork) : IInvoiceTaxStore
{
    /// <summary>The parent warehouse, legacy GET_WHSE_ADDRESS.</summary>
    public const int ParentWarehouseId = 6666;

    public Task UpdateStatusAsync(int invoiceNumber, string statusCode, int employeeId, CancellationToken ct = default) =>
        unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            var parameters = new DynamicParameters();
            parameters.Add("@invoice_num", invoiceNumber, DbType.Int32);
            parameters.Add("@status_cd", statusCode, DbType.AnsiStringFixedLength, size: 3);
            parameters.Add("@last_update_userid", employeeId, DbType.Int32);
            parameters.Add("@ErrorMsg", dbType: DbType.AnsiString, size: 200, direction: ParameterDirection.Output);
            await dapper.ExecuteAsync("dbo.usp_inv_status_update", parameters, CommandType.StoredProcedure, token);

            var error = parameters.Get<string?>("@ErrorMsg");
            if (!string.IsNullOrEmpty(error))
            {
                throw new InvalidOperationException(error);
            }
        }, ct: ct);

    public async Task<bool> ValidatePretaxAsync(int invoiceNumber, CancellationToken ct = default) =>
        await dapper.ExecuteScalarAsync<string?>(
            "dbo.usp_invoice_validate_pretax", InvoiceParameter(invoiceNumber), CommandType.StoredProcedure, ct) is null;

    public async Task<IReadOnlyList<InvoiceTaxLine>> GetTaxLinesAsync(int invoiceNumber, CancellationToken ct = default)
    {
        var rows = await dapper.QueryAsync<dynamic>(
            "dbo.usp_inv_get_ticket_tax_code_details", InvoiceParameter(invoiceNumber), CommandType.StoredProcedure, ct);

        return rows.Select(row => (IDictionary<string, object?>)row).Select(row => new InvoiceTaxLine
        {
            InvoiceNumber = (int)row["invoice_num"]!,
            OrderNumber = (int)row["order_num"]!,
            TicketNumber = (int)row["ticket_num"]!,
            TicketType = Text(row, "ticket_type"),
            ClientId = (int)row["client_id"]!,
            ContractCode = Text(row, "contract_cd"),
            TaxCode = Text(row, "tax_cd"),
            TaxCodeType = Text(row, "tax_cd_type"),
            IsCommunication = Text(row, "communication_ind") == "Y",
            TotalCharges = (decimal)row["total_charges"]!,
            QuantityCompleted = (decimal?)row["qty_comp"],
            SiteAddress1 = Text(row, "site_addr_1"),
            SiteAddress2 = Text(row, "site_addr_2"),
            SiteCity = Text(row, "site_city"),
            SiteState = Text(row, "site_state"),
            SiteZip = Text(row, "site_zip"),
            SiteCountry = Text(row, "site_country"),
            OrderLaborTypeCode = Text(row, "order_labor_type_cd"),
            ResellerExempt = Text(row, "reseller_exempt"),
            SiteExempt = Text(row, "site_exempt"),
            ClientContractExempt = Text(row, "cc_exempt"),
            TaxOverrideType = Text(row, "tax_override_type"),
        }).ToList();
    }

    public Task SetCommunicationsIndicatorAsync(int invoiceNumber, bool isCommunication, int employeeId, CancellationToken ct = default) =>
        dapper.ExecuteAsync(
            "dbo.usp_inv_u_communications_ind",
            new DynamicParameters(new Dictionary<string, object>
            {
                ["@invoice_num"] = invoiceNumber,
                ["@communications_ind"] = isCommunication ? "Y" : "N",
                ["@last_update_userid"] = employeeId,
            }),
            CommandType.StoredProcedure,
            ct);

    public Task<InvoiceTaxHeader?> GetInvoiceAsync(int invoiceNumber, CancellationToken ct = default) =>
        dapper.QuerySingleOrDefaultAsync<InvoiceTaxHeader>(
            """
            SELECT invoice_num AS InvoiceNumber, invoice_dt AS InvoiceDate, cust_po_num AS CustomerPurchaseOrder
            FROM dbo.invoice
            WHERE invoice_num = @invoice_num;
            """,
            InvoiceParameter(invoiceNumber),
            ct: ct);

    private static DynamicParameters InvoiceParameter(int invoiceNumber)
    {
        var parameters = new DynamicParameters();
        parameters.Add("@invoice_num", invoiceNumber, DbType.Int32);
        return parameters;
    }

    public async Task<TaxAddress?> GetParentWarehouseAddressAsync(CancellationToken ct = default)
    {
        var warehouse = await db.Set<Domain.Setup.Inventory.Warehouse>()
            .AsNoTracking()
            .Where(w => w.WhseId == ParentWarehouseId)
            .Select(w => new { w.WhseAddr1, w.WhseAddr2, w.WhseCity, w.WhseState, w.WhseZip, w.WhseCountry })
            .SingleOrDefaultAsync(ct);

        return warehouse is null
            ? null
            : new TaxAddress(
                warehouse.WhseAddr1 ?? string.Empty,
                warehouse.WhseAddr2,
                warehouse.WhseCity ?? string.Empty,
                warehouse.WhseState ?? string.Empty,
                warehouse.WhseZip ?? string.Empty,
                warehouse.WhseCountry);
    }

    public Task SaveSalesTaxAsync(IReadOnlyList<TicketSalesTax> tickets, int employeeId, CancellationToken ct = default) =>
        SaveAsync("dbo.usp_inv_ava_update_sales_tax", SalesTaxXml(tickets, employeeId), ct);

    public Task SaveCanadaTaxAsync(IReadOnlyList<TicketCanadaTax> tickets, int employeeId, CancellationToken ct = default) =>
        SaveAsync("dbo.usp_inv_ava_update_cananda_sales_tax", CanadaTaxXml(tickets, employeeId), ct);

    /// <summary>The tickets' tax in the shape of legacy ComputeTaxForTickets' DataTable.WriteXml.</summary>
    public static string SalesTaxXml(IEnumerable<TicketSalesTax> tickets, int employeeId) =>
        new XElement("DocumentElement", tickets.Select(t => new XElement("AvaTaxResult",
            new XElement("DocCode", t.DocumentCode),
            new XElement("order_num", t.OrderNumber),
            new XElement("ticket_num", t.TicketNumber),
            new XElement("ticket_type", t.TicketType),
            new XElement("ava_tax", t.Tax),
            new XElement("taxable_amt", t.Taxable),
            new XElement("last_update_userid", employeeId)))).ToString(SaveOptions.DisableFormatting);

    /// <summary>The tickets' GST and PST in the shape of legacy ComputeCATaxForTickets; a missing amount has no element.</summary>
    public static string CanadaTaxXml(IEnumerable<TicketCanadaTax> tickets, int employeeId) =>
        new XElement("DocumentElement", tickets.Select(t => new XElement("AvaTaxDetails",
            new XElement("DocCode", t.DocumentCode),
            new XElement("order_num", t.OrderNumber),
            new XElement("ticket_num", t.TicketNumber),
            new XElement("ticket_type", t.TicketType),
            t.Gst is { } gst ? new XElement("GST", gst) : null,
            t.Pst is { } pst ? new XElement("PST", pst) : null,
            new XElement("last_update_userid", employeeId)))).ToString(SaveOptions.DisableFormatting);

    private Task SaveAsync(string procedure, string xml, CancellationToken ct)
    {
        var parameters = new DynamicParameters();
        parameters.Add("@xml", xml, DbType.Xml);
        parameters.Add("@isSucess", 0, DbType.Int32, ParameterDirection.InputOutput);
        return dapper.ExecuteAsync(procedure, parameters, CommandType.StoredProcedure, ct);
    }

    /// <summary>A text column as legacy Convert.ToString read it: null is empty, padding is kept.</summary>
    private static string Text(IDictionary<string, object?> row, string column) => row[column] as string ?? string.Empty;
}
