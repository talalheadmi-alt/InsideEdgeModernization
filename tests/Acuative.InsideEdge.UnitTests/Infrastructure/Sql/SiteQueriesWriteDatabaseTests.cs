using Acuative.InsideEdge.Application.Setup.Sites.Contracts;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Sites.Queries;
using Microsoft.Data.SqlClient;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>
/// Every write of the Sites screen (site save through usp_site, site contacts and their phones, site comment through
/// usp_site_comments) against a local copy of the legacy database: the outcome of each call and the rows it leaves,
/// compared with what the same calls did before a change (see <see cref="ResultSnapshot"/>). Each scenario runs in its
/// own transaction, which is always rolled back.
/// </summary>
[Collection(LocalDatabaseCollection.Name)]
public sealed class SiteQueriesWriteDatabaseTests
{
    private const string ContactColumns =
        "[contact_name], [contact_country], [contact_addr_1], [contact_type_cd], [contact_addr_2], [contact_city], [contact_state], [contact_zip], " +
        "[contact_email_addr], [title_desc], [last_update_userid], [last_update_dt], [contact_first_name], [contact_last_name], [vndr_user_id], " +
        "[active_ind], [contact_email_addr_external]";

    private const string PhoneColumns =
        "[contact_id], [contact_phone_num], [contact_phone_type_ind], [contact_phone_ext], [last_update_userid], [last_update_dt]";

    private const string SiteColumns =
        "[site_name], [site_addr_1], [site_addr_2], [site_city], [site_state], [site_zip], [site_phone_num], [site_phone_ext], [site_country], " +
        "[store_num], [zone], [entered_by], [status_cd], [status_type_ind], [last_update_userid], [last_update_dt], [active_ind], [dispatch_zone], " +
        "[site_type_cd], [site_business_id], [site_locked_ind], [nickname], [cust_site_cd], [notes], [created_dt], [status_dt]";

    private const string SiteClientColumns =
        "[client_uid], [store_num], [cust_site_cd], [ca_location_cd], [last_update_userid], [last_update_dt], [active_ind], [incident_emails], " +
        "[chw_sync], [use_incident_emails_for_noi], [noi_enabled]";

    private const string SiteHistoryColumns =
        "[last_changed_dt], [old_site_name], [new_site_name], [old_site_addr_1], [new_site_addr_1], [old_site_city], [new_site_city], " +
        "[old_site_state], [new_site_state], [old_site_zip], [new_site_zip], [old_store_num], [new_store_num], [old_site_phone_num], " +
        "[new_site_phone_num], [old_site_country], [new_site_country], [old_status_cd], [new_status_cd], [reason_cd], [reason_cd_type], " +
        "[comments], [last_update_userid], [last_update_dt], [merged_to_site_id], [old_active_ind], [new_active_ind]";

    private const string Marker = "ZZPARITYTEST";

    [LocalDatabaseFact]
    public async Task Site_writes_leave_the_recorded_rows()
    {
        var snapshot = new ResultSnapshot("SiteQueriesWrites");
        Inputs inputs;
        await using (var db = await LocalDatabase.OpenAsync())
        {
            inputs = await Inputs.LoadAsync(db);
        }

        await ContactInsertsAsync(snapshot, inputs);
        await ContactUpdatesAsync(snapshot, inputs);
        await ContactDeletesAsync(snapshot, inputs);
        await PhonesAsync(snapshot, inputs);
        await SiteSavesAsync(snapshot, inputs);
        await CommentsAsync(snapshot, inputs);

        snapshot.Verify();
    }

    private static async Task ContactInsertsAsync(ResultSnapshot snapshot, Inputs inputs)
    {
        var cases = new (string Name, int SiteId, SiteContactValues Values)[]
        {
            ("insert contact: every value", inputs.ContactSite, Contact(inputs)),
            ("insert contact: optional values null", inputs.ContactSite, new SiteContactValues(Marker, Marker, inputs.ContactType, null, null, null, null, null, null, null, null, "US", "Y")),
            ("insert contact: optional values empty", inputs.ContactSite, new SiteContactValues(Marker, Marker, inputs.ContactType, "", "", "", "", "", "", "", "", "US", "N")),
            ("insert contact: values with spaces", inputs.ContactSite, new SiteContactValues("  " + Marker + "  ", Marker + "  ", inputs.ContactType + " ", " Title ", " V1 ", " a@b.com ", " 1 Main ", " Suite ", " City ", "NY ", "10001 ", "US ", "Y")),
            ("insert contact: values over the maximum lengths", inputs.ContactSite, new SiteContactValues(
                Marker + new string('F', 40), Marker + new string('L', 40), inputs.ContactType, new string('T', 60), new string('V', 30), new string('e', 60) + "@x.com",
                new string('A', 120), new string('B', 120), new string('C', 40), "NYCX", "1000112345", "US", "Y")),
            ("insert contact: lower-case country", inputs.ContactSite, Contact(inputs) with { Country = "us" }),
            ("insert contact: unknown contact type", inputs.ContactSite, Contact(inputs) with { ContactTypeCd = "ZZZ" }),
            ("insert contact: unknown country", inputs.ContactSite, Contact(inputs) with { Country = "ZZ" }),
            ("insert contact: unknown site", inputs.UnknownSite, Contact(inputs)),
            ("insert contact: site 0", 0, Contact(inputs)),
        };

        foreach (var (name, siteId, values) in cases)
        {
            await using var db = await LocalDatabase.OpenAsync();
            var queries = new SiteQueries(db.Dapper, db.Context);
            int? id = null;
            await RecordAsync(snapshot, name, async () =>
            {
                id = await queries.InsertContactAsync(siteId, values, inputs.UserId);
                return id > 0;
            });
            snapshot.Add(name + ": contact rows", await db.ReadRowsAsync(
                $"SELECT {ContactColumns} FROM [dbo].[contact] WHERE [contact_id] = @id OR [contact_last_name] LIKE @marker OR [contact_first_name] LIKE @marker ORDER BY [contact_id];",
                new { id = id ?? -1, marker = "%" + Marker + "%" }));
            snapshot.Add(name + ": site_contact rows", await db.ReadRowsAsync(
                "SELECT sc.[site_id], sc.[last_update_userid], sc.[last_update_dt] FROM [dbo].[site_contact] sc INNER JOIN [dbo].[contact] c ON c.[contact_id] = sc.[contact_id] " +
                "WHERE c.[contact_id] = @id OR c.[contact_last_name] LIKE @marker ORDER BY sc.[site_id];",
                new { id = id ?? -1, marker = "%" + Marker + "%" }));
            snapshot.Add(name + ": contacts of the site", await db.ReadRowsAsync(
                "SELECT COUNT(*) AS [count] FROM [dbo].[site_contact] WHERE [site_id] = @siteId;", new { siteId }));
        }
    }

    private static async Task ContactUpdatesAsync(ResultSnapshot snapshot, Inputs inputs)
    {
        var target = inputs.PhoneContact;
        var cases = new (string Name, int ContactId, SiteContactValues Values, bool Stale)[]
        {
            ("update contact: every value", target, Contact(inputs), false),
            ("update contact: optional values null", target, new SiteContactValues(Marker, Marker, inputs.ContactType, null, null, null, null, null, null, null, null, "US", "N"), false),
            ("update contact: optional values empty", target, new SiteContactValues(Marker, Marker, inputs.ContactType, "", "", "", "", "", "", "", "", "US", "Y"), false),
            ("update contact: values over the maximum lengths", target, new SiteContactValues(
                Marker + new string('F', 40), Marker + new string('L', 40), inputs.ContactType, new string('T', 60), new string('V', 30), new string('e', 60),
                new string('A', 120), new string('B', 120), new string('C', 40), "NYCX", "1000112345", "US", "Y"), false),
            ("update contact: stale row version", target, Contact(inputs), true),
            ("update contact: unknown contact", 0, Contact(inputs), false),
            ("update contact: unknown contact type", target, Contact(inputs) with { ContactTypeCd = "ZZZ" }, false),
        };

        foreach (var (name, contactId, values, stale) in cases)
        {
            await using var db = await LocalDatabase.OpenAsync();
            var queries = new SiteQueries(db.Dapper, db.Context);
            var rowVersion = stale
                ? [0, 0, 0, 0, 0, 0, 0, 1]
                : (await db.QueryAsync<byte[]>("SELECT [curr_timestamp] FROM [dbo].[contact] WHERE [contact_id] = @contactId;", new { contactId })).SingleOrDefault() ?? new byte[8];
            await RecordAsync(snapshot, name, async () =>
            {
                await queries.UpdateContactAsync(contactId, values, rowVersion, inputs.UserId);
                return "done";
            });
            snapshot.Add(name + ": rows", await db.ReadRowsAsync(
                $"SELECT [contact_id], {ContactColumns} FROM [dbo].[contact] WHERE [contact_id] IN (@contactId, @neighbour) ORDER BY [contact_id];",
                new { contactId = target, neighbour = inputs.NeighbourContact }));
        }
    }

    private static async Task ContactDeletesAsync(ResultSnapshot snapshot, Inputs inputs)
    {
        var cases = new (string Name, int SiteId, int ContactId)[]
        {
            ("delete contact: with phones", inputs.PhoneContactSite, inputs.PhoneContact),
            ("delete contact: shared with another site", inputs.SharedContactSite, inputs.SharedContact),
            ("delete contact: of another site", inputs.UnknownSite, inputs.PhoneContact),
            ("delete contact: unknown", inputs.PhoneContactSite, 0),
        };

        foreach (var (name, siteId, contactId) in cases)
        {
            await using var db = await LocalDatabase.OpenAsync();
            var queries = new SiteQueries(db.Dapper, db.Context);
            await RecordAsync(snapshot, name, async () =>
            {
                await queries.DeleteContactAsync(siteId, contactId);
                return "done";
            });
            snapshot.Add(name + ": rows", await db.ReadRowsAsync(
                "SELECT (SELECT COUNT(*) FROM [dbo].[contact] WHERE [contact_id] = @contactId) AS [contact], " +
                "(SELECT COUNT(*) FROM [dbo].[contact_phone_num] WHERE [contact_id] = @contactId) AS [phones], " +
                "(SELECT COUNT(*) FROM [dbo].[site_contact] WHERE [contact_id] = @contactId) AS [site_contacts], " +
                "(SELECT COUNT(*) FROM [dbo].[site_contact] WHERE [site_id] = @siteId) AS [contacts_of_site], " +
                "(SELECT COUNT(*) FROM [dbo].[contact] WHERE [contact_id] = @neighbour) AS [neighbour]",
                new { siteId, contactId, neighbour = inputs.NeighbourContact }));
        }
    }

    private static async Task PhonesAsync(ResultSnapshot snapshot, Inputs inputs)
    {
        var contactId = inputs.PhoneContact;
        var scenarios = new (string Name, Func<IReadOnlyList<(int Id, byte[] RowVersion)>, IReadOnlyList<SiteContactPhoneValues>> Phones)[]
        {
            ("phones: keep, change and add", current =>
            [
                new SiteContactPhoneValues(current[0].Id, "W", "555-0100", "12", current[0].RowVersion),
                new SiteContactPhoneValues(0, "C", "555-0101", null, null),
                new SiteContactPhoneValues(0, "F", "555-0102", "", null),
            ]),
            ("phones: every existing phone changed", current => current.Select(p => new SiteContactPhoneValues(p.Id, "W", "555-0199", " 7 ", p.RowVersion)).ToList()),
            ("phones: empty list", _ => []),
            ("phones: only new", _ => [new SiteContactPhoneValues(0, "W", " 555-0103 ", " 99 ", null)]),
            ("phones: values over the maximum lengths", _ => [new SiteContactPhoneValues(0, "WXYZ", new string('5', 30), new string('9', 15), null)]),
            ("phones: stale row version", current => [new SiteContactPhoneValues(current[0].Id, "W", "555-0100", null, [0, 0, 0, 0, 0, 0, 0, 1])]),
            ("phones: null row version", current => [new SiteContactPhoneValues(current[0].Id, "W", "555-0100", null, null)]),
            ("phones: phone of another contact", _ => [new SiteContactPhoneValues(inputs.OtherPhone.Id, "W", "555-0100", null, inputs.OtherPhone.RowVersion)]),
        };

        foreach (var (name, phones) in scenarios)
        {
            await using var db = await LocalDatabase.OpenAsync();
            var queries = new SiteQueries(db.Dapper, db.Context);
            var current = await db.QueryAsync<(int Id, byte[] RowVersion)>(
                "SELECT [contact_phone_num_id], [curr_timestamp] FROM [dbo].[contact_phone_num] WHERE [contact_id] = @contactId ORDER BY [contact_phone_num_id];",
                new { contactId });
            await RecordAsync(snapshot, name, async () =>
            {
                await queries.SavePhonesAsync(contactId, phones(current), inputs.UserId);
                return "done";
            });
            snapshot.Add(name + ": rows", await db.ReadRowsAsync(
                $"SELECT CASE WHEN [contact_phone_num_id] IN @ids THEN 'existing' ELSE 'new' END AS [origin], {PhoneColumns} FROM [dbo].[contact_phone_num] " +
                "WHERE [contact_id] IN (@contactId, @other) ORDER BY [contact_id], [origin], [contact_phone_num_id];",
                new { contactId, other = inputs.OtherPhone.ContactId, ids = current.Select(c => c.Id).Append(inputs.OtherPhone.Id).ToArray() }));
        }
    }

    private static async Task SiteSavesAsync(ResultSnapshot snapshot, Inputs inputs)
    {
        var site = inputs.Site;
        var scenarios = new (string Name, SiteSaveValues Values, bool Stale)[]
        {
            ("save site: unchanged", site, false),
            ("save site: changed values", site with { SiteName = Marker + " Site", SiteAddr1 = "1 Parity Way", SiteCity = "Albany", StoreNum = "S-1", Nickname = "Nick", CustSiteCd = "CS1", CaLocationCd = "LOC-PARITY", IncidentEmails = "a@b.com" }, false),
            ("save site: optional values empty", site with { SiteAddr2 = "", SitePhoneNum = "", StoreNum = "", Nickname = "", CustSiteCd = "", CaLocationCd = "", IncidentEmails = "", SiteBusinessId = null }, false),
            ("save site: optional values null", site with { SiteAddr2 = null, SiteCity = null, SiteState = null, SitePhoneNum = null, StoreNum = null, Nickname = null, CustSiteCd = null, CaLocationCd = null, IncidentEmails = null }, false),
            ("save site: client removed", site with { ClientUid = null }, false),
            ("save site: inactive and locked", site with { ActiveInd = "N", SiteLockedInd = "Y" }, false),
            ("save site: stale row version", site, true),
            ("save site: unknown site", site with { SiteId = inputs.UnknownSite }, false),
            ("save site: new site with a client", site with { SiteId = 0, SiteName = Marker + " New" }, false),
            ("save site: new site without a client", site with { SiteId = 0, SiteName = Marker + " New", ClientUid = "", CaLocationCd = "" }, false),
            ("save site: new site with unknown client", site with { SiteId = 0, SiteName = Marker + " New", ClientUid = "NOT-A-CLIENT" }, false),
        };

        foreach (var (name, values, stale) in scenarios)
        {
            await using var db = await LocalDatabase.OpenAsync();
            var queries = new SiteQueries(db.Dapper, db.Context);
            var rowVersion = values.SiteId == 0
                ? null
                : stale
                    ? new byte[] { 0, 0, 0, 0, 0, 0, 0, 1 }
                    : (await db.QueryAsync<byte[]>("SELECT [curr_timestamp] FROM [dbo].[site] WHERE [site_id] = @siteId;", new { siteId = site.SiteId })).Single();
            int? savedId = null;
            await RecordAsync(snapshot, name, async () =>
            {
                savedId = await queries.SaveAsync(values, rowVersion, inputs.UserId);
                return values.SiteId == 0 ? (object?)(savedId > inputs.MaxSite) : savedId;
            });
            var siteId = values.SiteId == 0 ? savedId ?? -1 : values.SiteId;
            var keys = new { siteId, other = site.SiteId };
            snapshot.Add(name + ": site", await db.ReadRowsAsync($"SELECT {SiteColumns} FROM [dbo].[site] WHERE [site_id] = @siteId;", keys));
            snapshot.Add(name + ": edited site", await db.ReadRowsAsync($"SELECT {SiteColumns} FROM [dbo].[site] WHERE [site_id] = @other;", keys));
            snapshot.Add(name + ": site_client", await db.ReadRowsAsync(
                $"SELECT {SiteClientColumns} FROM [dbo].[site_client] WHERE [site_id] IN (@siteId, @other) ORDER BY [site_id], [client_uid];", keys));
            snapshot.Add(name + ": site_chg", await db.ReadRowsAsync(
                $"SELECT TOP (3) {SiteHistoryColumns} FROM [dbo].[site_chg] WHERE [site_id] IN (@siteId, @other) ORDER BY [last_changed_dt] DESC;", keys));
            snapshot.Add(name + ": site_history", await db.ReadRowsAsync(
                "SELECT COUNT(*) AS [count] FROM [dbo].[site_history] WHERE [site_id] IN (@siteId, @other);", keys));
        }
    }

    private static async Task CommentsAsync(ResultSnapshot snapshot, Inputs inputs)
    {
        var scenarios = new (string Name, int SiteId, string? Comments, bool Delete, bool Stale)[]
        {
            ("comment: add to a site without one", inputs.SiteWithoutComment, "Parity comment", false, false),
            ("comment: add empty text", inputs.SiteWithoutComment, "", false, false),
            ("comment: add text over the maximum length", inputs.SiteWithoutComment, new string('c', 3100), false, false),
            ("comment: update with the row version", inputs.SiteWithComment, "Parity changed comment", false, false),
            ("comment: update with a stale row version", inputs.SiteWithComment, "Parity changed comment", false, true),
            ("comment: update without a row version", inputs.SiteWithComment, "Parity changed comment", false, true),
            ("comment: delete", inputs.SiteWithComment, null, true, false),
            ("comment: delete when there is none", inputs.SiteWithoutComment, null, true, false),
            ("comment: add to an unknown site", inputs.UnknownSite, "Parity comment", false, false),
        };

        foreach (var (name, siteId, comments, delete, stale) in scenarios)
        {
            await using var db = await LocalDatabase.OpenAsync();
            var queries = new SiteQueries(db.Dapper, db.Context);
            var current = (await db.QueryAsync<byte[]>("SELECT TOP (1) [curr_timestamp] FROM [dbo].[site_comments] WHERE [site_id] = @siteId;", new { siteId })).SingleOrDefault();
            var rowVersion = stale ? (name.Contains("without", StringComparison.Ordinal) ? null : [0, 0, 0, 0, 0, 0, 0, 1]) : current;
            await RecordAsync(snapshot, name, async () =>
            {
                if (delete)
                {
                    await queries.DeleteCommentAsync(siteId, inputs.UserId);
                }
                else
                {
                    await queries.SaveCommentAsync(siteId, comments!, rowVersion, inputs.UserId);
                }

                return "done";
            });
            snapshot.Add(name + ": rows", await db.ReadRowsAsync(
                "SELECT [site_id], [comment_type_cd], [comments], [last_update_userid], [last_update_dt] FROM [dbo].[site_comments] " +
                "WHERE [site_id] IN (@siteId, @neighbour) ORDER BY [site_id];",
                new { siteId, neighbour = inputs.NeighbourCommentSite }));
        }
    }

    private static SiteContactValues Contact(Inputs inputs) =>
        new(Marker + "First", Marker + "Last", inputs.ContactType, "Parity Title", "PARITYV", "parity@example.com", "1 Parity St", "Floor 2",
            "Albany", "NY", "12207", "US", "Y");

    /// <summary>
    /// The outcome of a write: its result, or the exception type it ends with plus the number of the SQL error behind it
    /// (the message too when no SQL error is involved), so a change of the exception the API sees shows as a difference.
    /// </summary>
    private static async Task RecordAsync(ResultSnapshot snapshot, string scenario, Func<Task<object?>> write)
    {
        try
        {
            snapshot.Add(scenario, new { Result = await write() });
        }
        catch (Exception exception)
        {
            for (var inner = exception; inner is not null; inner = inner.InnerException)
            {
                if (inner is SqlException sql)
                {
                    snapshot.Add(scenario, new { Exception = exception.GetType().Name, SqlError = sql.Number });
                    return;
                }
            }

            snapshot.Add(scenario, new { Exception = exception.GetType().Name, exception.Message });
        }
    }

    private sealed record Inputs(
        int UserId,
        string ContactType,
        int ContactSite,
        int UnknownSite,
        int MaxSite,
        int PhoneContact,
        int PhoneContactSite,
        int NeighbourContact,
        int SharedContact,
        int SharedContactSite,
        (int Id, int ContactId, byte[] RowVersion) OtherPhone,
        SiteSaveValues Site,
        int SiteWithComment,
        int SiteWithoutComment,
        int NeighbourCommentSite)
    {
        public static async Task<Inputs> LoadAsync(LocalDatabase db)
        {
            var userId = (await db.QueryAsync<int>("SELECT TOP (1) [emp_id] FROM [dbo].[employee] WHERE [active_ind] = 'Y' ORDER BY [emp_id];")).Single();
            var contactType = (await db.QueryAsync<string>(
                "SELECT TOP (1) RTRIM([contact_type_cd]) FROM [dbo].[contact_type] WHERE [active_ind] = 'Y' AND [contact_type_cd] NOT IN ('O-P', 'O-T', 'O-R') ORDER BY [contact_type_cd];")).Single();
            var contactSite = (await db.QueryAsync<int>("SELECT TOP (1) [site_id] FROM [dbo].[site_contact] ORDER BY [site_id];")).Single();
            var maxSite = (await db.QueryAsync<int>("SELECT MAX([site_id]) FROM [dbo].[site];")).Single();
            var phoneContact = (await db.QueryAsync<(int ContactId, int SiteId)>(
                "SELECT TOP (1) p.[contact_id], MIN(sc.[site_id]) FROM [dbo].[contact_phone_num] p INNER JOIN [dbo].[site_contact] sc ON sc.[contact_id] = p.[contact_id] " +
                "WHERE NOT EXISTS (SELECT 1 FROM [dbo].[site_contact] o WHERE o.[contact_id] = p.[contact_id] AND o.[site_id] <> sc.[site_id]) " +
                "AND NOT EXISTS (SELECT 1 FROM [dbo].[order_contact] oc WHERE oc.[contact_id] = p.[contact_id]) " +
                "GROUP BY p.[contact_id] ORDER BY COUNT(*) DESC, p.[contact_id];")).Single();
            var neighbour = (await db.QueryAsync<int>(
                "SELECT TOP (1) [contact_id] FROM [dbo].[site_contact] WHERE [contact_id] > @id ORDER BY [contact_id];", new { id = phoneContact.ContactId })).Single();
            var shared = (await db.QueryAsync<(int SiteId, int ContactId)>(
                "SELECT TOP (1) sc.[site_id], sc.[contact_id] FROM [dbo].[site_contact] sc WHERE EXISTS (SELECT 1 FROM [dbo].[site_contact] o " +
                "WHERE o.[contact_id] = sc.[contact_id] AND o.[site_id] <> sc.[site_id]) ORDER BY sc.[site_id], sc.[contact_id];")).Single();
            var otherPhone = (await db.QueryAsync<(int Id, int ContactId, byte[] RowVersion)>(
                "SELECT TOP (1) [contact_phone_num_id], [contact_id], [curr_timestamp] FROM [dbo].[contact_phone_num] WHERE [contact_id] <> @id ORDER BY [contact_phone_num_id];",
                new { id = phoneContact.ContactId })).Single();
            var site = (await db.QueryAsync<SiteSaveValues>(
                "SELECT TOP (1) s.[site_id] AS SiteId, RTRIM(s.[site_name]) AS SiteName, RTRIM(s.[site_addr_1]) AS SiteAddr1, RTRIM(s.[site_addr_2]) AS SiteAddr2, " +
                "RTRIM(s.[site_city]) AS SiteCity, RTRIM(s.[site_state]) AS SiteState, RTRIM(s.[site_zip]) AS SiteZip, RTRIM(s.[site_phone_num]) AS SitePhoneNum, " +
                "RTRIM(s.[site_country]) AS SiteCountry, RTRIM(s.[store_num]) AS StoreNum, RTRIM(s.[status_cd]) AS StatusCd, RTRIM(s.[site_type_cd]) AS SiteTypeCd, " +
                "s.[site_business_id] AS SiteBusinessId, RTRIM(sc.[ca_location_cd]) AS CaLocationCd, ISNULL(s.[site_locked_ind], 'N') AS SiteLockedInd, " +
                "RTRIM(sc.[client_uid]) AS ClientUid, RTRIM(s.[nickname]) AS Nickname, RTRIM(s.[cust_site_cd]) AS CustSiteCd, sc.[incident_emails] AS IncidentEmails, " +
                "s.[active_ind] AS ActiveInd " +
                "FROM [dbo].[site] s INNER JOIN [dbo].[site_client] sc ON sc.[site_id] = s.[site_id] " +
                "WHERE s.[status_cd] IS NOT NULL AND s.[site_type_cd] IS NOT NULL AND s.[site_zip] IS NOT NULL AND s.[site_addr_1] IS NOT NULL " +
                "AND s.[site_country] = 'US' AND s.[active_ind] = 'Y' ORDER BY s.[site_id];")).Single();
            var commented = await db.QueryAsync<int>("SELECT TOP (2) [site_id] FROM [dbo].[site_comments] ORDER BY [site_id];");
            var withoutComment = (await db.QueryAsync<int>(
                "SELECT TOP (1) s.[site_id] FROM [dbo].[site] s WHERE NOT EXISTS (SELECT 1 FROM [dbo].[site_comments] c WHERE c.[site_id] = s.[site_id]) ORDER BY s.[site_id];")).Single();
            return new Inputs(
                userId, contactType, contactSite, maxSite + 1000, maxSite, phoneContact.ContactId, phoneContact.SiteId, neighbour, shared.ContactId, shared.SiteId,
                otherPhone, site, commented[0], withoutComment, commented[1]);
        }
    }
}
