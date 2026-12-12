using Acuative.InsideEdge.Application;
using Acuative.InsideEdge.Application.Common.Exceptions;
using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Setup.Sites.Contracts;
using Acuative.InsideEdge.Application.Setup.Sites.Persistence;
using Acuative.InsideEdge.Application.Setup.Sites.Services;
using Acuative.InsideEdge.Application.Setup.Sites.Validators;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.UnitTests.Application;

/// <summary>Search options, legacy normalisation and the save rules of the Sites screen (SitesMaint.cs, usp_site).</summary>
public sealed class SiteServiceTests
{
    private static readonly byte[] Version = [0, 0, 0, 0, 0, 0, 7, 209];
    private readonly FakeSiteDb _db = new();
    private readonly FakeOperationPermissions _permissions = new();
    private readonly SiteService _service;

    public SiteServiceTests()
    {
        DependencyInjection.ConfigureValidation();
        _service = new SiteService(
            new StubUnitOfWork<object>(new StubRepository<object>()), new CreateSiteRequestValidator(), new UpdateSiteRequestValidator(),
            _db, _db, _permissions, new FakeCurrentUser(42));
    }

    private void AllowEditLockedSites() =>
        _permissions.Operations[(LegacyMenus.Site, LegacyMenus.SiteEditLockedSitesOperation)] = PermissionLevel.Update;

    private static CreateSiteRequest Valid() => new()
    {
        SiteName = "  acme store #1 ",
        SiteAddr1 = "1 main st",
        SiteAddr2 = " ",
        SiteCity = "irvine",
        SiteState = "ca",
        SiteZip = "92618-1234",
        SiteCountry = "us",
        SitePhoneNum = "(949) 555-1234",
        StoreNum = "s-12",
        CustSiteCd = "code.1",
        Nickname = "front store",
        StatusCd = "n",
        SiteTypeCd = "ste",
    };

    private static UpdateSiteRequest Update(SiteDto stored) => new()
    {
        SiteName = stored.SiteName,
        SiteAddr1 = stored.SiteAddr1,
        SiteCity = stored.SiteCity,
        SiteState = stored.SiteState,
        SiteZip = stored.SiteZip,
        SiteCountry = stored.SiteCountry,
        SitePhoneNum = stored.SitePhoneNum,
        StatusCd = stored.StatusCd,
        SiteTypeCd = stored.SiteTypeCd,
        SiteBusinessId = stored.SiteBusinessId,
        ClientUid = stored.ClientUid,
        CaLocationCd = stored.CaLocationCd,
        ActiveInd = stored.ActiveInd,
        SiteLockedInd = stored.SiteLockedInd,
        RowVersion = Version,
    };

    private static string[] Errors<T>(Result<T> result, string field)
    {
        Assert.True(result.IsFailure, "Expected a validation failure.");
        Assert.Equal("validation.failed", result.Error.Code);
        return result.Error.ValidationErrors!.GetValueOrDefault(field) ?? [];
    }

    private static void Succeeded<T>(Result<T> result) =>
        Assert.True(result.IsSuccess, result.IsFailure ? result.Error.Code + ": " + string.Join(" ", result.Error.ValidationErrors?.SelectMany(e => e.Value) ?? [result.Error.Message]) : null);

    [Fact]
    public async Task Required_fields_are_reported_with_the_legacy_captions()
    {
        var result = await _service.CreateAsync(new CreateSiteRequest { SiteName = " ", ActiveInd = "x" });

        Assert.Equal(["Site Name is required."], Errors(result, "SiteName"));
        Assert.Equal(["Address 1 is required."], Errors(result, "SiteAddr1"));
        Assert.Equal(["Zip Code is required."], Errors(result, "SiteZip"));
        Assert.Equal(["Country is required."], Errors(result, "SiteCountry"));
        Assert.Equal(["Site Status is required."], Errors(result, "StatusCd"));
        Assert.Equal(["Site Type is required."], Errors(result, "SiteTypeCd"));
        Assert.Equal(["Use Y or N."], Errors(result, "ActiveInd"));
        Assert.Null(_db.Saved);
    }

    [Fact]
    public async Task A_new_site_is_saved_by_usp_site_like_the_legacy_screen()
    {
        var result = await _service.CreateAsync(Valid());

        Succeeded(result);
        var saved = _db.Saved!;
        Assert.Equal(0, saved.SiteId);
        Assert.Equal("ACME STORE #1", saved.SiteName);
        Assert.Equal("1 MAIN ST", saved.SiteAddr1);
        Assert.Null(saved.SiteAddr2);
        Assert.Equal("IRVINE", saved.SiteCity);
        Assert.Equal("CA", saved.SiteState);
        Assert.Equal("926181234", saved.SiteZip);
        Assert.Equal("US", saved.SiteCountry);
        Assert.Equal("9495551234", saved.SitePhoneNum);
        Assert.Equal("S-12", saved.StoreNum);
        Assert.Equal("CODE.1", saved.CustSiteCd);
        Assert.Equal("FRONT STORE", saved.Nickname);
        Assert.Equal("N", saved.StatusCd);
        Assert.Equal("STE", saved.SiteTypeCd);
        Assert.Equal("Y", saved.ActiveInd);
        Assert.Equal("N", saved.SiteLockedInd);
        Assert.Null(saved.ClientUid);
        Assert.Null(_db.SavedRowVersion);
        Assert.Equal(42, _db.SavedUserId);
        Assert.Equal(FakeSiteDb.NewSiteId, result.Value.SiteId);
    }

    [Fact]
    public async Task The_legacy_text_box_characters_are_refused()
    {
        var request = Valid();
        request.SiteName = "ACME <B>";
        request.StoreNum = "12/3";
        request.CustSiteCd = "A@B";
        request.Nickname = "X>";
        request.ClientUid = "6388";
        request.StatusCd = "W";
        request.SiteTypeCd = "RET";
        request.CaLocationCd = "4CF 001";

        var result = await _service.CreateAsync(request);

        Assert.Equal(["Do not use the characters < or >."], Errors(result, "SiteName"));
        Assert.Equal(["Use only letters, digits, spaces and the characters - . _"], Errors(result, "StoreNum"));
        Assert.Equal(["Use only letters, digits, spaces and the characters - . _"], Errors(result, "CustSiteCd"));
        Assert.Equal(["Do not use the characters < or >."], Errors(result, "Nickname"));
        Assert.Equal(["The Location Code cannot contain spaces."], Errors(result, "CaLocationCd"));
    }

    [Theory]
    [InlineData("9261", "Enter a valid zip code. The format for this country is 00000-9999.")]
    [InlineData("926181", "A zip code of this country has 5 or 9 digits.")]
    [InlineData("99999", "Enter a valid zip code.")]
    public async Task A_us_zip_has_5_or_9_digits_and_is_in_the_zip_table(string zip, string message)
    {
        var request = Valid();
        request.SiteZip = zip;

        var result = await _service.CreateAsync(request);

        Assert.Equal([message], Errors(result, "SiteZip"));
    }

    [Fact]
    public async Task A_zip_with_several_cities_needs_one_of_them_and_takes_its_state()
    {
        var request = Valid();
        request.SiteZip = "10001";
        request.SiteCity = "brooklyn";
        request.SiteState = "NJ";

        var wrongCity = await _service.CreateAsync(request);
        Assert.Equal(["Select one of the cities of the zip code."], Errors(wrongCity, "SiteCity"));

        request.SiteCity = "new york";
        Succeeded(await _service.CreateAsync(request));
        Assert.Equal("NEW YORK", _db.Saved!.SiteCity);
        Assert.Equal("NY", _db.Saved.SiteState);
        Assert.Equal(("10001", false), _db.CityLookups[^1]);
    }

    [Fact]
    public async Task A_us_zip_of_a_territory_makes_the_territory_the_site_country()
    {
        var request = Valid();
        request.SiteZip = "00736";
        request.SiteCity = null;

        Succeeded(await _service.CreateAsync(request));

        Assert.Equal("PR", _db.Saved!.SiteCountry);
        Assert.Equal("PR", _db.Saved.SiteState);
        Assert.Equal("CAYEY", _db.Saved.SiteCity);
    }

    [Fact]
    public async Task Canada_is_looked_up_in_the_canadian_zip_table_and_other_countries_keep_their_text()
    {
        var canada = Valid();
        canada.SiteCountry = "CA";
        canada.SiteZip = "m5v 3l9";
        canada.SitePhoneNum = "416 555 0100";
        Succeeded(await _service.CreateAsync(canada));
        Assert.Equal("M5V3L9", _db.Saved!.SiteZip);
        Assert.Equal("TORONTO", _db.Saved.SiteCity);
        Assert.Equal("ON", _db.Saved.SiteState);
        Assert.Equal(("M5V3L9", true), _db.CityLookups[^1]);

        var lookups = _db.CityLookups.Count;
        var britain = Valid();
        britain.SiteCountry = "gb";
        britain.SiteZip = "SW1A 1AA";
        britain.SiteCity = "london";
        britain.SiteState = "";
        britain.SitePhoneNum = "+44 20 7946 0958";
        Succeeded(await _service.CreateAsync(britain));
        Assert.Equal("SW1A1AA", _db.Saved!.SiteZip);
        Assert.Equal("LONDON", _db.Saved.SiteCity);
        Assert.Null(_db.Saved.SiteState);
        Assert.Equal("442079460958", _db.Saved.SitePhoneNum);
        Assert.Equal(lookups, _db.CityLookups.Count);
    }

    [Fact]
    public async Task An_entered_phone_fills_the_phone_mask_and_the_phone_is_optional()
    {
        var request = Valid();
        request.SitePhoneNum = "555-1234";
        Assert.Equal(["Enter a valid phone number. The format for this country is (000) 000-0000."], Errors(await _service.CreateAsync(request), "SitePhoneNum"));

        request.SitePhoneNum = " ";
        Succeeded(await _service.CreateAsync(request));
        Assert.Null(_db.Saved!.SitePhoneNum);
    }

    [Fact]
    public async Task An_inactive_country_is_refused()
    {
        var request = Valid();
        request.SiteCountry = "ZZ";
        request.SiteZip = "123";

        Assert.Equal(["The country does not exist or is not active."], Errors(await _service.CreateAsync(request), "SiteCountry"));
    }

    [Fact]
    public async Task Status_type_banner_and_location_code_follow_the_assigned_client()
    {
        var request = Valid();
        request.ClientUid = "6388";
        request.StatusCd = "N";
        request.SiteTypeCd = "STE";
        request.SiteBusinessId = 99;
        request.CaLocationCd = "4cf-001";

        var result = await _service.CreateAsync(request);

        Assert.Equal(["Select an active site status of the assigned client."], Errors(result, "StatusCd"));
        Assert.Equal(["Select an active site type of the assigned client."], Errors(result, "SiteTypeCd"));
        Assert.Equal(["Select an active client banner of the assigned client."], Errors(result, "SiteBusinessId"));
        Assert.Equal(["Location Code 4CF-001 is already used by site 77 - OTHER SITE."], Errors(result, "CaLocationCd"));
        Assert.Equal((6388, "6388"), _db.ClientListsAsked[^1]);
    }

    [Fact]
    public async Task A_site_of_a_client_saves_the_client_fields_and_the_incident_emails_as_the_legacy_box_shows_them()
    {
        var request = Valid();
        request.ClientUid = " 6388 ";
        request.StatusCd = "w";
        request.SiteTypeCd = "ret";
        request.SiteBusinessId = 5;
        request.CaLocationCd = "4cf-002";
        request.IncidentEmails = "a@b.com,c@d.com , ,e@f.com g@h.com,";

        Succeeded(await _service.CreateAsync(request));

        var saved = _db.Saved!;
        Assert.Equal("6388", saved.ClientUid);
        Assert.Equal(5, saved.SiteBusinessId);
        Assert.Equal("4CF-002", saved.CaLocationCd);
        Assert.Equal("a@b.com, c@d.com, e@f.com, g@h.com", saved.IncidentEmails);
        Assert.Equal(("4CF-002", 0), _db.LocationChecks[^1]);
    }

    [Fact]
    public async Task Without_a_client_the_banner_location_code_and_incident_emails_are_not_kept()
    {
        var request = Valid();
        request.SiteBusinessId = 5;
        request.CaLocationCd = "4CF-001";
        request.IncidentEmails = "a@b.com";

        Succeeded(await _service.CreateAsync(request));

        Assert.Null(_db.Saved!.SiteBusinessId);
        Assert.Null(_db.Saved.CaLocationCd);
        Assert.Null(_db.Saved.IncidentEmails);
        Assert.Empty(_db.LocationChecks);
    }

    [Fact]
    public async Task An_inactive_client_can_stay_on_a_site_but_cannot_be_assigned()
    {
        var request = Valid();
        request.ClientUid = "OLD";
        Assert.Equal(["Select an active Cherwell client."], Errors(await _service.CreateAsync(request), "ClientUid"));

        var stored = _db.AddSite(new SiteDto { SiteId = 10, ClientUid = "OLD", StatusCd = "C", SiteTypeCd = "STO", CaLocationCd = "OLD-1" });
        var update = Update(stored);
        Succeeded(await _service.UpdateAsync(10, update));
        Assert.Equal("OLD", _db.Saved!.ClientUid);
        Assert.Equal("C", _db.Saved.StatusCd);
        Assert.Equal("STO", _db.Saved.SiteTypeCd);
        Assert.Equal("OLD-1", _db.Saved.CaLocationCd);
        Assert.Equal(Version, _db.SavedRowVersion);
        Assert.Equal(10, _db.Saved.SiteId);
        Assert.Equal((7, "OLD"), _db.ClientListsAsked[^1]);
    }

    [Fact]
    public async Task A_stored_status_type_or_banner_outside_the_client_lists_must_be_chosen_again()
    {
        var stored = _db.AddSite(new SiteDto { SiteId = 15, ClientUid = "6388", StatusCd = "N", SiteTypeCd = "STE", SiteBusinessId = 3 });

        var result = await _service.UpdateAsync(15, Update(stored));

        Assert.Equal(["Select an active site status of the assigned client."], Errors(result, "StatusCd"));
        Assert.Equal(["Select an active site type of the assigned client."], Errors(result, "SiteTypeCd"));
        Assert.Equal(["Select an active client banner of the assigned client."], Errors(result, "SiteBusinessId"));
        Assert.Null(_db.Saved);
    }

    [Fact]
    public async Task An_unchanged_zip_is_not_looked_up_again()
    {
        var stored = _db.AddSite(new SiteDto { SiteId = 11, SiteZip = "99999", SiteCity = "OLD TOWN", SiteState = "CA" });

        Succeeded(await _service.UpdateAsync(11, Update(stored)));

        Assert.Empty(_db.CityLookups);
        Assert.Equal("OLD TOWN", _db.Saved!.SiteCity);
    }

    [Fact]
    public async Task Only_edit_locked_sites_can_lock_a_site()
    {
        var request = Valid();
        request.SiteLockedInd = "y";
        Assert.Equal(["Only users with the Edit Locked Sites permission can lock or unlock a site."], Errors(await _service.CreateAsync(request), "SiteLockedInd"));

        AllowEditLockedSites();
        Succeeded(await _service.CreateAsync(request));
        Assert.Equal("Y", _db.Saved!.SiteLockedInd);
    }

    [Fact]
    public async Task A_locked_site_is_refused_without_edit_locked_sites()
    {
        var stored = _db.AddSite(new SiteDto { SiteId = 12, SiteLockedInd = "Y" });
        var update = Update(stored);
        update.SiteLockedInd = "N";

        var result = await _service.UpdateAsync(12, update);

        Assert.True(result.IsFailure);
        Assert.Equal("site.locked", result.Error.Code);
        Assert.Equal(ErrorType.Conflict, result.Error.Type);
        Assert.Null(_db.Saved);
    }

    [Fact]
    public async Task A_locked_site_keeps_its_values_and_edit_locked_sites_can_only_unlock_it()
    {
        AllowEditLockedSites();
        var stored = _db.AddSite(new SiteDto { SiteId = 13, SiteLockedInd = "Y", SiteName = "LOCKED SITE", StoreNum = "77" });
        var update = Update(stored);
        update.SiteName = "CHANGED";
        update.StoreNum = "88";
        update.SiteLockedInd = "N";

        Succeeded(await _service.UpdateAsync(13, update));

        Assert.Equal("LOCKED SITE", _db.Saved!.SiteName);
        Assert.Equal("77", _db.Saved.StoreNum);
        Assert.Equal("N", _db.Saved.SiteLockedInd);
        Assert.Equal(13, _db.Saved.SiteId);
    }

    [Fact]
    public async Task A_concurrent_change_and_a_missing_site_are_reported()
    {
        var stored = _db.AddSite(new SiteDto { SiteId = 14 });
        _db.SaveException = new ConcurrencyConflictException("changed");
        var conflict = await _service.UpdateAsync(14, Update(stored));
        Assert.Equal("record.concurrency_conflict", conflict.Error.Code);

        var missing = await _service.UpdateAsync(404, Update(stored));
        Assert.Equal("record.not_found", missing.Error.Code);

        var noVersion = Update(stored);
        noVersion.RowVersion = null;
        _db.SaveException = null;
        Assert.Equal(["Row Version is required."], Errors(await _service.UpdateAsync(14, noVersion), "RowVersion"));
    }

    [Fact]
    public async Task The_site_history_lists_the_site_chg_rows_of_an_existing_site()
    {
        var change = new SiteHistoryEntry { OldSiteName = "OLD NAME", NewSiteName = "NEW NAME", LastUpdatedBy = "42 - DOE, JANE" };
        _db.History[20] = [change];

        var history = await _service.GetHistoryAsync(20);
        var empty = await _service.GetHistoryAsync(21);
        var missing = await _service.GetHistoryAsync(404);

        Assert.Same(change, Assert.Single(history.Value));
        Assert.Empty(empty.Value);
        Assert.Equal("record.not_found", missing.Error.Code);
    }

    [Theory]
    [InlineData("nope", "x", "SearchBy", "Search by Site ID, Assigned Client, Location Code, Site Code, Site Country, Site Name, Site Phone #, Site Zip Code or Store Number.")]
    [InlineData("siteName", " ", "Search", "Enter or select the value to search by.")]
    [InlineData("siteName", "a", "Search", "Enter at least 2 characters to search by Site Name.")]
    [InlineData("locationCode", "x", "Search", "Enter at least 2 characters to search by Location Code.")]
    [InlineData("siteId", "12a", "Search", "Enter a Site ID between 1 and 2147483647.")]
    [InlineData("siteId", "4294967296", "Search", "Enter a Site ID between 1 and 2147483647.")]
    [InlineData("siteId", "12345678901", "Search", "Use at most 10 characters.")]
    [InlineData("storeNumber", "1234567890123456", "Search", "Use at most 15 characters.")]
    public void The_search_options_keep_their_legacy_limits(string searchBy, string search, string field, string message)
    {
        var (criteria, error) = SiteService.ParseSearch(new SiteSearchRequest { SearchBy = searchBy, Search = search });

        Assert.Null(criteria);
        Assert.Equal([message], error!.ValidationErrors![field]);
    }

    [Theory]
    [InlineData("SITENAME", " acme ", SiteSearchMode.SiteName, "ACME")]
    [InlineData("storeNumber", "7", SiteSearchMode.StoreNumber, "7")]
    [InlineData("sitePhone", "(949) 55", SiteSearchMode.SitePhone, "94955")]
    [InlineData("siteZip", "926-18", SiteSearchMode.SiteZip, "92618")]
    [InlineData("assignedClient", " 19-ATTS386-BOP ", SiteSearchMode.AssignedClient, "19-ATTS386-BOP")]
    [InlineData("siteCountry", "us", SiteSearchMode.SiteCountry, "US")]
    [InlineData("siteId", "645124", SiteSearchMode.SiteId, "645124")]
    public void The_search_value_is_cleaned_like_the_legacy_search_box(string searchBy, string search, SiteSearchMode mode, string value)
    {
        var (criteria, error) = SiteService.ParseSearch(new SiteSearchRequest { SearchBy = searchBy, Search = search });

        Assert.Null(error);
        Assert.Equal(mode, criteria!.Mode);
        Assert.Equal(value, criteria.Value);
    }

    [Fact]
    public void The_page_and_the_sort_are_bounded()
    {
        var (criteria, _) = SiteService.ParseSearch(new SiteSearchRequest { SearchBy = "siteName", Search = "AC", Page = 0, PageSize = 5000, SortBy = "SITENAME", Desc = true });
        Assert.Equal(1, criteria!.Page);
        Assert.Equal(SiteService.DefaultPageSize, criteria.PageSize);
        Assert.Equal("siteName", criteria.SortBy);
        Assert.True(criteria.Descending);

        var (unsorted, _) = SiteService.ParseSearch(new SiteSearchRequest { SearchBy = "siteName", Search = "AC", Page = 3, PageSize = 50, SortBy = "dropTable", Desc = true });
        Assert.Equal(3, unsorted!.Page);
        Assert.Equal(50, unsorted.PageSize);
        Assert.Equal(100, unsorted.Skip);
        Assert.Null(unsorted.SortBy);
        Assert.False(unsorted.Descending);
    }

    [Fact]
    public async Task A_search_counts_on_the_server_and_reads_only_one_page()
    {
        _db.Count = 0;
        var none = await _service.SearchAsync(new SiteSearchRequest { SearchBy = "siteName", Search = "ZZ" });
        Assert.Empty(none.Value.Items);
        Assert.Null(_db.Searched);

        _db.Count = 120;
        _db.Rows = [new SiteSummaryDto { SiteId = 1, SiteName = "ACME" }];
        var page = await _service.SearchAsync(new SiteSearchRequest { SearchBy = "siteName", Search = "AC", Page = 2, PageSize = 25 });
        Assert.Equal(120, page.Value.TotalCount);
        Assert.Equal(2, page.Value.Page);
        Assert.Single(page.Value.Items);
        Assert.Equal(25, _db.Searched!.Skip);
    }

    [Fact]
    public async Task The_client_lists_select_the_client_default_or_the_legacy_default()
    {
        var none = await _service.GetClientCodesAsync(null);
        Assert.Equal("N", none.DefaultStatusCd);
        Assert.Equal("STE", none.DefaultSiteTypeCd);
        Assert.Empty(none.Businesses);
        Assert.Equal((0, string.Empty), _db.ClientListsAsked[^1]);

        var client = await _service.GetClientCodesAsync("6388");
        Assert.Equal("W", client.DefaultStatusCd);
        Assert.Equal("RET", client.DefaultSiteTypeCd);
        Assert.Equal([5], client.Businesses.Select(b => b.SiteBusinessId));
    }

    [Fact]
    public async Task The_zip_lookup_gives_the_cities_and_the_region()
    {
        var irvine = await _service.LookupZipAsync("92618-1234", "us");
        Succeeded(irvine);
        Assert.Equal("926181234", irvine.Value.Zip);
        Assert.Equal("IRVINE", Assert.Single(irvine.Value.Cities).City);
        Assert.Equal(12, irvine.Value.Zone);
        Assert.Equal("WEST", irvine.Value.ZoneDesc);
        Assert.Equal(5, irvine.Value.DispatchZone);

        Assert.Equal(["Enter a valid zip code."], Errors(await _service.LookupZipAsync("99999", "US"), "Zip"));
        Assert.Equal(["A zip code of this country has 5 or 9 digits."], Errors(await _service.LookupZipAsync("926181", "US"), "Zip"));
        Assert.Equal(["Country is required."], Errors(await _service.LookupZipAsync("92618", " "), "Country"));

        var london = await _service.LookupZipAsync("SW1A 1AA", "GB");
        Succeeded(london);
        Assert.Empty(london.Value.Cities);
    }

    [Fact]
    public async Task The_options_carry_the_edit_locked_sites_permission()
    {
        Assert.Equal("None", (await _service.GetOptionsAsync()).EditLockedSitesPermission);

        AllowEditLockedSites();
        Assert.Equal("Update", (await _service.GetOptionsAsync()).EditLockedSitesPermission);
        Assert.Equal(42, _permissions.EmployeesAsked[^1]);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData(" , ", null)]
    [InlineData("a@b.com", "a@b.com")]
    [InlineData("a@b.com,c@d.com,", "a@b.com, c@d.com")]
    [InlineData("a@b.com c@d.com", "a@b.com, c@d.com")]
    public void Incident_emails_are_kept_as_the_legacy_box_shows_them(string? entered, string? stored) =>
        Assert.Equal(stored, SiteService.NormalizeEmails(entered));
}

/// <summary>In-memory site tables: countries, zips, Cherwell clients and their lists, sites, contacts and the usp_site call.</summary>
internal sealed class FakeSiteDb : ISiteQueries, ISiteStore
{
    public const int NewSiteId = 900;

    public Dictionary<string, SiteCountryFacts> Countries { get; } = new(StringComparer.OrdinalIgnoreCase)
    {
        ["US"] = new("US", "00000-9999", "(000) 000-0000", "Y", true),
        ["PR"] = new("PR", "00000-9999", "(000) 000-0000", "Y", true),
        ["CA"] = new("CA", "L0L 0L0", "(000) 000-0000", "N", true),
        ["GB"] = new("GB", "CCCCCCCCC", "9999999999999999999", "N", true),
        ["ZZ"] = new("ZZ", null, null, "N", false),
    };

    /// <summary>Cities per zip: zipcode_us by five digits, zipcode_canada by six characters.</summary>
    public Dictionary<string, List<SiteCityOption>> Cities { get; } = new(StringComparer.OrdinalIgnoreCase)
    {
        ["92618"] = [new("IRVINE", "CA", false)],
        ["10001"] = [new("EMPIRE STATE", "NY", false), new("NEW YORK", "NY", true)],
        ["00736"] = [new("CAYEY", "PR", false)],
        ["M5V3L9"] = [new("TORONTO", "ON", false)],
    };

    public Dictionary<string, SiteClientFacts> Clients { get; } = new(StringComparer.OrdinalIgnoreCase)
    {
        ["6388"] = new(6388, "6388", "4C FOODS", true),
        ["OLD"] = new(7, "OLD", "OLD CLIENT", false),
    };

    public List<SiteLookupCode> AllStatuses { get; } = [new("N", "NORMAL", "N"), new("NEW", "NEW", "N"), new("C", "CHRONIC", "N")];

    public List<SiteLookupCode> AllTypes { get; } = [new("STE", "SITE", "N"), new("STO", "STORE", "N")];

    public Dictionary<int, List<SiteLookupCode>> ClientStatuses { get; } = new() { [6388] = [new("C", "CHRONIC", "N"), new("W", "WATCH", "Y")] };

    public Dictionary<int, List<SiteLookupCode>> ClientTypes { get; } = new() { [6388] = [new("RET", "RETAIL STORE", "Y"), new("STO", "STORE", "N")] };

    public Dictionary<int, List<SiteBusinessOption>> Businesses { get; } = new() { [6388] = [new(5, "BANNER A")] };

    public Dictionary<string, SiteLocationMatch> LocationCodes { get; } = new(StringComparer.OrdinalIgnoreCase) { ["4CF-001"] = new(77, "OTHER SITE") };

    public Dictionary<int, SiteDto> Sites { get; } = [];

    public List<(string Zip, bool Canada)> CityLookups { get; } = [];

    public List<(int ClientId, string ClientUid)> ClientListsAsked { get; } = [];

    public List<(string Code, int ExcludeSiteId)> LocationChecks { get; } = [];

    public int Count { get; set; }

    public IReadOnlyList<SiteSummaryDto> Rows { get; set; } = [];

    public SiteSearchCriteria? Searched { get; private set; }

    public SiteSaveValues? Saved { get; private set; }

    public byte[]? SavedRowVersion { get; private set; }

    public int SavedUserId { get; private set; }

    public Exception? SaveException { get; set; }

    // ---- Site contacts ----

    public Dictionary<int, string> LockedInd { get; } = new() { [20] = "N", [21] = "Y" };

    public Dictionary<(int SiteId, int ContactId), SiteContactDto> Contacts { get; } = [];

    public List<SiteCodeOption> ContactTypes { get; } = [new("B-C", "BILLING CONTACT"), new("S-P", "SITE PRIMARY")];

    public (int SiteId, SiteContactValues Values)? InsertedContact { get; private set; }

    public (int ContactId, SiteContactValues Values, byte[] RowVersion)? UpdatedContact { get; private set; }

    public (int ContactId, IReadOnlyList<SiteContactPhoneValues> Phones)? SavedPhones { get; private set; }

    public (int SiteId, int ContactId)? DeletedContact { get; private set; }

    public Exception? ContactException { get; set; }

    /// <summary>A stored site with the fields of a valid save (US, 92618, IRVINE) unless the test sets them.</summary>
    public SiteDto AddSite(SiteDto site)
    {
        site.SiteName = string.IsNullOrEmpty(site.SiteName) ? "STORED SITE" : site.SiteName;
        site.SiteAddr1 ??= "1 MAIN ST";
        site.SiteCity ??= "IRVINE";
        site.SiteState ??= "CA";
        site.SiteZip ??= "92618";
        site.SiteCountry = string.IsNullOrEmpty(site.SiteCountry) ? "US" : site.SiteCountry;
        site.StatusCd = string.IsNullOrEmpty(site.StatusCd) ? "N" : site.StatusCd;
        site.SiteTypeCd = string.IsNullOrEmpty(site.SiteTypeCd) ? "STE" : site.SiteTypeCd;
        site.ActiveInd = string.IsNullOrEmpty(site.ActiveInd) ? "Y" : site.ActiveInd;
        site.SiteLockedInd = string.IsNullOrEmpty(site.SiteLockedInd) ? "N" : site.SiteLockedInd;
        Sites[site.SiteId] = site;
        return site;
    }

    public Task<int> CountAsync(SiteSearchCriteria criteria, CancellationToken ct = default) => Task.FromResult(Count);

    public Task<IReadOnlyList<SiteSummaryDto>> SearchAsync(SiteSearchCriteria criteria, CancellationToken ct = default)
    {
        Searched = criteria;
        return Task.FromResult(Rows);
    }

    public Task<SiteDto?> FindAsync(int siteId, CancellationToken ct = default) =>
        Task.FromResult(Sites.GetValueOrDefault(siteId) ?? (siteId == NewSiteId && Saved is not null ? new SiteDto { SiteId = NewSiteId, SiteName = Saved.SiteName } : null));

    public Task<string?> FindLockedIndAsync(int siteId, CancellationToken ct = default) => Task.FromResult(LockedInd.GetValueOrDefault(siteId));

    public Task<SiteCountryFacts?> FindCountryAsync(string country, CancellationToken ct = default) => Task.FromResult(Countries.GetValueOrDefault(country));

    public Task<IReadOnlyList<SiteCountryOption>> GetCountriesAsync(CancellationToken ct = default) => throw new NotSupportedException();

    public Task<IReadOnlyList<SiteCodeOption>> GetSearchCountriesAsync(CancellationToken ct = default) => throw new NotSupportedException();

    public Task<IReadOnlyList<SiteClientOption>> GetClientsAsync(CancellationToken ct = default) => throw new NotSupportedException();

    public Task<SiteClientFacts?> FindClientAsync(string clientUid, CancellationToken ct = default) => Task.FromResult(Clients.GetValueOrDefault(clientUid));

    public Task<IReadOnlyList<SiteLookupCode>> GetStatusesAsync(int clientId, string clientUid, CancellationToken ct = default)
    {
        ClientListsAsked.Add((clientId, clientUid));
        return Task.FromResult<IReadOnlyList<SiteLookupCode>>(ClientStatuses.GetValueOrDefault(clientId) ?? AllStatuses);
    }

    public Task<IReadOnlyList<SiteLookupCode>> GetSiteTypesAsync(int clientId, string clientUid, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<SiteLookupCode>>(ClientTypes.GetValueOrDefault(clientId) ?? AllTypes);

    public Task<IReadOnlyList<SiteBusinessOption>> GetBusinessesAsync(int clientId, string clientUid, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<SiteBusinessOption>>(Businesses.GetValueOrDefault(clientId) ?? []);

    public Task<IReadOnlyList<SiteCityOption>> FindCitiesAsync(string zip, bool canada, CancellationToken ct = default)
    {
        CityLookups.Add((zip, canada));
        return Task.FromResult<IReadOnlyList<SiteCityOption>>(Cities.GetValueOrDefault(zip) ?? []);
    }

    public Task<SiteZoneFacts> GetZoneAsync(string zip, string country, CancellationToken ct = default) =>
        Task.FromResult(country == "US" ? new SiteZoneFacts(12, "WEST", 5) : new SiteZoneFacts(0, "INTERNATIONAL", 0));

    public Task<SiteLocationMatch?> FindLocationCodeAsync(string locationCode, int excludeSiteId, CancellationToken ct = default)
    {
        LocationChecks.Add((locationCode, excludeSiteId));
        var match = LocationCodes.GetValueOrDefault(locationCode);
        return Task.FromResult(match is not null && match.SiteId != excludeSiteId ? match : null);
    }

    public Task<IReadOnlyList<SiteContactSummary>> GetContactsAsync(int siteId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<SiteContactSummary>>(Contacts.Values.Where(c => c.SiteId == siteId)
            .Select(c => new SiteContactSummary(c.ContactId, c.ContactFirstName, c.ContactLastName, c.TitleDesc, c.VndrUserId, c.ContactTypeCd, null, c.ContactEmailAddr, c.ActiveInd))
            .ToList());

    public Task<SiteContactDto?> FindContactAsync(int siteId, int contactId, CancellationToken ct = default) =>
        Task.FromResult(Contacts.GetValueOrDefault((siteId, contactId)));

    public Task<IReadOnlyList<SiteCodeOption>> GetContactTypesAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<SiteCodeOption>>(ContactTypes);

    public Task<int> SaveAsync(SiteSaveValues values, byte[]? rowVersion, int userId, CancellationToken ct = default)
    {
        if (SaveException is not null)
        {
            throw SaveException;
        }

        Saved = values;
        SavedRowVersion = rowVersion;
        SavedUserId = userId;
        return Task.FromResult(values.SiteId == 0 ? NewSiteId : values.SiteId);
    }

    public Task<int> InsertContactAsync(int siteId, SiteContactValues values, int userId, CancellationToken ct = default)
    {
        InsertedContact = (siteId, values);
        Contacts[(siteId, 500)] = new SiteContactDto { ContactId = 500, SiteId = siteId, ContactTypeCd = values.ContactTypeCd, ActiveInd = values.ActiveInd };
        return Task.FromResult(500);
    }

    public Task UpdateContactAsync(int contactId, SiteContactValues values, byte[] rowVersion, int userId, CancellationToken ct = default)
    {
        if (ContactException is not null)
        {
            throw ContactException;
        }

        UpdatedContact = (contactId, values, rowVersion);
        return Task.CompletedTask;
    }

    public Task DeleteContactAsync(int siteId, int contactId, CancellationToken ct = default)
    {
        if (ContactException is not null)
        {
            throw ContactException;
        }

        DeletedContact = (siteId, contactId);
        return Task.CompletedTask;
    }

    public Task SavePhonesAsync(int contactId, IReadOnlyList<SiteContactPhoneValues> phones, int userId, CancellationToken ct = default)
    {
        SavedPhones = (contactId, phones);
        return Task.CompletedTask;
    }

    // ---- Site comments and history ----

    public static readonly byte[] SavedCommentVersion = [0, 0, 0, 0, 0, 0, 9, 1];

    public Dictionary<int, SiteCommentDto> Comments { get; } = [];

    public Dictionary<int, List<SiteHistoryEntry>> History { get; } = [];

    public (int SiteId, string Comments, byte[]? RowVersion, int UserId)? SavedComment { get; private set; }

    public (int SiteId, int UserId)? DeletedComment { get; private set; }

    public Task<SiteCommentDto?> FindCommentAsync(int siteId, CancellationToken ct = default) => Task.FromResult(Comments.GetValueOrDefault(siteId));

    public Task<IReadOnlyList<SiteHistoryEntry>> GetHistoryAsync(int siteId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<SiteHistoryEntry>>(History.GetValueOrDefault(siteId) ?? []);

    /// <summary>usp_site_comments mode A: inserts without a comment, else updates when curr_timestamp matches (error 50010 otherwise).</summary>
    public Task SaveCommentAsync(int siteId, string comments, byte[]? rowVersion, int userId, CancellationToken ct = default)
    {
        if (Comments.TryGetValue(siteId, out var stored) && (rowVersion is null || !rowVersion.SequenceEqual(stored.RowVersion ?? [])))
        {
            throw new ConcurrencyConflictException("The comment was changed since it was read.");
        }

        SavedComment = (siteId, comments, rowVersion, userId);
        Comments[siteId] = new SiteCommentDto
        {
            SiteId = siteId,
            Comments = comments,
            LastUpdateUserId = userId,
            LastUpdateUserName = $"{userId} - DOE, JANE",
            LastUpdateDt = new DateTime(2026, 9, 28, 14, 5, 0, DateTimeKind.Unspecified),
            RowVersion = SavedCommentVersion,
        };
        return Task.CompletedTask;
    }

    public Task DeleteCommentAsync(int siteId, int userId, CancellationToken ct = default)
    {
        DeletedComment = (siteId, userId);
        Comments.Remove(siteId);
        return Task.CompletedTask;
    }
}
