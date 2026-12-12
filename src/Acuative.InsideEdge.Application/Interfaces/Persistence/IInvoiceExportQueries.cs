namespace Acuative.InsideEdge.Application.Interfaces.Persistence;

/// <summary>Writes of the Export Invoices screen: the legacy InvoiceComponent.ProcessEpicorExport procedures.</summary>
public interface IInvoiceExportStore
{
    /// <summary>usp_util_gl_export_gl_data @ExportAll ('Y'/'N'), then usp_util_gl_export_notifications.</summary>
    Task ExportAsync(bool exportAll, CancellationToken ct = default);
}
