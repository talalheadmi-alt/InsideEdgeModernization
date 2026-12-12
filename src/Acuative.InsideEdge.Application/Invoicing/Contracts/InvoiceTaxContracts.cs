namespace Acuative.InsideEdge.Application.Invoicing.Contracts;

/// <summary>The invoices to approve and tax, in the order given (legacy Approve Invoice / Invoice File Export).</summary>
public sealed record ApplyInvoiceTaxRequest(IReadOnlyList<int> InvoiceNumbers, int EmployeeId);

public enum InvoiceTaxOutcome
{
    /// <summary>Approved, and taxed when the invoice's engine is on.</summary>
    Applied,

    /// <summary>Approved, but the invoice had no taxable lines.</summary>
    NotApplied,

    /// <summary>usp_invoice_validate_pretax found a variance; the procedure put the invoice into Error (E) status.</summary>
    PretaxVariance,

    /// <summary>The tax call failed; the invoice is in Error (Sales Tax) (ES) status and the error email was sent.</summary>
    TaxError,
}

/// <summary>One invoice's result. Warning is the legacy "WAR" status line that makes the run end in error.</summary>
public sealed record InvoiceTaxResult(int InvoiceNumber, InvoiceTaxOutcome Outcome, string Message)
{
    public bool Warning => Outcome is InvoiceTaxOutcome.PretaxVariance or InvoiceTaxOutcome.TaxError;
}

/// <summary>
/// The run: legacy exit code None when no invoice has a warning, NormalError when a pretax variance was found, and
/// ErrorSalesTax otherwise.
/// </summary>
public sealed record InvoiceTaxSummary(IReadOnlyList<InvoiceTaxResult> Invoices, string Message)
{
    public bool Succeeded => Invoices.All(i => !i.Warning);
}

/// <summary>A row of usp_inv_get_ticket_tax_code_details: one taxable ticket line of the invoice.</summary>
public sealed record InvoiceTaxLine
{
    public int InvoiceNumber { get; init; }
    public int OrderNumber { get; init; }
    public int TicketNumber { get; init; }
    public string TicketType { get; init; } = string.Empty;
    public int ClientId { get; init; }
    public string ContractCode { get; init; } = string.Empty;
    public string TaxCode { get; init; } = string.Empty;
    public string TaxCodeType { get; init; } = string.Empty;
    public bool IsCommunication { get; init; }
    public decimal TotalCharges { get; init; }
    public decimal? QuantityCompleted { get; init; }
    public string SiteAddress1 { get; init; } = string.Empty;
    public string SiteAddress2 { get; init; } = string.Empty;
    public string SiteCity { get; init; } = string.Empty;
    public string SiteState { get; init; } = string.Empty;
    public string SiteZip { get; init; } = string.Empty;
    public string SiteCountry { get; init; } = string.Empty;
    public string OrderLaborTypeCode { get; init; } = string.Empty;
    public string ResellerExempt { get; init; } = string.Empty;
    public string SiteExempt { get; init; } = string.Empty;
    public string ClientContractExempt { get; init; } = string.Empty;

    /// <summary>E exempts the whole invoice, T taxes every line, empty applies the regular exemptions.</summary>
    public string TaxOverrideType { get; init; } = string.Empty;
}

/// <summary>The invoice fields a tax document needs.</summary>
public sealed record InvoiceTaxHeader(int InvoiceNumber, DateTime InvoiceDate, string? CustomerPurchaseOrder);

/// <summary>The tax and taxable amount of one ticket, written by usp_inv_ava_update_sales_tax.</summary>
public sealed record TicketSalesTax(string DocumentCode, int OrderNumber, int TicketNumber, string TicketType, decimal Tax, decimal Taxable);

/// <summary>The Canadian GST and PST of one ticket, written by usp_inv_ava_update_cananda_sales_tax.</summary>
public sealed record TicketCanadaTax(string DocumentCode, int OrderNumber, int TicketNumber, string TicketType, decimal? Gst, decimal? Pst);
