using Acuative.InsideEdge.Application.Setup.Sites.Contracts;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Sites.Queries;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>
/// Every read of the Sites screen (search, site form lookups, contacts, comment, history) against a local copy of the
/// legacy database, compared with the rows the same reads returned before a change (see <see cref="ResultSnapshot"/>).
/// Inputs are picked from the data by plain lookups that do not use the code under test. Reads only, inside a
/// transaction that is rolled back.
/// </summary>
[Collection(LocalDatabaseCollection.Name)]
public sealed class SiteQueriesDatabaseTests
{
    private static readonly string?[] SortKeys =
    [
        null, "siteName", "siteAddr1", "siteCity", "siteState", "siteZip", "siteCountry", "sitePhoneNum", "storeNum",
        "custSiteCd", "activeInd", "notAColumn",
    ];

    [LocalDatabaseFact]
    public async Task Site_reads_return_the_recorded_rows()
    {
        await using var db = await LocalDatabase.OpenAsync();
        var queries = new SiteQueries(db.Dapper, db.Context);
        var snapshot = new ResultSnapshot("SiteQueries");

        // ---- Inputs ----
        var sites = await db.QueryAsync<int>(
            "SELECT [site_id] FROM (SELECT TOP (5) [site_id] FROM [dbo].[site] ORDER BY [site_id]) f " +
            "UNION SELECT [site_id] FROM (SELECT TOP (5) [site_id] FROM [dbo].[site] ORDER BY [site_id] DESC) l " +
            "UNION SELECT [site_id] FROM (SELECT TOP (5) [site_id] FROM [dbo].[site_client] ORDER BY [site_id]) c " +
            "UNION SELECT [site_id] FROM (SELECT TOP (5) [site_id] FROM [dbo].[site_client] WHERE [incident_emails] IS NOT NULL ORDER BY [site_id]) i " +
            "UNION SELECT [site_id] FROM (SELECT TOP (5) [site_id] FROM [dbo].[site_contact] GROUP BY [site_id] ORDER BY COUNT(*) DESC, [site_id]) k " +
            "UNION SELECT [site_id] FROM (SELECT TOP (5) [site_id] FROM [dbo].[site_comments] ORDER BY [site_id]) m " +
            "UNION SELECT [site_id] FROM (SELECT TOP (5) [site_id] FROM [dbo].[site_chg] GROUP BY [site_id] ORDER BY COUNT(*) DESC, [site_id]) h " +
            "UNION SELECT [site_id] FROM (SELECT TOP (3) [site_id] FROM [dbo].[site] WHERE [site_locked_ind] IS NULL ORDER BY [site_id]) n " +
            "UNION SELECT [site_id] FROM (SELECT TOP (3) [site_id] FROM [dbo].[site] WHERE [site_locked_ind] = 'Y' ORDER BY [site_id]) y " +
            "UNION SELECT [site_id] FROM (SELECT TOP (3) [site_id] FROM [dbo].[site] WHERE [latitude] IS NOT NULL ORDER BY [site_id]) g " +
            "UNION SELECT [site_id] FROM (SELECT TOP (3) [site_id] FROM [dbo].[site] WHERE [site_country] <> 'US' ORDER BY [site_id]) o " +
            "ORDER BY [site_id];");
        var unknownSite = (await db.QueryAsync<int>("SELECT MAX([site_id]) + 1000 FROM [dbo].[site];")).Single();
        var sharedContactSite = (await db.QueryAsync<int>(
            "SELECT TOP (1) sc.[site_id] FROM [dbo].[site_contact] sc WHERE EXISTS (SELECT 1 FROM [dbo].[site_contact] o " +
            "WHERE o.[contact_id] = sc.[contact_id] AND o.[site_id] <> sc.[site_id]) ORDER BY sc.[site_id];")).Single();
        var contactKeys = await db.QueryAsync<(int SiteId, int ContactId)>(
            "SELECT [site_id], [contact_id] FROM (SELECT TOP (8) sc.[site_id], sc.[contact_id] FROM [dbo].[site_contact] sc ORDER BY sc.[site_id], sc.[contact_id]) a " +
            "UNION SELECT [site_id], [contact_id] FROM (SELECT TOP (5) sc.[site_id], sc.[contact_id] FROM [dbo].[site_contact] sc " +
            "WHERE EXISTS (SELECT 1 FROM [dbo].[contact_phone_num] p WHERE p.[contact_id] = sc.[contact_id]) ORDER BY sc.[contact_id]) p " +
            "UNION SELECT [site_id], [contact_id] FROM (SELECT TOP (3) sc.[site_id], sc.[contact_id] FROM [dbo].[site_contact] sc " +
            "INNER JOIN [dbo].[contact] c ON c.[contact_id] = sc.[contact_id] WHERE c.[contact_first_name] IS NULL AND c.[contact_last_name] IS NULL ORDER BY sc.[contact_id]) n " +
            "UNION SELECT [site_id], [contact_id] FROM (SELECT TOP (3) sc.[site_id], sc.[contact_id] FROM [dbo].[site_contact] sc " +
            "INNER JOIN [dbo].[contact] c ON c.[contact_id] = sc.[contact_id] WHERE c.[active_ind] IS NULL ORDER BY sc.[contact_id]) i " +
            "ORDER BY [site_id], [contact_id];");
        var clientUids = await db.QueryAsync<string>(
            "SELECT [client_uid] FROM (SELECT TOP (4) RTRIM([client_uid]) AS [client_uid] FROM [dbo].[site_client] GROUP BY [client_uid] ORDER BY COUNT(*) DESC, [client_uid]) t " +
            "UNION SELECT [client_uid] FROM (SELECT TOP (3) RTRIM([client_uid]) AS [client_uid] FROM [dbo].[chw_approved_clients] WHERE [active_ind] <> 'Y' ORDER BY [rec_id]) i " +
            "UNION SELECT [client_uid] FROM (SELECT TOP (3) RTRIM([client_uid]) AS [client_uid] FROM [dbo].[chw_approved_clients] WHERE [active_ind] = 'Y' ORDER BY [rec_id]) a " +
            "ORDER BY [client_uid];");
        var clientPairs = await db.QueryAsync<(int ClientId, string ClientUid)>(
            "SELECT [client_id], [client_uid] FROM (SELECT TOP (3) [client_id], RTRIM([client_uid]) AS [client_uid] FROM [dbo].[client_site_status] WHERE [active_ind] = 'Y' GROUP BY [client_id], [client_uid] ORDER BY [client_id], [client_uid]) s " +
            "UNION SELECT [client_id], [client_uid] FROM (SELECT TOP (3) [client_id], RTRIM([client_uid]) AS [client_uid] FROM [dbo].[client_site_type] WHERE [active_ind] = 'Y' GROUP BY [client_id], [client_uid] ORDER BY [client_id], [client_uid]) t " +
            "UNION SELECT [client_id], [client_uid] FROM (SELECT TOP (3) [client_id], RTRIM([client_uid]) AS [client_uid] FROM [dbo].[client_site_business] GROUP BY [client_id], [client_uid] ORDER BY [client_id], [client_uid]) b " +
            "UNION SELECT [client_id], [client_uid] FROM (SELECT TOP (3) [client_id], RTRIM([client_uid]) AS [client_uid] FROM [dbo].[chw_approved_clients] WHERE [active_ind] = 'Y' ORDER BY [rec_id]) c " +
            "UNION SELECT [client_id], [client_uid] FROM (SELECT TOP (2) [client_id], RTRIM([client_uid]) AS [client_uid] FROM [dbo].[client_site_status] WHERE [active_ind] <> 'Y' ORDER BY [client_id], [client_uid]) x " +
            "ORDER BY [client_id], [client_uid];");
        var usZips = await db.QueryAsync<string>(
            "SELECT [zip] FROM (SELECT TOP (3) RTRIM([zip]) AS [zip] FROM [dbo].[zipcode_us] GROUP BY [zip] HAVING COUNT(*) > 3 ORDER BY [zip]) m " +
            "UNION SELECT [zip] FROM (SELECT TOP (3) RTRIM([zip]) AS [zip] FROM [dbo].[zipcode_us] GROUP BY [zip] HAVING COUNT(*) = 1 ORDER BY [zip] DESC) o ORDER BY [zip];");
        var canadaZips = await db.QueryAsync<string>(
            "SELECT [zip] FROM (SELECT TOP (2) RTRIM([zip]) AS [zip] FROM [dbo].[zipcode_canada] GROUP BY [zip] HAVING COUNT(*) > 1 ORDER BY [zip]) m " +
            "UNION SELECT [zip] FROM (SELECT TOP (2) RTRIM([zip]) AS [zip] FROM [dbo].[zipcode_canada] ORDER BY [zip] DESC) o ORDER BY [zip];");
        var zones = await db.QueryAsync<(string Zip, string Country)>(
            "SELECT [zip], [country] FROM (SELECT TOP (6) RTRIM([site_zip]) AS [zip], RTRIM([site_country]) AS [country] FROM [dbo].[site] WHERE [site_zip] IS NOT NULL " +
            "AND [site_country] = 'US' GROUP BY [site_zip], [site_country] ORDER BY COUNT(*) DESC, [site_zip]) u " +
            "UNION SELECT [zip], [country] FROM (SELECT TOP (4) RTRIM([site_zip]) AS [zip], RTRIM([site_country]) AS [country] FROM [dbo].[site] WHERE [site_zip] IS NOT NULL " +
            "AND [site_country] <> 'US' GROUP BY [site_zip], [site_country] ORDER BY COUNT(*) DESC, [site_zip], [site_country]) o ORDER BY [zip], [country];");
        var locationCodes = await db.QueryAsync<(int SiteId, string Code)>(
            "SELECT TOP (5) [site_id], RTRIM([ca_location_cd]) FROM [dbo].[site_client] WHERE [ca_location_cd] IS NOT NULL AND [ca_location_cd] <> '' ORDER BY [site_id];");
        var sharedLocation = await db.QueryAsync<(int SiteId, string Code)>(
            "SELECT TOP (2) MIN([site_id]), RTRIM([ca_location_cd]) FROM [dbo].[site_client] WHERE [ca_location_cd] <> '' GROUP BY [ca_location_cd] HAVING COUNT(*) > 1 ORDER BY [ca_location_cd];");
        var namePrefixes = await db.QueryAsync<string>(
            "SELECT TOP (2) LEFT(RTRIM([site_name]), 4) FROM [dbo].[site] WHERE LEN([site_name]) > 4 ORDER BY [site_id];");
        var nameWithUnderscore = await db.QueryAsync<string>(
            "SELECT TOP (1) LEFT([site_name], CHARINDEX('_', [site_name])) FROM [dbo].[site] WHERE [site_name] LIKE '%[_]%' ORDER BY [site_id];");
        var nameWithPercent = await db.QueryAsync<string>(
            "SELECT TOP (1) LEFT([site_name], CHARINDEX('%', [site_name])) FROM [dbo].[site] WHERE [site_name] LIKE '%[%]%' ORDER BY [site_id];");
        var locationPrefixes = await db.QueryAsync<string>(
            "SELECT TOP (2) LEFT(RTRIM([ca_location_cd]), 3) FROM [dbo].[site_client] WHERE LEN([ca_location_cd]) > 3 ORDER BY [site_id];");
        var siteCodePrefixes = await db.QueryAsync<string>(
            "SELECT TOP (2) LEFT(RTRIM([cust_site_cd]), 2) FROM [dbo].[site_client] WHERE LEN([cust_site_cd]) > 2 ORDER BY [site_id];");
        var phonePrefixes = await db.QueryAsync<string>(
            "SELECT TOP (2) LEFT(RTRIM([site_phone_num]), 5) FROM [dbo].[site] WHERE LEN([site_phone_num]) > 5 ORDER BY [site_id];");
        var zipPrefixes = await db.QueryAsync<string>(
            "SELECT TOP (2) LEFT(RTRIM([site_zip]), 3) FROM [dbo].[site] WHERE LEN([site_zip]) > 3 ORDER BY [site_id];");
        var storePrefixes = await db.QueryAsync<string>(
            "SELECT TOP (2) LEFT(RTRIM([store_num]), 3) FROM [dbo].[site] WHERE LEN([store_num]) > 3 ORDER BY [site_id];");
        Assert.NotEmpty(sites);
        Assert.NotEmpty(contactKeys);
        Assert.NotEmpty(clientPairs);

        // ---- Search: every option, its count and first page ----
        var searches = new List<(SiteSearchMode Mode, string Value)>();
        searches.AddRange(sites.Take(3).Select(s => (SiteSearchMode.SiteId, s.ToString(System.Globalization.CultureInfo.InvariantCulture))));
        searches.AddRange([(SiteSearchMode.SiteId, "0"), (SiteSearchMode.SiteId, unknownSite.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            (SiteSearchMode.SiteId, "abc"), (SiteSearchMode.SiteId, string.Empty), (SiteSearchMode.SiteId, " 12"), (SiteSearchMode.SiteId, "-5"), (SiteSearchMode.SiteId, "99999999999")]);
        searches.AddRange(clientUids.Select(c => (SiteSearchMode.AssignedClient, c)));
        searches.AddRange([(SiteSearchMode.AssignedClient, "NOT-A-CLIENT"), (SiteSearchMode.AssignedClient, clientUids[0].ToLowerInvariant()),
            (SiteSearchMode.AssignedClient, clientUids[0] + " "), (SiteSearchMode.AssignedClient, string.Empty)]);
        searches.AddRange(locationPrefixes.Concat(locationCodes.Take(2).Select(l => l.Code)).Select(v => (SiteSearchMode.LocationCode, v)));
        searches.AddRange(new[] { string.Empty, "%", "_", "[", "ZZZZZZ" }.Select(v => (SiteSearchMode.LocationCode, v)));
        searches.AddRange(siteCodePrefixes.Concat(["%", "_", "ZZZZZZ"]).Select(v => (SiteSearchMode.SiteCode, v)));
        searches.AddRange(new[] { "US", "CA", "DE", "de", "US ", "ZZ", string.Empty }.Select(v => (SiteSearchMode.SiteCountry, v)));
        searches.AddRange(namePrefixes.Concat(nameWithUnderscore).Concat(nameWithPercent)
            .Concat(["A", "Mc", "O'", "%", "_", "[", "a_b", "St. ", "ZZZZZZZZ"]).Select(v => (SiteSearchMode.SiteName, v)));
        searches.AddRange(phonePrefixes.Concat(["212", "(", "%", string.Empty]).Select(v => (SiteSearchMode.SitePhone, v)));
        searches.AddRange(zipPrefixes.Concat(["100", "M5V", "%", "ZZZZ"]).Select(v => (SiteSearchMode.SiteZip, v)));
        searches.AddRange(storePrefixes.Concat(["1", "00", "%", string.Empty]).Select(v => (SiteSearchMode.StoreNumber, v)));
        foreach (var (mode, value) in searches.Distinct())
        {
            var criteria = new SiteSearchCriteria(mode, value, 1, 25, null, false);
            snapshot.Add($"count {mode} '{value}'", await Capture(() => queries.CountAsync(criteria)));
            snapshot.Add($"search {mode} '{value}'", await Capture(() => queries.SearchAsync(criteria)));
        }

        // ---- Search: sort keys in both directions (a small country, a client-joined option) and paging ----
        foreach (var key in SortKeys)
        {
            foreach (var descending in new[] { false, true })
            {
                snapshot.Add($"sort country DE by {key} descending {descending}",
                    await Capture(() => queries.SearchAsync(new SiteSearchCriteria(SiteSearchMode.SiteCountry, "DE", 1, 50, key, descending))));
                snapshot.Add($"sort client {clientUids[0]} by {key} descending {descending}",
                    await Capture(() => queries.SearchAsync(new SiteSearchCriteria(SiteSearchMode.AssignedClient, clientUids[0], 1, 20, key, descending))));
            }
        }

        snapshot.Add("sort location prefix by siteName", await Capture(() => queries.SearchAsync(
            new SiteSearchCriteria(SiteSearchMode.LocationCode, locationPrefixes[0], 1, 20, "siteName", false))));
        foreach (var (page, size) in new[] { (1, 1), (2, 50), (8, 50), (9, 50), (10, 50), (1, 1000), (100, 10) })
        {
            var criteria = new SiteSearchCriteria(SiteSearchMode.SiteCountry, "DE", page, size, null, false);
            snapshot.Add($"page {page} size {size} country DE", await Capture(() => queries.SearchAsync(criteria)));
        }

        snapshot.Add("page 3 size 10 location prefix", await Capture(() => queries.SearchAsync(
            new SiteSearchCriteria(SiteSearchMode.LocationCode, string.Empty, 3, 10, null, false))));

        // ---- Site form ----
        foreach (var siteId in sites.Concat([sharedContactSite, 0, -1, unknownSite]).Distinct())
        {
            snapshot.Add($"site {siteId}", await Capture(() => queries.FindAsync(siteId)));
            snapshot.Add($"locked {siteId}", await Capture(() => queries.FindLockedIndAsync(siteId)));
            snapshot.Add($"contacts {siteId}", await Capture(() => queries.GetContactsAsync(siteId)));
            snapshot.Add($"comment {siteId}", await Capture(() => queries.FindCommentAsync(siteId)));
            snapshot.Add($"history {siteId}", await Capture(() => queries.GetHistoryAsync(siteId)));
        }

        foreach (var country in new[] { "US", "CA", "PR", "GB", "us", "US ", "ZZ", string.Empty })
        {
            snapshot.Add($"country '{country}'", await Capture(() => queries.FindCountryAsync(country)));
        }

        snapshot.Add("countries", await queries.GetCountriesAsync());
        snapshot.Add("search countries", await queries.GetSearchCountriesAsync());
        snapshot.Add("clients", await queries.GetClientsAsync());
        snapshot.Add("contact types", await queries.GetContactTypesAsync());

        foreach (var clientUid in clientUids.Concat(["NOT-A-CLIENT", clientUids[0].ToLowerInvariant(), string.Empty]).Distinct())
        {
            snapshot.Add($"client '{clientUid}'", await Capture(() => queries.FindClientAsync(clientUid)));
        }

        foreach (var (clientId, clientUid) in clientPairs.Concat([(clientPairs[0].ClientId, "NOT-A-CLIENT"), (0, clientPairs[0].ClientUid), (0, string.Empty)]).Distinct())
        {
            snapshot.Add($"statuses {clientId} '{clientUid}'", await Capture(() => queries.GetStatusesAsync(clientId, clientUid)));
            snapshot.Add($"site types {clientId} '{clientUid}'", await Capture(() => queries.GetSiteTypesAsync(clientId, clientUid)));
            snapshot.Add($"businesses {clientId} '{clientUid}'", await Capture(() => queries.GetBusinessesAsync(clientId, clientUid)));
        }

        foreach (var zip in usZips.Concat(["00000", "ZZZZZ", string.Empty, usZips[0] + "-1234"]).Distinct())
        {
            snapshot.Add($"us cities '{zip}'", await Capture(() => queries.FindCitiesAsync(zip, canada: false)));
        }

        foreach (var zip in canadaZips.Concat([canadaZips[0].ToLowerInvariant(), "Z9Z9Z9", string.Empty]).Distinct())
        {
            snapshot.Add($"canada cities '{zip}'", await Capture(() => queries.FindCitiesAsync(zip, canada: true)));
        }

        foreach (var (zip, country) in zones.Concat([("00000", "US"), ("ZZZZZ", "US"), (string.Empty, "US"), (zones[0].Zip, "ZZ"), (zones[0].Zip, string.Empty)]).Distinct())
        {
            snapshot.Add($"zone '{zip}' '{country}'", await Capture(() => queries.GetZoneAsync(zip, country)));
        }

        foreach (var (siteId, code) in locationCodes.Concat(sharedLocation).DistinctBy(l => l.Code))
        {
            snapshot.Add($"location '{code}' excluding own site", await Capture(() => queries.FindLocationCodeAsync(code, siteId)));
            snapshot.Add($"location '{code}' excluding none", await Capture(() => queries.FindLocationCodeAsync(code, 0)));
            snapshot.Add($"location '{code.ToLowerInvariant()}' lower case", await Capture(() => queries.FindLocationCodeAsync(code.ToLowerInvariant(), 0)));
        }

        snapshot.Add("location unknown", await Capture(() => queries.FindLocationCodeAsync("NOT-A-LOCATION", 0)));
        snapshot.Add("location empty", await Capture(() => queries.FindLocationCodeAsync(string.Empty, 0)));

        // ---- Site contacts ----
        foreach (var (siteId, contactId) in contactKeys)
        {
            snapshot.Add($"contact {siteId} {contactId}", await Capture(() => queries.FindContactAsync(siteId, contactId)));
        }

        snapshot.Add("contact of another site", await Capture(() => queries.FindContactAsync(unknownSite, contactKeys[0].ContactId)));
        snapshot.Add("contact unknown", await Capture(() => queries.FindContactAsync(contactKeys[0].SiteId, 0)));

        snapshot.Verify();
    }

    /// <summary>The result of a read, or how it fails (any exception: the search parses the site id).</summary>
    private static async Task<object?> Capture<T>(Func<Task<T>> read)
    {
        try
        {
            return await read();
        }
        catch (Exception exception)
        {
            for (var inner = exception; inner is not null; inner = inner.InnerException)
            {
                if (inner is Microsoft.Data.SqlClient.SqlException sql)
                {
                    return new { Exception = exception.GetType().Name, SqlError = sql.Number };
                }
            }

            return new { Exception = exception.GetType().Name, exception.Message };
        }
    }
}
