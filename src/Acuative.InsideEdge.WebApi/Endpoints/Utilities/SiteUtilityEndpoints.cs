using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Utilities.Contracts;
using Acuative.InsideEdge.Application.Utilities.Services;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.WebApi.Authorization;
using Acuative.InsideEdge.WebApi.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Acuative.InsideEdge.WebApi.Endpoints.Utilities;

/// <summary>Site Utility (legacy menu "SiteUtility").</summary>
internal sealed class SiteUtilityEndpoints : IEndpointGroup
{
    private const string Menu = LegacyMenus.UtilitySiteUtility;

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/utilities/site-utility")
            .WithTags("Utilities")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("lookups", GetLookupsAsync)
            .WithName("GetSiteUtilityLookups")
            .WithSummary("Cherwell clients of the client combo, and regions and countries of the grid's combo columns.")
            .RequirePermission(Menu, PermissionLevel.View);

        group.MapGet("sites/{siteId:int}", GetSiteToAddAsync)
            .WithName("GetSiteUtilitySiteToAdd")
            .WithSummary("The site Add Site adds: an active site that belongs to no client.")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesValidationProblem();

        group.MapGet("{clientId:int}/{clientUid}", GetAsync)
            .WithName("GetSiteUtility")
            .WithSummary("The active sites of the Cherwell client with its site statuses, site types and their defaults.")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPut("{clientId:int}/{clientUid}", SaveAsync)
            .WithName("SaveSiteUtility")
            .WithSummary("Save the changed and added sites (usp_i_u_site_siteclient).")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static async Task<Ok<SiteUtilityLookupsDto>> GetLookupsAsync(ISiteUtilityService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetLookupsAsync(ct));

    private static async Task<Results<Ok<SiteUtilityRowDto>, ProblemHttpResult>> GetSiteToAddAsync(
        int siteId, ISiteUtilityService service, CancellationToken ct) =>
        (await service.GetSiteToAddAsync(siteId, ct)).ToOk();

    private static async Task<Results<Ok<SiteUtilityDto>, ProblemHttpResult>> GetAsync(
        int clientId, string clientUid, ISiteUtilityService service, CancellationToken ct) =>
        (await service.GetAsync(clientId, clientUid, ct)).ToOk();

    private static async Task<Results<Ok<SiteUtilityDto>, ProblemHttpResult>> SaveAsync(
        int clientId, string clientUid, SaveSiteUtilityRequest request, ISiteUtilityService service, CancellationToken ct) =>
        (await service.SaveAsync(clientId, clientUid, request, ct)).ToOk();
}
