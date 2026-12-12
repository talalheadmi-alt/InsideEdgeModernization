using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Setup.Sites.Contracts;
using Acuative.InsideEdge.Application.Setup.Sites.Services;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.WebApi.Authorization;
using Acuative.InsideEdge.WebApi.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Acuative.InsideEdge.WebApi.Endpoints.Setup.Sites;

/// <summary>
/// Sites (legacy menu "Sites", SitesMaint.cs) with the Site Contacts, Site Comments and Site History popups. Reads need
/// View and writes Update on the menu (the legacy popups are opened with the form mode of the Sites screen).
/// Hand-written; no DELETE of a site (deactivate with activeInd = N). dbo.site is large: the list is a search with
/// paging, never the whole table.
/// </summary>
internal sealed class SiteEndpoints : IEndpointGroup
{
    private const string Menu = LegacyMenus.Site;
    private const string GetName = "GetSite";
    private const string GetContactName = "GetSiteContact";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/sites")
            .WithTags("Sites")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", SearchAsync)
            .WithName("SearchSites")
            .WithSummary("Search sites by one legacy Search By option (?searchBy=siteName&search=ACME; siteId, assignedClient, locationCode, siteCode, siteCountry, siteName, sitePhone, siteZip, storeNumber), paged.")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{siteId:int}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one site with the display values of the form.")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateSite")
            .WithSummary("Create a site (usp_site; the id is generated, Region and Zone come from the zip).")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{siteId:int}", UpdateAsync)
            .WithName("UpdateSite")
            .WithSummary("Update a site. Send the rowVersion you read. A locked site can only be unlocked (Edit Locked Sites).")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapGet("options", GetOptionsAsync)
            .WithName("GetSiteOptions")
            .WithSummary("The user's sub-form permission editLockedSitesPermission (Edit Locked Sites).")
            .RequirePermission(Menu, PermissionLevel.View);

        var lookups = group.MapGroup("lookups");
        lookups.MapGet("countries", GetCountriesAsync)
            .WithName("GetSiteCountryOptions")
            .WithSummary("Active countries with their zip and phone masks and the US territory flag.")
            .RequirePermission(Menu, PermissionLevel.View);
        lookups.MapGet("search-countries", GetSearchCountriesAsync)
            .WithName("GetSiteSearchCountryOptions")
            .WithSummary("Countries that have sites (the Site Country search).")
            .RequirePermission(Menu, PermissionLevel.View);
        lookups.MapGet("clients", GetClientsAsync)
            .WithName("GetSiteClientOptions")
            .WithSummary("Active Cherwell clients (the Assigned Client dropdown and search).")
            .RequirePermission(Menu, PermissionLevel.View);
        lookups.MapGet("client-codes", GetClientCodesAsync)
            .WithName("GetSiteClientCodes")
            .WithSummary("Site statuses, site types and client banners of a client (?clientUid=), with the defaults.")
            .RequirePermission(Menu, PermissionLevel.View);
        lookups.MapGet("zip", LookupZipAsync)
            .WithName("LookupSiteZip")
            .WithSummary("The cities of a zip (?zip=&country=) and the Region and Zone it gives.")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesValidationProblem();
        lookups.MapGet("contact-types", GetContactTypesAsync)
            .WithName("GetSiteContactTypeOptions")
            .WithSummary("Active contact types of site contacts (without the order contact types).")
            .RequirePermission(Menu, PermissionLevel.View);

        var contacts = group.MapGroup("{siteId:int}/contacts");
        contacts.MapGet("", GetContactsAsync)
            .WithName("GetSiteContacts")
            .WithSummary("The contacts of the site.")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);
        contacts.MapGet("{contactId:int}", GetContactAsync)
            .WithName(GetContactName)
            .WithSummary("One site contact with its phone numbers.")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);
        contacts.MapPost("", CreateContactAsync)
            .WithName("CreateSiteContact")
            .WithSummary("Add a contact with its phone numbers (refused for a locked site).")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        contacts.MapPut("{contactId:int}", UpdateContactAsync)
            .WithName("UpdateSiteContact")
            .WithSummary("Update a contact and its complete phone list (numbers left out are deleted). Send the rowVersions you read.")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        contacts.MapDelete("{contactId:int}", DeleteContactAsync)
            .WithName("DeleteSiteContact")
            .WithSummary("Delete a contact, its phone numbers and its site link; refused while another record uses it.")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        var comments = group.MapGroup("{siteId:int}/comments");
        comments.MapGet("", GetCommentAsync)
            .WithName("GetSiteComment")
            .WithSummary("The comment of the site (no comments text and no rowVersion when it has none).")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);
        comments.MapPut("", SaveCommentAsync)
            .WithName("SaveSiteComment")
            .WithSummary("Add the comment of the site or change it (send the rowVersion you read). Refused for a locked site.")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        comments.MapDelete("", DeleteCommentAsync)
            .WithName("DeleteSiteComment")
            .WithSummary("Delete the comment of the site. Refused for a locked site.")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapGet("{siteId:int}/history", GetHistoryAsync)
            .WithName("GetSiteHistory")
            .WithSummary("The changes of the site (site_chg), oldest first.")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static async Task<Results<Ok<PagedResult<SiteSummaryDto>>, ProblemHttpResult>> SearchAsync(
        string? searchBy, string? search, int? page, int? pageSize, string? sortBy, bool? desc, ISiteService service, CancellationToken ct) =>
        (await service.SearchAsync(
            new SiteSearchRequest { SearchBy = searchBy, Search = search, Page = page, PageSize = pageSize, SortBy = sortBy, Desc = desc ?? false },
            ct)).ToOk();

    private static async Task<Results<Ok<SiteDto>, ProblemHttpResult>> GetAsync(int siteId, ISiteService service, CancellationToken ct) =>
        (await service.GetAsync(siteId, ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<SiteDto>, ProblemHttpResult>> CreateAsync(
        CreateSiteRequest request, ISiteService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { siteId = dto.SiteId });

    private static async Task<Results<Ok<SiteDto>, ProblemHttpResult>> UpdateAsync(
        int siteId, UpdateSiteRequest request, ISiteService service, CancellationToken ct) =>
        (await service.UpdateAsync(siteId, request, ct)).ToOk();

    private static async Task<Ok<SiteOptions>> GetOptionsAsync(ISiteService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetOptionsAsync(ct));

    private static async Task<Ok<IReadOnlyList<SiteCountryOption>>> GetCountriesAsync(ISiteService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetCountriesAsync(ct));

    private static async Task<Ok<IReadOnlyList<SiteCodeOption>>> GetSearchCountriesAsync(ISiteService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetSearchCountriesAsync(ct));

    private static async Task<Ok<IReadOnlyList<SiteClientOption>>> GetClientsAsync(ISiteService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetClientsAsync(ct));

    private static async Task<Ok<SiteClientCodes>> GetClientCodesAsync(string? clientUid, ISiteService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetClientCodesAsync(clientUid, ct));

    private static async Task<Results<Ok<SiteZipLookup>, ProblemHttpResult>> LookupZipAsync(
        string? zip, string? country, ISiteService service, CancellationToken ct) =>
        (await service.LookupZipAsync(zip, country, ct)).ToOk();

    private static async Task<Ok<IReadOnlyList<SiteCodeOption>>> GetContactTypesAsync(ISiteContactService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetContactTypesAsync(ct));

    private static async Task<Results<Ok<IReadOnlyList<SiteContactSummary>>, ProblemHttpResult>> GetContactsAsync(
        int siteId, ISiteContactService service, CancellationToken ct) =>
        (await service.GetAllAsync(siteId, ct)).ToOk();

    private static async Task<Results<Ok<SiteContactDto>, ProblemHttpResult>> GetContactAsync(
        int siteId, int contactId, ISiteContactService service, CancellationToken ct) =>
        (await service.GetAsync(siteId, contactId, ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<SiteContactDto>, ProblemHttpResult>> CreateContactAsync(
        int siteId, SaveSiteContactRequest request, ISiteContactService service, CancellationToken ct) =>
        (await service.CreateAsync(siteId, request, ct)).ToCreated(GetContactName, dto => new { siteId = dto.SiteId, contactId = dto.ContactId });

    private static async Task<Results<Ok<SiteContactDto>, ProblemHttpResult>> UpdateContactAsync(
        int siteId, int contactId, SaveSiteContactRequest request, ISiteContactService service, CancellationToken ct) =>
        (await service.UpdateAsync(siteId, contactId, request, ct)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteContactAsync(
        int siteId, int contactId, ISiteContactService service, CancellationToken ct) =>
        (await service.DeleteAsync(siteId, contactId, ct)).ToNoContent();

    private static async Task<Results<Ok<SiteCommentDto>, ProblemHttpResult>> GetCommentAsync(
        int siteId, ISiteCommentService service, CancellationToken ct) =>
        (await service.GetAsync(siteId, ct)).ToOk();

    private static async Task<Results<Ok<SiteCommentDto>, ProblemHttpResult>> SaveCommentAsync(
        int siteId, SaveSiteCommentRequest request, ISiteCommentService service, CancellationToken ct) =>
        (await service.SaveAsync(siteId, request, ct)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteCommentAsync(
        int siteId, ISiteCommentService service, CancellationToken ct) =>
        (await service.DeleteAsync(siteId, ct)).ToNoContent();

    private static async Task<Results<Ok<IReadOnlyList<SiteHistoryEntry>>, ProblemHttpResult>> GetHistoryAsync(
        int siteId, ISiteService service, CancellationToken ct) =>
        (await service.GetHistoryAsync(siteId, ct)).ToOk();
}
