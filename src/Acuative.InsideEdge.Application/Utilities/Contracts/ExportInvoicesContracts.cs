namespace Acuative.InsideEdge.Application.Utilities.Contracts;

/// <summary>Export Invoices: the legacy "Export All Invoices" check box (usp_util_gl_export_gl_data @ExportAll Y/N).</summary>
public sealed record ExportInvoicesRequest(bool ExportAll);
