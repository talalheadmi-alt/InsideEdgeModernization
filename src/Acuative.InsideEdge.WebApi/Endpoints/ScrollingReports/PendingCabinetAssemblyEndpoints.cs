using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.ScrollingReports.Contracts;
using Acuative.InsideEdge.Application.ScrollingReports.Services;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.WebApi.Authorization;
using Acuative.InsideEdge.WebApi.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Acuative.InsideEdge.WebApi.Endpoints.ScrollingReports;

/// <summary>Pending Cabinet Assemblies (legacy menu "PendingCabinetAssemblies").</summary>
internal sealed class PendingCabinetAssemblyEndpoints : IEndpointGroup
{
    private const string Menu = LegacyMenus.PendingCabinetAssemblies;

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/scrolling-reports/pending-cabinet-assemblies")
            .WithTags("Scrolling Reports")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("options", GetOptionsAsync)
            .WithName("GetPendingCabinetAssemblyOptions")
            .WithSummary("The warehouses, the refresh interval (0 = none) and whether the user may stop the refresh (operation tchkRefreshPCA).")
            .RequirePermission(Menu, PermissionLevel.View);

        group.MapGet("contracts", GetContractsAsync)
            .WithName("GetPendingCabinetAssemblyContracts")
            .WithSummary("The contracts of an active client (usp_BillingAssurance_GetClientContractDetails 'NONE'). ?clientId=")
            .RequirePermission(Menu, PermissionLevel.View);

        group.MapGet(string.Empty, SearchAsync)
            .WithName("SearchPendingCabinetAssemblies")
            .WithSummary("Open cabinet product tickets waiting for their EFI install (legacy SR_PendingCabinetAssemblies.sql). ?warehouseId=&clientId=&contractCode=")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("products/{ticketNumber:int}", GetProductsAsync)
            .WithName("GetPendingCabinetAssemblyProducts")
            .WithSummary("The products of a product ticket (usp_ViewProducts 'PendingCabinetAssemblies').")
            .RequirePermission(Menu, PermissionLevel.View);
    }

    private static async Task<Ok<ScrollingReportOptionsDto>> GetOptionsAsync(IPendingCabinetAssemblyService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetOptionsAsync(ct));

    private static async Task<Ok<IReadOnlyList<CabinetContractOption>>> GetContractsAsync(
        int? clientId, IPendingCabinetAssemblyService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetContractsAsync(clientId, ct));

    private static async Task<Results<Ok<ScrollingReportRows<PendingCabinetAssemblyDto>>, ProblemHttpResult>> SearchAsync(
        int? warehouseId, int? clientId, string? contractCode, IPendingCabinetAssemblyService service, CancellationToken ct) =>
        (await service.SearchAsync(new PendingCabinetAssemblySearch(warehouseId, clientId, contractCode), ct)).ToOk();

    private static async Task<Ok<IReadOnlyList<CabinetProductDto>>> GetProductsAsync(
        int ticketNumber, IPendingCabinetAssemblyService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetProductsAsync(ticketNumber, ct));
}
