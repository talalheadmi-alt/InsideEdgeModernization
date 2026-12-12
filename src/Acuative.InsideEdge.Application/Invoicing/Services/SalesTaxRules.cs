using System.Globalization;
using Acuative.InsideEdge.Application.Interfaces.Integrations;
using Acuative.InsideEdge.Application.Invoicing.Contracts;

namespace Acuative.InsideEdge.Application.Invoicing.Services;

/// <summary>
/// The rules of the legacy SaleTaxComponent (Avalara sales tax): how an invoice's ticket lines become tax documents and
/// how the engine's answer becomes the per-ticket amounts the procedures save.
/// </summary>
public static class SalesTaxRules
{
    private const string CanadaCountry = "CA";

    /// <summary>
    /// The documents of one invoice. Up to <paramref name="maxLines"/> lines is one document coded with the invoice number
    /// and committed when <paramref name="autoCommit"/>; more is one document per part, coded "invoice-01", "invoice-02"
    /// (or "invoice-10" from the tenth), never committed by the call (the caller commits them when all succeeded).
    /// </summary>
    public static IReadOnlyList<TaxRequest> BuildDocuments(
        InvoiceTaxHeader invoice,
        TaxAddress origin,
        IReadOnlyList<InvoiceTaxLine> lines,
        int maxLines,
        bool autoCommit,
        string currencyCode)
    {
        ArgumentOutOfRangeException.ThrowIfZero(lines.Count);
        if (maxLines <= 0)
        {
            maxLines = 3000;
        }

        var number = invoice.InvoiceNumber.ToString(CultureInfo.InvariantCulture);
        if (lines.Count <= maxLines)
        {
            return [Document(number, invoice, origin, lines, autoCommit, currencyCode)];
        }

        return lines.Chunk(maxLines)
            .Select((part, index) => Document($"{number}-{index + 1:00}", invoice, origin, part, commit: false, currencyCode))
            .ToList();
    }

    /// <summary>Legacy LoadLineItem: the line number, codes, amounts, exemption and addresses of one ticket line.</summary>
    public static TaxLine BuildLine(InvoiceTaxLine line, int position)
    {
        var destination = SiteAddress(line);
        var exemption = string.Empty;
        var usageType = string.Empty;

        switch (line.TaxOverrideType)
        {
            case "E":
                exemption = "SINGLE INVOICE EXEMPTION";
                break;

            case "":
                // Each check overrides the one before it, as in legacy.
                if (line.ResellerExempt != "0")
                {
                    exemption = line.ResellerExempt.Trim();
                }

                if (line.SiteExempt == "1")
                {
                    exemption = CustomerCode(line) + "-Site Tax Exemption";
                }

                if (line.ClientContractExempt != "0")
                {
                    usageType = ClientContractUsageType(line) ?? usageType;
                    exemption = line.ClientContractExempt;
                }

                break;

            case "T":
                exemption = string.Empty;
                break;
        }

        return new TaxLine(
            LineNumber(line, position),
            line.TaxCode,
            line.TaxCodeType,
            line.QuantityCompleted ?? throw new InvalidOperationException(
                $"Ticket {line.TicketNumber} of order {line.OrderNumber} has no completed quantity."),
            line.TotalCharges,
            line.OrderNumber.ToString(CultureInfo.InvariantCulture),
            line.TicketNumber.ToString(CultureInfo.InvariantCulture),
            destination,
            // A labor line ships from the site itself; every other line from the document origin (the parent warehouse).
            Origin: line.OrderLaborTypeCode == "LAB" ? destination : null,
            ExemptionNumber: exemption,
            CustomerUsageType: usageType);
    }

    /// <summary>"01-order-type-ticket" up to the ninth line, then "10-order-type-ticket".</summary>
    public static string LineNumber(InvoiceTaxLine line, int position) =>
        string.Create(CultureInfo.InvariantCulture, $"{(position <= 9 ? "0" : string.Empty)}{position}-{line.OrderNumber}-{line.TicketType}-{line.TicketNumber}");

    /// <summary>The first line taxed with an invalid code (legacy ValidateTaxResult), or null.</summary>
    public static TaxLineResult? FirstInvalidLine(IEnumerable<TaxResult> results, IReadOnlyCollection<string> invalidCodes) =>
        results.SelectMany(r => r.Lines)
            .FirstOrDefault(l => invalidCodes.Contains(l.TaxCode, StringComparer.OrdinalIgnoreCase));

    /// <summary>
    /// Legacy ComputeTaxForTickets: each line's tax and taxable amount rounded to cents, then summed per ticket. A part's
    /// document code ("150148-02") becomes the invoice number again.
    /// </summary>
    public static IReadOnlyList<TicketSalesTax> TicketTotals(IEnumerable<TaxResult> results) =>
        results
            .SelectMany(r => r.Lines.Select(l => (Document: InvoiceDocumentCode(r.DocumentCode), Ticket: ParseLineNumber(l.LineNumber), Line: l)))
            .GroupBy(x => (x.Ticket.OrderNumber, x.Ticket.TicketType, x.Ticket.TicketNumber))
            .Select(g => new TicketSalesTax(
                g.First().Document,
                g.Key.OrderNumber,
                g.Key.TicketNumber,
                g.Key.TicketType,
                g.Sum(x => Math.Round(x.Line.Tax, 2)),
                g.Sum(x => Math.Round(x.Line.Taxable, 2))))
            .ToList();

    /// <summary>
    /// Legacy ComputeCATaxForTickets: when any jurisdiction is in Canada, each Canadian ticket's GST (country
    /// jurisdictions) and PST (state, that is province, jurisdictions). A ticket with no jurisdiction of a kind gets no
    /// value for it.
    /// </summary>
    public static IReadOnlyList<TicketCanadaTax> CanadaTotals(IEnumerable<TaxResult> results)
    {
        var details = results
            .SelectMany(r => r.Lines.SelectMany(l => l.Details.Select(d => (Document: InvoiceDocumentCode(r.DocumentCode), Ticket: ParseLineNumber(l.LineNumber), Detail: d))))
            .Where(x => string.Equals(x.Detail.Country, CanadaCountry, StringComparison.OrdinalIgnoreCase))
            .ToList();

        return details
            .GroupBy(x => (x.Ticket.OrderNumber, x.Ticket.TicketType, x.Ticket.TicketNumber))
            .Select(g => new TicketCanadaTax(
                g.First().Document,
                g.Key.OrderNumber,
                g.Key.TicketNumber,
                g.Key.TicketType,
                Sum(g, "Country"),
                Sum(g, "State")))
            .ToList();

        static decimal? Sum(IEnumerable<(string, (int, string, int), TaxDetail Detail)> rows, string jurisdiction)
        {
            var matching = rows.Where(r => string.Equals(r.Detail.JurisdictionType, jurisdiction, StringComparison.OrdinalIgnoreCase)).ToList();
            return matching.Count == 0 ? null : matching.Sum(r => r.Detail.Tax);
        }
    }

    private static TaxRequest Document(
        string code, InvoiceTaxHeader invoice, TaxAddress origin, IReadOnlyList<InvoiceTaxLine> lines, bool commit, string currencyCode) =>
        new(
            code,
            DateOnly.FromDateTime(invoice.InvoiceDate),
            CustomerCode(lines[0]),
            invoice.CustomerPurchaseOrder,
            currencyCode,
            commit,
            origin,
            lines.Select((line, index) => BuildLine(line, index + 1)).ToList());

    private static string CustomerCode(InvoiceTaxLine line) =>
        string.Create(CultureInfo.InvariantCulture, $"{line.ClientId}-{line.ContractCode}");

    /// <summary>Canadian sites use usage type C; Hawaii sites of clients 19, 51 and 101 use A.</summary>
    private static string? ClientContractUsageType(InvoiceTaxLine line)
    {
        var country = line.SiteCountry.Trim();
        if (country.Equals(CanadaCountry, StringComparison.OrdinalIgnoreCase))
        {
            return "C";
        }

        return country.Equals("US", StringComparison.OrdinalIgnoreCase)
               && line.SiteState.Trim().Equals("HI", StringComparison.OrdinalIgnoreCase)
               && line.ClientId is 51 or 101 or 19
            ? "A"
            : null;
    }

    private static TaxAddress SiteAddress(InvoiceTaxLine line) =>
        new(line.SiteAddress1, line.SiteAddress2, line.SiteCity, line.SiteState, line.SiteZip, line.SiteCountry);

    private static string InvoiceDocumentCode(string documentCode)
    {
        var parts = documentCode.Split('-');
        return parts.Length == 2 && int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var invoice)
            ? invoice.ToString(CultureInfo.InvariantCulture)
            : documentCode;
    }

    private static (int OrderNumber, string TicketType, int TicketNumber) ParseLineNumber(string lineNumber)
    {
        var parts = lineNumber.Split('-');
        if (parts.Length == 4
            && int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var order)
            && int.TryParse(parts[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out var ticket))
        {
            return (order, parts[2], ticket);
        }

        throw new InvalidOperationException($"The tax engine returned line '{lineNumber}', which is not a line of this invoice.");
    }
}
