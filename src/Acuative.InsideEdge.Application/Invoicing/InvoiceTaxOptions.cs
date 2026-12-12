namespace Acuative.InsideEdge.Application.Invoicing;

/// <summary>
/// Settings of the invoice tax run (section "InvoiceTax"; legacy RemotingServer and TelSource.InsidEdge.Process
/// App.config). Both engines are off by default: an invoice is then approved without tax, as legacy does when
/// PostToAvalaraSaleTax / PostToEZTax is not YES.
/// </summary>
public sealed class InvoiceTaxOptions
{
    public const string SectionName = "InvoiceTax";

    /// <summary>Legacy PostToAvalaraSaleTax: sales tax of invoices without a communication line.</summary>
    public bool PostToAvalaraSalesTax { get; set; }

    /// <summary>Legacy PostToEZTax: communication tax of invoices with a communication line.</summary>
    public bool PostToEzTax { get; set; }

    /// <summary>Legacy AutoCommitTax: a one-document invoice is committed by the tax call itself.</summary>
    public bool AutoCommitTax { get; set; } = true;

    /// <summary>Legacy MaxLineItemAllowed: an invoice with more lines is sent as numbered parts, then committed together.</summary>
    public int MaxLinesPerDocument { get; set; } = 3000;

    /// <summary>Legacy InValidCodes: a line taxed with one of these codes fails the invoice.</summary>
    public string[] InvalidTaxCodes { get; set; } = ["U0000000"];

    /// <summary>Legacy CurrencyCode.</summary>
    public string CurrencyCode { get; set; } = "USD";

    /// <summary>Legacy ERROR_EMAIL: who is told when an invoice is put into Error (Sales Tax) status. Empty sends nothing.</summary>
    public string ErrorEmailTo { get; set; } = string.Empty;
}
