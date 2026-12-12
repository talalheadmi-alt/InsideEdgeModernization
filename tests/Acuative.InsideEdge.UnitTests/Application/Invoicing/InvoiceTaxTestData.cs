using Acuative.InsideEdge.Application.Interfaces.Integrations;
using Acuative.InsideEdge.Application.Invoicing.Contracts;

namespace Acuative.InsideEdge.UnitTests.Application.Invoicing;

internal static class InvoiceTaxTestData
{
    public static readonly InvoiceTaxHeader Invoice = new(150148, new DateTime(2026, 11, 30, 14, 5, 0), "PO-77");

    public static readonly TaxAddress Warehouse = new("30 Two Bridges Rd", null, "Fairfield", "NJ ", "07004", "US ");

    public static InvoiceTaxLine Line(int ticket = 501, string type = "L", int order = 9001) => new()
    {
        InvoiceNumber = Invoice.InvoiceNumber,
        OrderNumber = order,
        TicketNumber = ticket,
        TicketType = type,
        ClientId = 19,
        ContractCode = "C1",
        TaxCode = "SE020100",
        TaxCodeType = "LABOR",
        TotalCharges = 120.50m,
        QuantityCompleted = 2m,
        SiteAddress1 = "1 Main St",
        SiteCity = "Dallas",
        SiteState = "TX ",
        SiteZip = "75201",
        SiteCountry = "US",
        OrderLaborTypeCode = "SVC",
        ResellerExempt = "0",
        SiteExempt = "0",
        ClientContractExempt = "0",
    };

    public static TaxResult Result(string document, params TaxLineResult[] lines) => new(document, true, lines, []);

    public static TaxLineResult Taxed(string line, decimal tax, decimal taxable, string code = "SE020100", params TaxDetail[] details) =>
        new(line, code, tax, taxable, details);
}
