using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Utilities.Contracts;
using Acuative.InsideEdge.Application.Utilities.Services;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.WebApi.Authorization;
using Acuative.InsideEdge.WebApi.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Acuative.InsideEdge.WebApi.Endpoints.Utilities;

/// <summary>Export Invoices (legacy menu "UtilExportInvoices"): exports the invoices to Epicor.</summary>
internal sealed class ExportInvoicesEndpoints : IEndpointGroup
{
    public void Map(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/utilities/export-invoices", ExportAsync)
            .WithTags("Utilities")
            .WithName("ExportInvoices")
            .WithSummary("Run the Epicor GL export (usp_util_gl_export_gl_data) and the Accounting notification. exportAll includes today's invoices.")
            .RequirePermission(LegacyMenus.UtilityExportInvoices, PermissionLevel.Update)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);
    }

    private static async Task<Results<Ok<UtilityMessageDto>, ProblemHttpResult>> ExportAsync(
        ExportInvoicesRequest request, IExportInvoicesService service, CancellationToken ct) =>
        (await service.ExportAsync(request, ct)).ToOk();
}
