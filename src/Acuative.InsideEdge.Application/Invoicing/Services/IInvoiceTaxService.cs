using Acuative.InsideEdge.Application.Invoicing.Contracts;

namespace Acuative.InsideEdge.Application.Invoicing.Services;

/// <summary>
/// The legacy TelSource.InsidEdge.Process run that Approve Invoice and Invoice File Export start after a user approves
/// invoices: each invoice is approved, checked for pretax variances and taxed.
/// </summary>
public interface IInvoiceTaxService
{
    Task<InvoiceTaxSummary> ApplyAsync(ApplyInvoiceTaxRequest request, CancellationToken ct = default);
}
