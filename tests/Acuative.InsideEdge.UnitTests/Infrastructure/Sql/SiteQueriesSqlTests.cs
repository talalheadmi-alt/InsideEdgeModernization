using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Sites.Contracts;
using Acuative.InsideEdge.Infrastructure.Persistence;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Sites.Queries;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>
/// Every read and every set-based write of the Sites screen (SiteQueries), checked against
/// Baselines/SiteQueries.sql.txt. The contact and phone inserts (SaveChanges) are covered by the database tests.
/// </summary>
public sealed class SiteQueriesSqlTests
{
    private static readonly byte[] RowVersion = [0, 0, 0, 0, 0, 0, 7, 209];

    [Fact]
    public async Task Site_sql_matches_its_baseline()
    {
        var baseline = new SqlBaseline("SiteQueries");

        foreach (var mode in Enum.GetValues<SiteSearchMode>())
        {
            var value = mode == SiteSearchMode.SiteId ? "12" : "A_1%";
            await baseline.RunAsync($"count: {mode}", (d, c) => Queries(d, c).CountAsync(Criteria(mode, value, null, false)), 0);
            await baseline.RunAsync($"search: {mode}", (d, c) => Queries(d, c).SearchAsync(Criteria(mode, value, null, false)));
        }

        await baseline.RunAsync("search: site id not a number", (d, c) => Queries(d, c).SearchAsync(Criteria(SiteSearchMode.SiteId, "abc", null, false)));
        await baseline.RunAsync("search: sorted by name descending", (d, c) => Queries(d, c).SearchAsync(Criteria(SiteSearchMode.SiteCountry, "US", "siteName", true)));
        await baseline.RunAsync("search: sorted by an unknown key", (d, c) => Queries(d, c).SearchAsync(Criteria(SiteSearchMode.SiteCountry, "US", "notAColumn", true)));
        await baseline.RunAsync("search: client join sorted by store", (d, c) => Queries(d, c).SearchAsync(Criteria(SiteSearchMode.AssignedClient, "ACME", "storeNum", false)));
        await baseline.RunAsync(
            "search: page enriched with the site client",
            (d, c) => Queries(d, c).SearchAsync(Criteria(SiteSearchMode.SiteCountry, "US", null, false)),
            SqlBaseline.Rows(new
            {
                SiteId = 12, SiteName = "STORE", SiteAddress1 = "1 MAIN", SiteAddress2 = (string?)null, SiteCity = "AKRON", SiteState = "OH",
                SiteZip = "44301", SiteCountry = "US", CountryName = "UNITED STATES", SitePhoneNumber = "3305550100", StoreNumber = "12",
                CustomerSiteCode = (string?)null, ActiveIndicator = "Y", SiteLockedIndicator = "N", ZipMask = (string?)null, PhoneMask = (string?)null,
                ClientUserId = (string?)null, LocationCode = (string?)null,
            }));

        await baseline.RunAsync("site", (d, c) => Queries(d, c).FindAsync(12));
        await baseline.RunAsync("site locked indicator", (d, c) => Queries(d, c).FindLockedIndAsync(12));
        await baseline.RunAsync("country", (d, c) => Queries(d, c).FindCountryAsync("US"));
        await baseline.RunAsync("countries", (d, c) => Queries(d, c).GetCountriesAsync());
        await baseline.RunAsync("search countries", (d, c) => Queries(d, c).GetSearchCountriesAsync());
        await baseline.RunAsync("clients", (d, c) => Queries(d, c).GetClientsAsync());
        await baseline.RunAsync("client", (d, c) => Queries(d, c).FindClientAsync("ACME"));
        await baseline.RunAsync("statuses: client list", (d, c) => Queries(d, c).GetStatusesAsync(3, "ACME"), true);
        await baseline.RunAsync("statuses: fallback", (d, c) => Queries(d, c).GetStatusesAsync(3, "ACME"), false);
        await baseline.RunAsync("site types: client list", (d, c) => Queries(d, c).GetSiteTypesAsync(3, "ACME"), true);
        await baseline.RunAsync("site types: fallback", (d, c) => Queries(d, c).GetSiteTypesAsync(3, "ACME"), false);
        await baseline.RunAsync("businesses", (d, c) => Queries(d, c).GetBusinessesAsync(3, "ACME"));
        await baseline.RunAsync("cities: United States", (d, c) => Queries(d, c).FindCitiesAsync("44301", canada: false));
        await baseline.RunAsync("cities: Canada", (d, c) => Queries(d, c).FindCitiesAsync("M5V3L9", canada: true));
        await baseline.RunAsync("zone", (d, c) => Queries(d, c).GetZoneAsync("44301", "US"));
        await baseline.RunAsync("location code", (d, c) => Queries(d, c).FindLocationCodeAsync("LOC-1", 12));
        await baseline.RunAsync("contacts", (d, c) => Queries(d, c).GetContactsAsync(12));
        await baseline.RunAsync("contact: not found", (d, c) => Queries(d, c).FindContactAsync(12, 40));
        await baseline.RunAsync(
            "contact: found, with its phones",
            (d, c) => Queries(d, c).FindContactAsync(12, 40),
            SqlBaseline.Rows(new
            {
                ContactId = 40, SiteId = 12, FirstName = "ANN", LastName = "LEE", TypeCode = "S-P", Title = (string?)null, VendorUserId = (string?)null,
                Email = (string?)null, Address1 = (string?)null, Address2 = (string?)null, City = (string?)null, State = (string?)null, Zip = (string?)null,
                Country = "US", Active = "Y", LastUpdateUserId = 7, LastUpdateDateTime = new DateTime(2026, 1, 2), UserName = (string?)null, RowVersion,
            }));
        await baseline.RunAsync("contact types", (d, c) => Queries(d, c).GetContactTypesAsync());
        await baseline.RunAsync("comment", (d, c) => Queries(d, c).FindCommentAsync(12));
        await baseline.RunAsync("history", (d, c) => Queries(d, c).GetHistoryAsync(12));

        var site = new SiteSaveValues(12, "STORE", "1 MAIN", null, "AKRON", "OH", "44301", null, "US", "12", "A", "STE", null, "LOC-1", "N", "ACME", null, null, null, "Y");
        await baseline.RunAsync("save site", (d, c) => Queries(d, c).SaveAsync(site, RowVersion, 7), SqlBaseline.Rows(new { SiteId = (int?)12, Message = "UPDATE" }));

        var contact = new SiteContactValues("ANN", "LEE", "S-P", "MANAGER", null, "ann@example.com", "1 MAIN", null, "AKRON", "OH", "44301", "US", "Y");
        await baseline.RunAsync("update contact", (d, c) => Queries(d, c).UpdateContactAsync(40, contact, RowVersion, 7), 1);
        await baseline.RunAsync("update contact: changed since read", (d, c) => Queries(d, c).UpdateContactAsync(40, contact, RowVersion, 7), 0);
        await baseline.RunAsync("delete contact", (d, c) => Queries(d, c).DeleteContactAsync(12, 40));
        await baseline.RunAsync(
            "phones: keep and change",
            (d, c) => Queries(d, c).SavePhonesAsync(40, [new SiteContactPhoneValues(5, "P", "3305550100", null, RowVersion)], 7),
            0,
            1);
        await baseline.RunAsync("phones: none kept", (d, c) => Queries(d, c).SavePhonesAsync(40, [], 7), 0);
        await baseline.RunAsync(
            "phones: changed since read",
            (d, c) => Queries(d, c).SavePhonesAsync(40, [new SiteContactPhoneValues(5, "P", "3305550100", "12", RowVersion)], 7),
            0,
            0);
        await baseline.RunAsync("save comment", (d, c) => Queries(d, c).SaveCommentAsync(12, "Gate code 1234", RowVersion, 7));
        await baseline.RunAsync("delete comment", (d, c) => Queries(d, c).DeleteCommentAsync(12, 7));

        baseline.Verify();
    }

    private static SiteSearchCriteria Criteria(SiteSearchMode mode, string value, string? sortBy, bool descending) =>
        new(mode, value, 2, 25, sortBy, descending);

    private static SiteQueries Queries(IDapperContext dapper, AppDbContext context) => new(dapper, context);
}
