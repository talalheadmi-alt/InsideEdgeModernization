using Acuative.InsideEdge.Application.Interfaces.Integrations;
using Acuative.InsideEdge.Application.Invoicing.Contracts;

namespace Acuative.InsideEdge.Application.Invoicing.Persistence;

/// <summary>The legacy InvoiceComponent / SaleTaxComponent procedures of the invoice tax run.</summary>
public interface IInvoiceTaxStore
{
    /// <summary>usp_inv_status_update in a transaction; throws with the procedure's @ErrorMsg when it returns one.</summary>
    Task UpdateStatusAsync(int invoiceNumber, string statusCode, int employeeId, CancellationToken ct = default);

    /// <summary>
    /// usp_invoice_validate_pretax: true when there is no variance. On a variance the procedure itself puts the invoice
    /// into Error status and emails the admins.
    /// </summary>
    Task<bool> ValidatePretaxAsync(int invoiceNumber, CancellationToken ct = default);

    /// <summary>usp_inv_get_ticket_tax_code_details.</summary>
    Task<IReadOnlyList<InvoiceTaxLine>> GetTaxLinesAsync(int invoiceNumber, CancellationToken ct = default);

    /// <summary>usp_inv_u_communications_ind.</summary>
    Task SetCommunicationsIndicatorAsync(int invoiceNumber, bool isCommunication, int employeeId, CancellationToken ct = default);

    Task<InvoiceTaxHeader?> GetInvoiceAsync(int invoiceNumber, CancellationToken ct = default);

    /// <summary>The address of the parent warehouse (6666), the origin of every tax document.</summary>
    Task<TaxAddress?> GetParentWarehouseAddressAsync(CancellationToken ct = default);

    /// <summary>usp_inv_ava_update_sales_tax with the tickets' tax.</summary>
    Task SaveSalesTaxAsync(IReadOnlyList<TicketSalesTax> tickets, int employeeId, CancellationToken ct = default);

    /// <summary>usp_inv_ava_update_cananda_sales_tax with the tickets' GST and PST.</summary>
    Task SaveCanadaTaxAsync(IReadOnlyList<TicketCanadaTax> tickets, int employeeId, CancellationToken ct = default);
}
