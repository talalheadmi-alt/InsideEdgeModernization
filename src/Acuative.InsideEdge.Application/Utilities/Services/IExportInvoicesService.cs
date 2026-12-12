using Acuative.InsideEdge.Application.Utilities.Contracts;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.Application.Utilities.Services;

/// <summary>Export Invoices (legacy menu "UtilExportInvoices", form UtilExportInvoices).</summary>
public interface IExportInvoicesService
{
    Task<Result<UtilityMessageDto>> ExportAsync(ExportInvoicesRequest request, CancellationToken ct = default);
}
