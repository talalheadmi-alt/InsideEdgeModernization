using System.Text;
using Acuative.InsideEdge.Application.Interfaces.Integrations;
using Acuative.InsideEdge.Application.Invoicing.Contracts;
using Acuative.InsideEdge.Application.Invoicing.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Acuative.InsideEdge.Application.Invoicing.Services;

/// <summary>
/// Legacy SaleTaxComponent.ApplyAvaTax: sales tax of an invoice without communication lines. The documents are sent to
/// Avalara (an invoice over the line limit as parts, committed together only when every part succeeded), a line taxed
/// with an invalid code fails the invoice, and the tickets' tax and Canadian GST/PST are saved.
/// </summary>
public sealed class AvalaraInvoiceTaxEngine(
    IInvoiceTaxStore store,
    [FromKeyedServices(TaxEngines.Avalara)] ITaxCalculator calculator,
    IOptions<InvoiceTaxOptions> options) : IInvoiceTaxEngine
{
    public const string InvalidTaxCodeMessage = "Invalid Tax Code U0000000 was returned by Avalara";

    public string Engine => TaxEngines.Avalara;

    public async Task<bool> ApplyAsync(int invoiceNumber, IReadOnlyList<InvoiceTaxLine> lines, int employeeId, CancellationToken ct = default)
    {
        var settings = options.Value;
        var invoice = await store.GetInvoiceAsync(invoiceNumber, ct);
        var origin = await store.GetParentWarehouseAddressAsync(ct);
        if (invoice is null || origin is null)
        {
            throw new InvalidOperationException("Invoice or Warehouse not found");
        }

        if (lines.Count == 0)
        {
            return false;
        }

        var documents = SalesTaxRules.BuildDocuments(invoice, origin, lines, settings.MaxLinesPerDocument, settings.AutoCommitTax, settings.CurrencyCode);
        var results = new List<TaxResult>(documents.Count);
        foreach (var document in documents)
        {
            var result = await calculator.CalculateAsync(document, ct);
            if (!result.Succeeded)
            {
                throw new InvalidOperationException(ErrorText(result));
            }

            results.Add(result);
        }

        // Parts are sent uncommitted; they are committed only once every part has succeeded.
        if (documents.Count > 1)
        {
            foreach (var document in documents)
            {
                await calculator.CommitAsync(document.DocumentCode, ct);
            }
        }

        if (SalesTaxRules.FirstInvalidLine(results, settings.InvalidTaxCodes) is not null)
        {
            throw new InvalidOperationException(InvalidTaxCodeMessage);
        }

        await store.SaveSalesTaxAsync(SalesTaxRules.TicketTotals(results), employeeId, ct);

        var canada = SalesTaxRules.CanadaTotals(results);
        if (canada.Count > 0)
        {
            await store.SaveCanadaTaxAsync(canada, employeeId, ct);
        }

        return true;
    }

    /// <summary>Legacy RaiseError: the engine's messages under a banner.</summary>
    private static string ErrorText(TaxResult result)
    {
        var text = new StringBuilder();
        foreach (var message in result.Messages.DefaultIfEmpty("The tax call did not succeed."))
        {
            text.Append("*********---This Error Message is returned by Avalara Service---*********\r\n\r\n");
            text.Append(message).Append("\r\n\r\n");
        }

        return text.ToString();
    }
}
