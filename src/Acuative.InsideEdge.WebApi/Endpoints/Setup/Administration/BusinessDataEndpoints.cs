using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Setup.Administration.Contracts;
using Acuative.InsideEdge.Application.Setup.Administration.Services;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.WebApi.Authorization;
using Acuative.InsideEdge.WebApi.Http;
using Microsoft.AspNetCore.Http.HttpResults;
namespace Acuative.InsideEdge.WebApi.Endpoints.Setup.Administration;

/// <summary>
/// Business Data Maintenance (legacy menu "BusinessData Maintenance"): the roots of the business data file and the rows
/// of one root. A root is replaced as a whole; there is no create or delete route (legacy has no root delete).
/// </summary>
internal sealed class BusinessDataEndpoints : IEndpointGroup
{
    private const string Menu = LegacyMenus.BusinessData;

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/business-data")
            .WithTags("Business Data")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet(string.Empty, GetRootsAsync)
            .WithName("GetBusinessDataRoots")
            .WithSummary("Every root of the business data in file order, with its row count.")
            .RequirePermission(Menu, PermissionLevel.View);

        group.MapGet("{root}", GetRootAsync)
            .WithName("GetBusinessDataRoot")
            .WithSummary("The rows of one root in file order.")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPut("{root}", SaveRootAsync)
            .WithName("SaveBusinessDataRoot")
            .WithSummary("Replace the rows of one root (a new root is added; no rows removes it).")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesValidationProblem();
    }

    private static async Task<Ok<IReadOnlyList<BusinessDataRootDto>>> GetRootsAsync(IBusinessDataService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetRootsAsync(ct));

    private static async Task<Results<Ok<BusinessDataRootDetailDto>, ProblemHttpResult>> GetRootAsync(
        string root, IBusinessDataService service, CancellationToken ct) =>
        (await service.GetRootAsync(root, ct)).ToOk();

    private static async Task<Results<Ok<BusinessDataRootDetailDto>, ProblemHttpResult>> SaveRootAsync(
        string root, SaveBusinessDataRootRequest request, IBusinessDataService service, CancellationToken ct) =>
        (await service.SaveRootAsync(root, request, ct)).ToOk();
}
