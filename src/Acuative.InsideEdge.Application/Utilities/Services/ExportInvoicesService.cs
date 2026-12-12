using Acuative.InsideEdge.Application.Common.Resources;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Utilities.Contracts;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.Application.Utilities.Services;

/// <summary>
/// Export Invoices (legacy Invoice\UtilExportInvoices.cs, InvoiceComponent.ProcessEpicorExport): exports the invoices to
/// Epicor and notifies Accounting through the legacy procedures. "Export All Invoices" includes today's invoices.
/// </summary>
public sealed class ExportInvoicesService(IInvoiceExportStore store) : IExportInvoicesService
{
    public async Task<Result<UtilityMessageDto>> ExportAsync(ExportInvoicesRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        await store.ExportAsync(request.ExportAll, ct);
        return new UtilityMessageDto(ErrorMessages.UtilityInvoicesExported);
    }
}
