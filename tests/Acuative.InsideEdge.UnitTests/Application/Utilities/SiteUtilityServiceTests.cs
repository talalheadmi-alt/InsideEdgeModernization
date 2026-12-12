using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Setup.Sites.Contracts;
using Acuative.InsideEdge.Application.Utilities.Contracts;
using Acuative.InsideEdge.Application.Utilities.Services;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.SharedKernel.Results;
using static Acuative.InsideEdge.UnitTests.Application.Utilities.FakeSiteUtilityDb;

namespace Acuative.InsideEdge.UnitTests.Application.Utilities;

/// <summary>
/// Legacy Utilities\SiteUtility.cs and SiteUtilityEnterSite.cs: the client's sites grid, the status and site type
/// defaults, the Store Num and Site Code uniqueness of CellValidating, the Sites / Edit Locked Sites permission, Add Site
/// (CanAddSiteToSiteClient) and Save (usp_i_u_site_siteclient with the changed rows only).
/// </summary>
public sealed class SiteUtilityServiceTests
{
    private const int UserId = 12419;
    private const int ClientId = FakeClientLookups.ClientId;
    private const string ClientUid = FakeClientLookups.ClientUid;

    private readonly FakeSiteUtilityDb _db = new();
    private readonly FakeClientLookups _clients = new();
    private readonly FakeOperationPermissions _permissions = new();

    private SiteUtilityService Service(int? userId = UserId) => new(_db, _db, _clients, _permissions, new FakeCurrentUser(userId));

    private void AllowLockedSites() =>
        _permissions.Operations[(LegacyMenus.Site, LegacyMenus.SiteEditLockedSitesOperation)] = PermissionLevel.Update;

    private Task<Result<SiteUtilityDto>> SaveAsync(params SiteUtilityRowDto[] rows) =>
        Service().SaveAsync(ClientId, ClientUid, new SaveSiteUtilityRequest(rows));

    private static string[] SiteErrors(Result<SiteUtilityDto> result)
    {
        Assert.True(result.IsFailure);
        return result.Error.ValidationErrors![SiteUtilityService.SitesField];
    }

    [Fact]
    public async Task Lookups_are_the_cherwell_clients_zones_and_countries()
    {
        var lookups = await Service().GetLookupsAsync();

        Assert.Equal((ClientId, "CLIENT"), (Assert.Single(lookups.Clients).ClientId, lookups.Clients[0].ClientName));
        Assert.Equal("NORTH", Assert.Single(lookups.Zones).Description);
        Assert.Equal("USA", Assert.Single(lookups.Countries).Code);
    }

    [Fact]
    public async Task An_unknown_client_is_not_found()
    {
        Assert.Equal(GenericErrors.NotFound, (await Service().GetAsync(99, "nope")).Error);
        Assert.Equal(GenericErrors.NotFound, (await Service().GetAsync(ClientId, "other")).Error);
    }

    [Fact]
    public async Task The_grid_has_the_client_sites_statuses_and_types()
    {
        _db.Sites.AddRange([Site(1), Site(2)]);

        var grid = (await Service().GetAsync(ClientId, $" {ClientUid} ")).Value;

        Assert.Equal((ClientId, ClientUid), (grid.ClientId, grid.ClientUid));
        Assert.Equal([1, 2], grid.Sites.Select(s => s.SiteId));
        Assert.Equal(["A", "N"], grid.Statuses.Select(s => s.Code));
        Assert.Equal(["STE", "WH"], grid.SiteTypes.Select(s => s.Code));
    }

    [Fact]
    public async Task The_defaults_are_N_and_STE_when_the_client_has_no_default()
    {
        var grid = (await Service().GetAsync(ClientId, ClientUid)).Value;

        Assert.Equal("N", grid.DefaultStatusCode);
        Assert.Equal("STE", grid.DefaultSiteTypeCode);
    }

    [Fact]
    public async Task The_client_default_wins_over_N_and_STE()
    {
        _clients.Statuses.Add(new SiteLookupCodeDto("C", "CLOSED", "Y"));
        _clients.Types.Add(new SiteLookupCodeDto("KSK", "KIOSK", "y"));

        var grid = (await Service().GetAsync(ClientId, ClientUid)).Value;

        Assert.Equal("C", grid.DefaultStatusCode);
        Assert.Equal("KSK", grid.DefaultSiteTypeCode);
    }

    [Fact]
    public async Task There_is_no_default_when_the_client_offers_neither_N_nor_STE()
    {
        _clients.Statuses.RemoveAll(s => s.Code == "N");
        _clients.Types.RemoveAll(t => t.Code == "STE");

        var grid = (await Service().GetAsync(ClientId, ClientUid)).Value;

        Assert.Null(grid.DefaultStatusCode);
        Assert.Null(grid.DefaultSiteTypeCode);
    }

    [Fact]
    public async Task Locked_sites_are_editable_only_with_the_Edit_Locked_Sites_permission()
    {
        Assert.False((await Service().GetAsync(ClientId, ClientUid)).Value.CanEditLockedSites);

        AllowLockedSites();

        Assert.True((await Service().GetAsync(ClientId, ClientUid)).Value.CanEditLockedSites);
        Assert.Contains(UserId, _permissions.EmployeesAsked);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    public async Task Add_Site_refuses_a_site_that_is_inactive_or_in_a_client(int siteId)
    {
        var result = await Service().GetSiteToAddAsync(siteId);

        Assert.Equal([$"Site {siteId} is not an active site or already belongs to a client."], result.Error.ValidationErrors!["siteId"]);
    }

    [Fact]
    public async Task Add_Site_returns_the_site_marked_as_new_to_the_client()
    {
        _db.Addable.Add(5);

        var site = (await Service().GetSiteToAddAsync(5)).Value;

        Assert.Equal(5, site.SiteId);
        Assert.True(site.NewSiteClient);
    }

    [Fact]
    public async Task Save_needs_a_signed_in_user_and_a_known_client()
    {
        Assert.Equal(AuthErrors.NotAuthenticated, (await Service(null).SaveAsync(ClientId, ClientUid, new SaveSiteUtilityRequest([]))).Error);
        Assert.Equal(GenericErrors.NotFound, (await Service().SaveAsync(99, ClientUid, new SaveSiteUtilityRequest([]))).Error);
        Assert.Empty(_db.Saves);
    }

    [Fact]
    public async Task Save_without_changed_rows_saves_nothing_and_returns_the_grid()
    {
        _db.Sites.Add(Site(1, "100"));

        var result = await SaveAsync(Site(1, "999"), Site(0, updated: true));

        Assert.True(result.IsSuccess);
        Assert.Empty(_db.Saves);
        Assert.Equal("100", Assert.Single(result.Value.Sites).StoreNumber);
    }

    [Fact]
    public async Task Save_sends_only_changed_rows_once_with_the_client_uid_and_the_user()
    {
        _db.Sites.AddRange([Site(1, "100"), Site(2, "200"), Site(3, "300")]);

        var result = await SaveAsync(Site(1, "101", updated: true), Site(2), Site(3, "300", clientUpdated: true), Site(1, "102", updated: true));

        Assert.True(result.IsSuccess);
        var (rows, user) = Assert.Single(_db.Saves);
        Assert.Equal(UserId, user);
        Assert.Equal([1, 3], rows.Select(r => r.SiteId));
        Assert.Equal("102", rows[0].StoreNumber);
        Assert.All(rows, r => Assert.Equal(ClientUid, r.ClientUserId));
    }

    [Fact]
    public async Task An_added_site_that_is_already_the_client_site_is_saved_as_a_change()
    {
        _db.Sites.Add(Site(1, "100"));

        await SaveAsync(Site(1, "100", updated: true, added: true));

        Assert.False(Assert.Single(Assert.Single(_db.Saves).Rows).NewSiteClient);
    }

    [Fact]
    public async Task An_added_site_must_still_be_addable()
    {
        Assert.Equal(["Site 5 is not an active site or already belongs to a client."], SiteErrors(await SaveAsync(Site(5, added: true))));

        _db.Addable.Add(5);

        Assert.True((await SaveAsync(Site(5, added: true))).IsSuccess);
        Assert.True(Assert.Single(Assert.Single(_db.Saves).Rows).NewSiteClient);
    }

    [Fact]
    public async Task A_changed_site_must_belong_to_the_client()
    {
        Assert.Equal(["Site 9 does not belong to this client."], SiteErrors(await SaveAsync(Site(9, updated: true))));
    }

    [Fact]
    public async Task A_locked_site_changes_only_with_the_permission()
    {
        _db.Sites.Add(Site(1, "100"));
        _db.Locked.Add(1);

        Assert.Equal(
            ["Site 1 is locked. You do not have permission to edit locked sites."],
            SiteErrors(await SaveAsync(Site(1, "101", updated: true))));

        AllowLockedSites();

        Assert.True((await SaveAsync(Site(1, "101", updated: true))).IsSuccess);
    }

    [Fact]
    public async Task Store_numbers_must_be_unique_among_the_client_sites()
    {
        _db.Sites.AddRange([Site(1, "100"), Site(2, "200")]);

        Assert.Equal(["Store Num must be unique."], SiteErrors(await SaveAsync(Site(2, " 100 ", updated: true))));
        Assert.Empty(_db.Saves);
    }

    [Fact]
    public async Task Site_codes_must_be_unique_among_the_client_sites()
    {
        _db.Sites.AddRange([Site(1, code: "A"), Site(2, code: "B")]);

        Assert.Equal(["Site Code must be unique."], SiteErrors(await SaveAsync(Site(2, code: "A", updated: true))));
    }

    [Fact]
    public async Task Values_swapped_in_one_save_are_unique()
    {
        _db.Sites.AddRange([Site(1, "100", "A"), Site(2, "200", "B")]);

        Assert.True((await SaveAsync(Site(1, "200", "B", updated: true), Site(2, "100", "A", updated: true))).IsSuccess);
    }

    [Fact]
    public async Task Blank_store_numbers_and_site_codes_may_repeat()
    {
        _db.Sites.AddRange([Site(1, " ", null), Site(2, "", null)]);

        _db.Addable.Add(3);
        Assert.True((await SaveAsync(Site(3, null, " ", added: true), Site(1, null, "", updated: true))).IsSuccess);
    }

    [Fact]
    public async Task Every_error_of_a_save_is_reported_together()
    {
        _db.Sites.AddRange([Site(1, "100", "A"), Site(2, "200", "B")]);
        _db.Locked.Add(2);

        var errors = SiteErrors(await SaveAsync(Site(2, "100", "A", updated: true), Site(9, updated: true)));

        Assert.Equal(4, errors.Length);
    }
}
