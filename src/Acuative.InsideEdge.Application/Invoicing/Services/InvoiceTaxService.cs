using System.Globalization;
using Acuative.InsideEdge.Application.Interfaces.Integrations;
using Acuative.InsideEdge.Application.Interfaces.Notifications;
using Acuative.InsideEdge.Application.Invoicing.Contracts;
using Acuative.InsideEdge.Application.Invoicing.Persistence;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Acuative.InsideEdge.Application.Invoicing.Services;

/// <summary>
/// Legacy InvoiceProcess.Process with InvoiceComponent.ApplySalesTax. For each invoice, in order: approve it (status A);
/// stop there when usp_invoice_validate_pretax finds a variance (the procedure sets status E); otherwise tax it with
/// EZTax when any line is a communication line (marking the invoice as communication first) or with Avalara, each only
/// when its PostTo setting is on. A failed tax call puts the invoice into Error (Sales Tax) (ES) and emails the error.
/// An approval that fails stops the run, as in legacy. Printing the invoice is not part of this run.
/// </summary>
public sealed class InvoiceTaxService(
    IInvoiceTaxStore store,
    IEnumerable<IInvoiceTaxEngine> engines,
    IEmailSender email,
    IOptions<InvoiceTaxOptions> options,
    ILogger<InvoiceTaxService> logger) : IInvoiceTaxService
{
    public const string ApprovedStatus = "A";
    public const string SalesTaxErrorStatus = "ES";
    public const string SuccessMessage = "All invoices have been approved and finalized.";
    public const string ErrorMessage = "Some invoices encountered errors and could not be approved.";

    public async Task<InvoiceTaxSummary> ApplyAsync(ApplyInvoiceTaxRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.InvoiceNumbers.Count == 0)
        {
            throw new ArgumentException("Invoice number not found.", nameof(request));
        }

        if (request.EmployeeId == 0)
        {
            throw new ArgumentException("Employee id not found.", nameof(request));
        }

        var results = new List<InvoiceTaxResult>(request.InvoiceNumbers.Count);
        foreach (var invoice in request.InvoiceNumbers)
        {
            results.Add(await ApplyOneAsync(invoice, request.EmployeeId, ct));
        }

        return new InvoiceTaxSummary(results, results.All(r => !r.Warning) ? SuccessMessage : ErrorMessage);
    }

    private async Task<InvoiceTaxResult> ApplyOneAsync(int invoice, int employeeId, CancellationToken ct)
    {
        await store.UpdateStatusAsync(invoice, ApprovedStatus, employeeId, ct);

        try
        {
            if (!await store.ValidatePretaxAsync(invoice, ct))
            {
                return new InvoiceTaxResult(invoice, InvoiceTaxOutcome.PretaxVariance, Text(
                    $"Error - Invoice total does not match the Ticket details. Invoice#: {invoice} has been put into Error status."));
            }

            return await ApplySalesTaxAsync(invoice, employeeId, ct)
                ? new InvoiceTaxResult(invoice, InvoiceTaxOutcome.Applied, Text($"Sales Tax Applied, Invoice#; {invoice}"))
                : new InvoiceTaxResult(invoice, InvoiceTaxOutcome.NotApplied, Text($"Sales Tax NOT Applied, Invoice#; {invoice}"));
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            logger.LogError(ex, "Sales tax of invoice {InvoiceNumber} failed; it is put into Error (Sales Tax) status.", invoice);
            await store.UpdateStatusAsync(invoice, SalesTaxErrorStatus, employeeId, ct);
            await SendErrorEmailAsync(invoice, employeeId, ex, ct);
            return new InvoiceTaxResult(invoice, InvoiceTaxOutcome.TaxError, Text(
                $"Error in getting sales tax, Invoice#: {invoice} has been put into Error (Sales Tax) status."));
        }
    }

    /// <summary>Legacy InvoiceComponent.ApplySalesTax: true when taxed (or when the invoice's engine is off).</summary>
    private async Task<bool> ApplySalesTaxAsync(int invoice, int employeeId, CancellationToken ct)
    {
        var settings = options.Value;
        var lines = await store.GetTaxLinesAsync(invoice, ct);

        if (lines.Any(l => l.IsCommunication))
        {
            await store.SetCommunicationsIndicatorAsync(invoice, true, employeeId, ct);
            return !settings.PostToEzTax || await Engine(TaxEngines.EzTax).ApplyAsync(invoice, lines, employeeId, ct);
        }

        return !settings.PostToAvalaraSalesTax || await Engine(TaxEngines.Avalara).ApplyAsync(invoice, lines, employeeId, ct);
    }

    private IInvoiceTaxEngine Engine(string name) =>
        engines.FirstOrDefault(e => e.Engine == name)
        ?? throw new InvalidOperationException($"The {name} tax engine is not available.");

    /// <summary>Legacy SendErrorEmail; a failure to send is logged and does not change the invoice's result.</summary>
    private async Task SendErrorEmailAsync(int invoice, int employeeId, Exception error, CancellationToken ct)
    {
        var to = options.Value.ErrorEmailTo;
        if (string.IsNullOrWhiteSpace(to))
        {
            return;
        }

        try
        {
            await email.SendAsync(new EmailMessage(
                to,
                $"Error Processing Invoice#: {invoice}",
                $"Error Processing Sales Tax Invoice#: {invoice}\nInvoice By : {employeeId}\nError: {error.Message}\n Addition Info For Debug: {error.StackTrace}"),
                ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "The sales tax error email of invoice {InvoiceNumber} could not be sent.", invoice);
        }
    }

    private static string Text(FormattableString message) => message.ToString(CultureInfo.InvariantCulture);
}
