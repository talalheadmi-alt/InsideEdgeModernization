using System.Data;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Utilities.Persistence;
using Dapper;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Utilities.Queries;

/// <summary>Export Invoices: the two procedures of the legacy InvoiceComponent.ProcessEpicorExport, in the same order.</summary>
public sealed class InvoiceExportQueries(IDapperContext dapper) : IInvoiceExportStore
{
    public async Task ExportAsync(bool exportAll, CancellationToken ct = default)
    {
        var parameters = new DynamicParameters();
        parameters.Add("@ExportAll", exportAll ? "Y" : "N", DbType.AnsiStringFixedLength, size: 1);
        await dapper.ExecuteAsync("dbo.usp_util_gl_export_gl_data", parameters, CommandType.StoredProcedure, ct);
        await dapper.ExecuteAsync("dbo.usp_util_gl_export_notifications", null, CommandType.StoredProcedure, ct);
    }
}
