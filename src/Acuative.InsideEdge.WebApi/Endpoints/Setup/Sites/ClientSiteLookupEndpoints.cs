using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Setup.Sites.Contracts;
using Acuative.InsideEdge.Application.Setup.Sites.Services;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.WebApi.Authorization;
using Acuative.InsideEdge.WebApi.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Acuative.InsideEdge.WebApi.Endpoints.Setup.Sites;

/// <summary>
/// Client Site Lookups (legacy menu "ClientSiteInfo"): the site statuses and site types a Cherwell client uses.
/// Not a setup table: one client at a time, saved as a whole list (no single-row create or delete).
/// </summary>
internal sealed class ClientSiteLookupEndpoints : IEndpointGroup
{
    private const string Menu = LegacyMenus.ClientSiteInfo;

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/client-site-lookups")
            .WithTags("Client Site Lookups")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("clients", GetClientsAsync)
            .WithName("GetClientSiteLookupClients")
            .WithSummary("Active Cherwell clients (chw_approved_clients).")
            .RequirePermission(Menu, PermissionLevel.View);

        group.MapGet("{clientId:int}/{clientUid}", GetAsync)
            .WithName("GetClientSiteLookups")
            .WithSummary("The site statuses and site types of one Cherwell client, and the codes it does not use yet.")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPut("{clientId:int}/{clientUid}", SaveAsync)
            .WithName("SaveClientSiteLookups")
            .WithSummary("Replace the site statuses and/or site types of a client and set their defaults (a non-empty list needs a default).")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Ok<IReadOnlyList<CherwellClientOption>>> GetClientsAsync(IClientSiteLookupService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetClientsAsync(ct));

    private static async Task<Results<Ok<ClientSiteLookupsDto>, ProblemHttpResult>> GetAsync(
        int clientId, string clientUid, IClientSiteLookupService service, CancellationToken ct) =>
        (await service.GetAsync(clientId, clientUid, ct)).ToOk();

    private static async Task<Results<Ok<ClientSiteLookupsDto>, ProblemHttpResult>> SaveAsync(
        int clientId, string clientUid, SaveClientSiteLookupsRequest request, IClientSiteLookupService service, CancellationToken ct) =>
        (await service.SaveAsync(clientId, clientUid, request, ct)).ToOk();
}
