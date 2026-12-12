using Acuative.InsideEdge.Application.Setup.Vendors.Contracts;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Vendors.Queries;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>
/// Every write of the Vendor Employee and Vendor Contact popups against a local copy of the legacy database: the outcome
/// of each call and the rows read back afterwards, compared with what the same writes did before a change (see
/// <see cref="ResultSnapshot"/>). Each scenario runs in its own transaction, which is always rolled back.
/// </summary>
[Collection(LocalDatabaseCollection.Name)]
public sealed class VendorQueriesWriteDatabaseTests
{
    private const string EmployeeRows =
        "SELECT [vndr_id], [emp_id], [last_update_userid], [last_update_dt], [curr_timestamp] FROM [dbo].[vndr_emp] WHERE [emp_id] = @employeeId ORDER BY [vndr_id];";

    private const string ContactRows =
        "SELECT [contact_name], [contact_country], [contact_addr_1], [contact_type_cd], [contact_addr_2], [contact_city], [contact_state], [contact_zip], " +
        "[contact_email_addr], [title_desc], [last_update_userid], [last_update_dt], [curr_timestamp], [contact_first_name], [contact_last_name], " +
        "[vndr_user_id], [active_ind], [contact_email_addr_external], DATALENGTH([contact_first_name]) AS first_name_length, " +
        "DATALENGTH([contact_email_addr]) AS email_length FROM [dbo].[contact] WHERE [contact_id] = @contactId;";

    private const string LinkRows =
        "SELECT [vndr_id], [last_update_userid], [last_update_dt], [curr_timestamp] FROM [dbo].[vndr_contact] WHERE [contact_id] = @contactId ORDER BY [vndr_id];";

    private const string PhoneRows =
        "SELECT [contact_phone_num], [contact_phone_type_ind], [contact_phone_ext], [last_update_userid], [last_update_dt], [curr_timestamp], " +
        "CASE WHEN [contact_phone_num_id] <= @lastPhoneId THEN [contact_phone_num_id] END AS existing_id " +
        "FROM [dbo].[contact_phone_num] WHERE [contact_id] = @contactId ORDER BY [contact_phone_num_id];";

    // ---- Vendor employees ----

    [LocalDatabaseFact]
    public async Task Vendor_employee_writes_do_what_they_did()
    {
        var snapshot = new ResultSnapshot("VendorQueriesWrites.Employees");
        int userId;
        int vendorId;
        int freeEmployeeId;
        (int VendorId, int EmployeeId) existing;
        await using (var db = await LocalDatabase.OpenAsync())
        {
            userId = await UserAsync(db);
            freeEmployeeId = (await db.QueryAsync<int>(
                "SELECT TOP (1) e.[emp_id] FROM [dbo].[employee] e WHERE e.[active_ind] = 'Y' AND e.[consultant_ind] = 'Y' " +
                "AND NOT EXISTS (SELECT 1 FROM [dbo].[vndr_emp] ve WHERE ve.[emp_id] = e.[emp_id]) ORDER BY e.[emp_id];")).Single();
            vendorId = (await db.QueryAsync<int>(
                "SELECT TOP (1) [vndr_id] FROM [dbo].[vndr_emp] GROUP BY [vndr_id] ORDER BY COUNT(*) DESC, [vndr_id];")).Single();
            existing = (await db.QueryAsync<(int, int)>(
                "SELECT TOP (1) [vndr_id], [emp_id] FROM [dbo].[vndr_emp] WHERE [vndr_id] <> @vendorId ORDER BY [emp_id];", new { vendorId })).Single();
        }

        await using (var db = await LocalDatabase.OpenAsync())
        {
            var queries = new VendorQueries(db.Context);
            await snapshot.AddOutcomeAsync("insert employee", () => queries.InsertEmployeeAsync(vendorId, freeEmployeeId, userId));
            snapshot.Add("insert employee: rows", await db.ReadRowsAsync(EmployeeRows, new { employeeId = freeEmployeeId }));
            await snapshot.AddOutcomeAsync("insert employee again", () => queries.InsertEmployeeAsync(vendorId, freeEmployeeId, userId));
            await snapshot.AddOutcomeAsync("insert employee at a second vendor", () => queries.InsertEmployeeAsync(existing.VendorId, freeEmployeeId, userId));
            snapshot.Add("insert employee at a second vendor: rows", await db.ReadRowsAsync(EmployeeRows, new { employeeId = freeEmployeeId }));

            var rowVersion = await RowVersionAsync(db, vendorId, freeEmployeeId);
            await snapshot.AddOutcomeAsync("delete employee with a stale row version", () => queries.DeleteEmployeeAsync(vendorId, freeEmployeeId, new byte[8]));
            await snapshot.AddOutcomeAsync("delete employee of another vendor", () => queries.DeleteEmployeeAsync(vendorId + 1, freeEmployeeId, rowVersion));
            snapshot.Add("delete employee refused: rows", await db.ReadRowsAsync(EmployeeRows, new { employeeId = freeEmployeeId }));
            await snapshot.AddOutcomeAsync("delete employee", () => queries.DeleteEmployeeAsync(vendorId, freeEmployeeId, rowVersion));
            snapshot.Add("delete employee: rows", await db.ReadRowsAsync(EmployeeRows, new { employeeId = freeEmployeeId }));
            await snapshot.AddOutcomeAsync("delete employee twice", () => queries.DeleteEmployeeAsync(vendorId, freeEmployeeId, rowVersion));
        }

        await using (var db = await LocalDatabase.OpenAsync())
        {
            var queries = new VendorQueries(db.Context);
            await snapshot.AddOutcomeAsync("insert an existing assignment", () => queries.InsertEmployeeAsync(existing.VendorId, existing.EmployeeId, userId));
            snapshot.Add("insert an existing assignment: rows", await db.ReadRowsAsync(EmployeeRows, new { employeeId = existing.EmployeeId }));
        }

        await using (var db = await LocalDatabase.OpenAsync())
        {
            var queries = new VendorQueries(db.Context);
            await snapshot.AddOutcomeAsync("insert employee at an unknown vendor", () => queries.InsertEmployeeAsync(-1, freeEmployeeId, userId));
        }

        await using (var db = await LocalDatabase.OpenAsync())
        {
            var queries = new VendorQueries(db.Context);
            await snapshot.AddOutcomeAsync("insert an unknown employee", () => queries.InsertEmployeeAsync(vendorId, -1, userId));
        }

        await using (var db = await LocalDatabase.OpenAsync())
        {
            var queries = new VendorQueries(db.Context);
            var rowVersion = await RowVersionAsync(db, existing.VendorId, existing.EmployeeId);
            await snapshot.AddOutcomeAsync("delete an existing assignment", () => queries.DeleteEmployeeAsync(existing.VendorId, existing.EmployeeId, rowVersion));
            snapshot.Add("delete an existing assignment: rows", await db.ReadRowsAsync(EmployeeRows, new { employeeId = existing.EmployeeId }));
            snapshot.Add("delete an existing assignment: count of the vendor", await db.QueryAsync<int>(
                "SELECT COUNT(*) FROM [dbo].[vndr_emp] WHERE [vndr_id] = @vendorId;", new { vendorId = existing.VendorId }));
        }

        snapshot.Verify();
    }

    // ---- Vendor contacts ----

    [LocalDatabaseFact]
    public async Task Vendor_contact_inserts_and_updates_do_what_they_did()
    {
        var snapshot = new ResultSnapshot("VendorQueriesWrites.Contacts");
        int userId;
        int vendorId;
        int contactId;
        await using (var db = await LocalDatabase.OpenAsync())
        {
            userId = await UserAsync(db);
            vendorId = (await db.QueryAsync<int>("SELECT TOP (1) [vndr_id] FROM [dbo].[vendor] WHERE [active_ind] = 'Y' ORDER BY [vndr_id];")).Single();
            contactId = (await db.QueryAsync<int>(
                "SELECT TOP (1) vc.[contact_id] FROM [dbo].[vndr_contact] vc JOIN [dbo].[contact] c ON c.[contact_id] = vc.[contact_id] " +
                "WHERE c.[contact_type_cd] = 'V-P' ORDER BY vc.[contact_id];")).Single();
        }

        var full = new VendorContactValues(
            "Ann", "Parity", "V-P", "Buyer", "user01", "ann@example.com", "ann@external.example.com", "1 Main St", "Suite 2", "Springfield", "IL",
            "62701", "US", "Y");
        var sparse = new VendorContactValues("Bob", "Parity", "V-A", null, null, null, null, null, null, null, null, null, "CA", "N");
        var empty = new VendorContactValues("", "", "V-S", "", "", "", "", "", "", "", "", "", "US ", "");
        var padded = new VendorContactValues(
            " Cy ", " Parity ", "V-P", " Title ", " user ", " cy@example.com ", " cy@external.example.com ", " 2 Main ", " Unit ", " City ", "IL ",
            "62701 ", "US ", "Y");
        var longest = new VendorContactValues(
            new string('F', 30), new string('L', 30), "V-P", new string('T', 50), new string('U', 20), new string('e', 50), new string('x', 50),
            new string('A', 100), new string('B', 100), new string('C', 35), "ABC", new string('9', 9), "US", "Y");
        var tooLong = new VendorContactValues(
            new string('F', 31), new string('L', 31), "V-P", new string('T', 51), new string('U', 21), new string('e', 51), new string('x', 51),
            new string('A', 101), new string('B', 101), new string('C', 36), "ABCD", new string('9', 10), "US X", "YN");
        var lowerCase = full with { ContactTypeCd = "v-p", Country = "us", State = "il" };

        foreach (var (name, values) in new[] { ("full", full), ("sparse", sparse), ("empty", empty), ("padded", padded), ("longest", longest), ("too long", tooLong), ("lower case codes", lowerCase) })
        {
            await using var db = await LocalDatabase.OpenAsync();
            var queries = new VendorQueries(db.Context);
            var before = await LastContactIdAsync(db);
            var newId = 0;
            await snapshot.AddOutcomeAsync($"insert {name}", async () =>
            {
                newId = await queries.InsertContactAsync(vendorId, values, userId);
                return newId > before;
            });
            snapshot.Add($"insert {name}: contact", await db.ReadRowsAsync(ContactRows, new { contactId = newId }));
            snapshot.Add($"insert {name}: link", await db.ReadRowsAsync(LinkRows, new { contactId = newId }));
        }

        foreach (var (name, values) in new[] { ("unknown contact type", full with { ContactTypeCd = "ZZZ" }), ("unknown country", full with { Country = "ZZZ" }) })
        {
            await using var db = await LocalDatabase.OpenAsync();
            var queries = new VendorQueries(db.Context);
            var before = await LastContactIdAsync(db);
            await snapshot.AddOutcomeAsync($"insert {name}", () => queries.InsertContactAsync(vendorId, values, userId));
            snapshot.Add($"insert {name}: new contacts", await db.QueryAsync<int>("SELECT COUNT(*) FROM [dbo].[contact] WHERE [contact_id] > @before;", new { before }));
        }

        await using (var db = await LocalDatabase.OpenAsync())
        {
            var queries = new VendorQueries(db.Context);
            var before = await LastContactIdAsync(db);
            await snapshot.AddOutcomeAsync("insert at an unknown vendor", () => queries.InsertContactAsync(-1, full, userId));
            snapshot.Add("insert at an unknown vendor: new contacts", await db.ReadRowsAsync(
                "SELECT [contact_first_name], [contact_last_name], [contact_type_cd] FROM [dbo].[contact] WHERE [contact_id] > @before ORDER BY [contact_id];", new { before }));
            snapshot.Add("insert at an unknown vendor: new links", await db.QueryAsync<int>(
                "SELECT COUNT(*) FROM [dbo].[vndr_contact] WHERE [contact_id] > @before;", new { before }));
        }

        foreach (var (name, values) in new[] { ("full", full), ("sparse", sparse), ("empty", empty), ("padded", padded), ("longest", longest), ("too long", tooLong), ("lower case codes", lowerCase) })
        {
            await using var db = await LocalDatabase.OpenAsync();
            var queries = new VendorQueries(db.Context);
            var rowVersion = await ContactRowVersionAsync(db, contactId);
            await snapshot.AddOutcomeAsync($"update {name}", () => queries.UpdateContactAsync(contactId, values, rowVersion, userId));
            snapshot.Add($"update {name}: contact", await db.ReadRowsAsync(ContactRows, new { contactId }));
            snapshot.Add($"update {name}: link", await db.ReadRowsAsync(LinkRows, new { contactId }));
        }

        await using (var db = await LocalDatabase.OpenAsync())
        {
            var queries = new VendorQueries(db.Context);
            await snapshot.AddOutcomeAsync("update with a stale row version", () => queries.UpdateContactAsync(contactId, full, new byte[8], userId));
            await snapshot.AddOutcomeAsync("update an unknown contact", () => queries.UpdateContactAsync(-1, full, new byte[8], userId));
            snapshot.Add("update refused: contact", await db.ReadRowsAsync(ContactRows, new { contactId }));
            var rowVersion = await ContactRowVersionAsync(db, contactId);
            await snapshot.AddOutcomeAsync("update unknown contact type", () => queries.UpdateContactAsync(contactId, full with { ContactTypeCd = "ZZZ" }, rowVersion, userId));
            snapshot.Add("update unknown contact type: contact", await db.ReadRowsAsync(ContactRows, new { contactId }));
        }

        await using (var db = await LocalDatabase.OpenAsync())
        {
            var queries = new VendorQueries(db.Context);
            var rowVersion = await ContactRowVersionAsync(db, contactId);
            await snapshot.AddOutcomeAsync("update twice with the same row version: first", () => queries.UpdateContactAsync(contactId, full, rowVersion, userId));
            await snapshot.AddOutcomeAsync("update twice with the same row version: second", () => queries.UpdateContactAsync(contactId, sparse, rowVersion, userId));
            snapshot.Add("update twice with the same row version: contact", await db.ReadRowsAsync(ContactRows, new { contactId }));
        }

        snapshot.Verify();
    }

    [LocalDatabaseFact]
    public async Task Vendor_contact_deletes_do_what_they_did()
    {
        var snapshot = new ResultSnapshot("VendorQueriesWrites.ContactDeletes");
        (int VendorId, int ContactId) free;
        (int VendorId, int ContactId) ordered;
        int neighbour;
        await using (var db = await LocalDatabase.OpenAsync())
        {
            free = (await db.QueryAsync<(int, int)>(
                "SELECT TOP (1) vc.[vndr_id], vc.[contact_id] FROM [dbo].[vndr_contact] vc JOIN [dbo].[contact] c ON c.[contact_id] = vc.[contact_id] " +
                "WHERE c.[contact_type_cd] <> 'V-R' AND NOT EXISTS (SELECT 1 FROM [dbo].[purchase_order] po WHERE po.[contact_id] = c.[contact_id]) " +
                "AND (SELECT COUNT(*) FROM [dbo].[contact_phone_num] p WHERE p.[contact_id] = c.[contact_id]) > 1 " +
                "AND (SELECT COUNT(*) FROM [dbo].[vndr_contact] o WHERE o.[vndr_id] = vc.[vndr_id]) > 1 ORDER BY vc.[contact_id];")).Single();
            ordered = (await db.QueryAsync<(int, int)>(
                "SELECT TOP (1) vc.[vndr_id], vc.[contact_id] FROM [dbo].[vndr_contact] vc " +
                "WHERE EXISTS (SELECT 1 FROM [dbo].[purchase_order] po WHERE po.[contact_id] = vc.[contact_id]) ORDER BY vc.[contact_id];")).Single();
            neighbour = (await db.QueryAsync<int>(
                "SELECT TOP (1) [contact_id] FROM [dbo].[vndr_contact] WHERE [vndr_id] = @vendorId AND [contact_id] <> @contactId ORDER BY [contact_id];",
                new { vendorId = free.VendorId, contactId = free.ContactId })).Single();
        }

        await using (var db = await LocalDatabase.OpenAsync())
        {
            var queries = new VendorQueries(db.Context);
            var lastPhoneId = await LastPhoneIdAsync(db);
            await snapshot.AddOutcomeAsync("delete a contact without orders", () => queries.DeleteContactAsync(free.VendorId, free.ContactId));
            await AddContactStateAsync(snapshot, db, "delete a contact without orders", free.ContactId, lastPhoneId);
            await AddContactStateAsync(snapshot, db, "delete a contact without orders: neighbour", neighbour, lastPhoneId);
            await snapshot.AddOutcomeAsync("delete it again", () => queries.DeleteContactAsync(free.VendorId, free.ContactId));
        }

        await using (var db = await LocalDatabase.OpenAsync())
        {
            var queries = new VendorQueries(db.Context);
            var lastPhoneId = await LastPhoneIdAsync(db);
            await snapshot.AddOutcomeAsync("delete a contact with orders", () => queries.DeleteContactAsync(ordered.VendorId, ordered.ContactId));
            await AddContactStateAsync(snapshot, db, "delete a contact with orders", ordered.ContactId, lastPhoneId);
        }

        await using (var db = await LocalDatabase.OpenAsync())
        {
            var queries = new VendorQueries(db.Context);
            var lastPhoneId = await LastPhoneIdAsync(db);
            await snapshot.AddOutcomeAsync("delete a contact through another vendor", () => queries.DeleteContactAsync(free.VendorId + 1, free.ContactId));
            await AddContactStateAsync(snapshot, db, "delete a contact through another vendor", free.ContactId, lastPhoneId);
        }

        await using (var db = await LocalDatabase.OpenAsync())
        {
            var queries = new VendorQueries(db.Context);
            await snapshot.AddOutcomeAsync("delete an unknown contact", () => queries.DeleteContactAsync(free.VendorId, -1));
        }

        await using (var db = await LocalDatabase.OpenAsync())
        {
            var queries = new VendorQueries(db.Context);
            var userId = await UserAsync(db);
            var lastPhoneId = await LastPhoneIdAsync(db);
            var newId = await queries.InsertContactAsync(free.VendorId, new VendorContactValues(
                "New", "Parity", "V-P", null, null, null, null, null, null, null, null, null, "US", "Y"), userId);
            await queries.SavePhonesAsync(newId, [new VendorContactPhoneValues(0, "P", "5551234567", null, null)], userId);
            await snapshot.AddOutcomeAsync("delete a new contact", () => queries.DeleteContactAsync(free.VendorId, newId));
            await AddContactStateAsync(snapshot, db, "delete a new contact", newId, lastPhoneId);
        }

        snapshot.Verify();
    }

    [LocalDatabaseFact]
    public async Task Vendor_contact_phone_saves_do_what_they_did()
    {
        var snapshot = new ResultSnapshot("VendorQueriesWrites.Phones");
        int userId;
        int contactId;
        int otherPhoneId;
        await using (var db = await LocalDatabase.OpenAsync())
        {
            userId = await UserAsync(db);
            contactId = (await db.QueryAsync<int>(
                "SELECT TOP (1) vc.[contact_id] FROM [dbo].[vndr_contact] vc JOIN [dbo].[contact] c ON c.[contact_id] = vc.[contact_id] " +
                "WHERE c.[contact_type_cd] <> 'V-R' AND (SELECT COUNT(*) FROM [dbo].[contact_phone_num] p WHERE p.[contact_id] = c.[contact_id]) >= 3 " +
                "ORDER BY vc.[contact_id];")).Single();
            otherPhoneId = (await db.QueryAsync<int>(
                "SELECT TOP (1) [contact_phone_num_id] FROM [dbo].[contact_phone_num] WHERE [contact_id] <> @contactId ORDER BY [contact_phone_num_id];", new { contactId })).Single();
        }

        async Task RunAsync(string name, Func<IReadOnlyList<(int Id, byte[] RowVersion)>, IReadOnlyList<VendorContactPhoneValues>> phones)
        {
            await using var db = await LocalDatabase.OpenAsync();
            var queries = new VendorQueries(db.Context);
            var lastPhoneId = await LastPhoneIdAsync(db);
            var existing = await db.QueryAsync<(int, byte[])>(
                "SELECT [contact_phone_num_id], [curr_timestamp] FROM [dbo].[contact_phone_num] WHERE [contact_id] = @contactId ORDER BY [contact_phone_num_id];", new { contactId });
            await snapshot.AddOutcomeAsync(name, () => queries.SavePhonesAsync(contactId, phones(existing), userId));
            snapshot.Add($"{name}: phones", await db.ReadRowsAsync(PhoneRows, new { contactId, lastPhoneId }));
            snapshot.Add($"{name}: other phone", await db.ReadRowsAsync(
                "SELECT [contact_id], [contact_phone_num], [contact_phone_type_ind], [contact_phone_ext], [last_update_userid], [last_update_dt] " +
                "FROM [dbo].[contact_phone_num] WHERE [contact_phone_num_id] = @otherPhoneId;", new { otherPhoneId }));
        }

        await RunAsync("no phones", _ => []);
        await RunAsync("keep all unchanged", existing => [.. existing.Select((p, i) => new VendorContactPhoneValues(p.Id, i == 0 ? "P" : "P2", "555000000" + i, null, p.RowVersion))]);
        await RunAsync("keep the first, update it, add two", existing =>
        [
            new VendorContactPhoneValues(existing[0].Id, "P", "(555) 123-4567", "123", existing[0].RowVersion),
            new VendorContactPhoneValues(0, "P2", "5559876543", null, null),
            new VendorContactPhoneValues(0, "F", "5551112222", "", null),
        ]);
        await RunAsync("padded and longest values", existing =>
        [
            new VendorContactPhoneValues(existing[0].Id, " P ", new string('1', 20), new string('2', 10), existing[0].RowVersion),
            new VendorContactPhoneValues(0, "P2", " 555 ", " 12 ", null),
        ]);
        await RunAsync("too long values", existing =>
        [
            new VendorContactPhoneValues(existing[0].Id, "PPPP", new string('1', 21), new string('2', 11), existing[0].RowVersion),
            new VendorContactPhoneValues(0, "F2XX", new string('3', 25), new string('4', 12), null),
        ]);
        await RunAsync("stale row version", existing =>
        [
            new VendorContactPhoneValues(0, "P", "5550000001", null, null),
            new VendorContactPhoneValues(existing[0].Id, "P", "5550000002", null, new byte[8]),
            new VendorContactPhoneValues(0, "F", "5550000003", null, null),
        ]);
        await RunAsync("null row version", existing => [new VendorContactPhoneValues(existing[0].Id, "P", "5550000004", null, null)]);
        await RunAsync("phone of another contact", _ => [new VendorContactPhoneValues(otherPhoneId, "P", "5550000005", null, new byte[8])]);
        await RunAsync("unknown phone id", _ => [new VendorContactPhoneValues(int.MaxValue, "P", "5550000006", null, new byte[8])]);
        await RunAsync("null number", _ => [new VendorContactPhoneValues(0, "P", null!, null, null)]);

        await using (var db = await LocalDatabase.OpenAsync())
        {
            var queries = new VendorQueries(db.Context);
            await snapshot.AddOutcomeAsync("phones of an unknown contact", () => queries.SavePhonesAsync(-1, [new VendorContactPhoneValues(0, "P", "5550000007", null, null)], userId));
            await snapshot.AddOutcomeAsync("no phones of an unknown contact", () => queries.SavePhonesAsync(-1, [], userId));
        }

        snapshot.Verify();
    }

    private static async Task AddContactStateAsync(ResultSnapshot snapshot, LocalDatabase db, string name, int contactId, int lastPhoneId)
    {
        snapshot.Add($"{name}: contact", await db.ReadRowsAsync(ContactRows, new { contactId }));
        snapshot.Add($"{name}: link", await db.ReadRowsAsync(LinkRows, new { contactId }));
        snapshot.Add($"{name}: phones", await db.ReadRowsAsync(PhoneRows, new { contactId, lastPhoneId }));
    }

    private static async Task<int> UserAsync(LocalDatabase db) =>
        (await db.QueryAsync<int>("SELECT TOP (1) [emp_id] FROM [dbo].[employee] WHERE [active_ind] = 'Y' ORDER BY [emp_id];")).Single();

    private static async Task<int> LastContactIdAsync(LocalDatabase db) =>
        (await db.QueryAsync<int>("SELECT ISNULL(MAX([contact_id]), 0) FROM [dbo].[contact];")).Single();

    private static async Task<int> LastPhoneIdAsync(LocalDatabase db) =>
        (await db.QueryAsync<int>("SELECT ISNULL(MAX([contact_phone_num_id]), 0) FROM [dbo].[contact_phone_num];")).Single();

    private static async Task<byte[]> RowVersionAsync(LocalDatabase db, int vendorId, int employeeId) =>
        (await db.QueryAsync<byte[]>(
            "SELECT [curr_timestamp] FROM [dbo].[vndr_emp] WHERE [vndr_id] = @vendorId AND [emp_id] = @employeeId;", new { vendorId, employeeId })).Single();

    private static async Task<byte[]> ContactRowVersionAsync(LocalDatabase db, int contactId) =>
        (await db.QueryAsync<byte[]>("SELECT [curr_timestamp] FROM [dbo].[contact] WHERE [contact_id] = @contactId;", new { contactId })).Single();
}
