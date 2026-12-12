using Acuative.InsideEdge.Application.Setup.Vendors.Contracts;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Vendors.Queries;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Vendors.Repositories;
using Acuative.InsideEdge.SharedKernel.Paging;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>
/// Every read of the Vendor screen and its Vendor Employee and Vendor Contact popups against a local copy of the legacy
/// database, compared with the rows the same reads returned before a change (see <see cref="ResultSnapshot"/>). Inputs
/// are picked from the data by plain lookups that do not use the code under test. Reads only, inside a transaction that
/// is rolled back.
/// </summary>
[Collection(LocalDatabaseCollection.Name)]
public sealed class VendorQueriesDatabaseTests
{
    [LocalDatabaseFact]
    public async Task Vendor_reads_return_the_recorded_rows()
    {
        await using var db = await LocalDatabase.OpenAsync();
        var queries = new VendorQueries(db.Context);
        var snapshot = new ResultSnapshot("VendorQueries");

        var countries = await db.QueryAsync<string>(
            "SELECT RTRIM([country]) FROM (SELECT TOP (4) [country] FROM [dbo].[country] ORDER BY [country]) f " +
            "UNION SELECT RTRIM([country]) FROM [dbo].[country] WHERE [active_ind] <> 'Y' OR [us_territory_ind] = 'Y' OR [zip_mask] IS NULL OR [phone_mask] IS NULL " +
            "OR RTRIM([country]) IN ('US', 'CA', 'PR') ORDER BY 1;");
        var vendors = await db.QueryAsync<int>(
            "SELECT [vndr_id] FROM (SELECT TOP (5) [vndr_id] FROM [dbo].[vendor] ORDER BY [vndr_id]) f " +
            "UNION SELECT [vndr_id] FROM (SELECT TOP (8) [vndr_id] FROM [dbo].[vndr_emp] GROUP BY [vndr_id] ORDER BY COUNT(*) DESC, [vndr_id]) e " +
            "UNION SELECT [vndr_id] FROM (SELECT TOP (8) vc.[vndr_id] FROM [dbo].[vndr_contact] vc JOIN [dbo].[contact] c ON c.[contact_id] = vc.[contact_id] " +
            "WHERE c.[contact_type_cd] <> 'V-R' GROUP BY vc.[vndr_id] ORDER BY COUNT(*) DESC, vc.[vndr_id]) c " +
            "UNION SELECT [vndr_id] FROM (SELECT TOP (3) vc.[vndr_id] FROM [dbo].[vndr_contact] vc JOIN [dbo].[contact] c ON c.[contact_id] = vc.[contact_id] " +
            "GROUP BY vc.[vndr_id] HAVING MIN(c.[contact_type_cd]) = 'V-R' AND MAX(c.[contact_type_cd]) = 'V-R' ORDER BY vc.[vndr_id]) r " +
            "UNION SELECT [vndr_id] FROM (SELECT TOP (3) vc.[vndr_id] FROM [dbo].[vndr_contact] vc JOIN [dbo].[contact] c ON c.[contact_id] = vc.[contact_id] " +
            "WHERE c.[contact_type_cd] <> 'V-R' AND c.[contact_first_name] IS NULL AND c.[contact_last_name] IS NULL ORDER BY vc.[vndr_id]) n " +
            "ORDER BY 1;");
        var contacts = await db.QueryAsync<(int VendorId, int ContactId)>(
            "SELECT [vndr_id], [contact_id] FROM (SELECT TOP (6) vc.[vndr_id], vc.[contact_id] FROM [dbo].[vndr_contact] vc JOIN [dbo].[contact] c ON c.[contact_id] = vc.[contact_id] " +
            "WHERE c.[contact_type_cd] <> 'V-R' ORDER BY (SELECT COUNT(*) FROM [dbo].[contact_phone_num] p WHERE p.[contact_id] = c.[contact_id]) DESC, vc.[contact_id]) p " +
            "UNION SELECT [vndr_id], [contact_id] FROM (SELECT TOP (4) vc.[vndr_id], vc.[contact_id] FROM [dbo].[vndr_contact] vc JOIN [dbo].[contact] c ON c.[contact_id] = vc.[contact_id] " +
            "WHERE c.[contact_type_cd] <> 'V-R' AND (c.[contact_first_name] IS NULL OR c.[active_ind] IS NULL OR c.[last_update_userid] NOT IN (SELECT [emp_id] FROM [dbo].[employee])) ORDER BY vc.[contact_id]) n " +
            "UNION SELECT [vndr_id], [contact_id] FROM (SELECT TOP (4) vc.[vndr_id], vc.[contact_id] FROM [dbo].[vndr_contact] vc JOIN [dbo].[contact] c ON c.[contact_id] = vc.[contact_id] " +
            "WHERE c.[contact_type_cd] <> 'V-R' ORDER BY vc.[contact_id] DESC) l " +
            "ORDER BY 2;");
        var resourceContact = (await db.QueryAsync<(int VendorId, int ContactId)>(
            "SELECT TOP (1) vc.[vndr_id], vc.[contact_id] FROM [dbo].[vndr_contact] vc JOIN [dbo].[contact] c ON c.[contact_id] = vc.[contact_id] " +
            "WHERE c.[contact_type_cd] = 'V-R' ORDER BY vc.[contact_id];")).Single();
        var assigned = await db.QueryAsync<int>(
            "SELECT [emp_id] FROM (SELECT TOP (6) [emp_id] FROM [dbo].[vndr_emp] ORDER BY [emp_id]) f " +
            "UNION SELECT [emp_id] FROM (SELECT TOP (3) [emp_id] FROM [dbo].[vndr_emp] GROUP BY [emp_id] HAVING COUNT(*) > 1 ORDER BY [emp_id]) m ORDER BY 1;");
        var others = await db.QueryAsync<int>(
            "SELECT [emp_id] FROM (SELECT TOP (3) [emp_id] FROM [dbo].[employee] WHERE [active_ind] <> 'Y' AND [consultant_ind] = 'Y' ORDER BY [emp_id]) a " +
            "UNION SELECT [emp_id] FROM (SELECT TOP (3) [emp_id] FROM [dbo].[employee] WHERE [active_ind] = 'Y' AND [consultant_ind] <> 'Y' ORDER BY [emp_id]) c " +
            "UNION SELECT [emp_id] FROM (SELECT TOP (3) e.[emp_id] FROM [dbo].[employee] e WHERE e.[active_ind] = 'Y' AND e.[consultant_ind] = 'Y' " +
            "AND NOT EXISTS (SELECT 1 FROM [dbo].[emp_emp_type] t WHERE t.[emp_id] = e.[emp_id] AND t.[emp_type_cd] IN ('TECH', 'TS')) ORDER BY e.[emp_id]) t " +
            "UNION SELECT [emp_id] FROM (SELECT TOP (4) e.[emp_id] FROM [dbo].[employee] e WHERE e.[active_ind] = 'Y' AND e.[consultant_ind] = 'Y' " +
            "AND EXISTS (SELECT 1 FROM [dbo].[emp_emp_type] t WHERE t.[emp_id] = e.[emp_id] AND t.[emp_type_cd] IN ('TECH', 'TS')) ORDER BY e.[emp_id]) g " +
            "ORDER BY 1;");
        var lastNames = await db.QueryAsync<string>(
            "SELECT TOP (3) LEFT(RTRIM(e.[emp_last_name]), 2) FROM [dbo].[vndr_emp] ve JOIN [dbo].[employee] e ON e.[emp_id] = ve.[emp_id] " +
            "GROUP BY LEFT(RTRIM(e.[emp_last_name]), 2) ORDER BY COUNT(*) DESC, 1;");
        var fullLastName = (await db.QueryAsync<string>(
            "SELECT TOP (1) RTRIM(e.[emp_last_name]) FROM [dbo].[vndr_emp] ve JOIN [dbo].[employee] e ON e.[emp_id] = ve.[emp_id] ORDER BY ve.[emp_id];")).Single();
        Assert.NotEmpty(vendors);
        Assert.NotEmpty(contacts);
        Assert.NotEmpty(assigned);
        Assert.NotEmpty(others);

        foreach (var country in countries.Concat(["us", "US ", " US", "USA", "XX", "", "USAX"]).Distinct(StringComparer.Ordinal))
        {
            snapshot.Add($"country '{country}'", await queries.FindCountryAsync(country));
        }

        snapshot.Add("vendor types", await queries.GetVendorTypesAsync());
        snapshot.Add("terms", await queries.GetTermsAsync());
        snapshot.Add("vendor type names", Sorted(await queries.GetVendorTypeNamesAsync()));
        snapshot.Add("terms names", Sorted(await queries.GetTermsNamesAsync()));
        snapshot.Add("contact types", await queries.GetContactTypesAsync());

        foreach (var vendorId in vendors.Union([0, -1, int.MaxValue]))
        {
            snapshot.Add($"vendor {vendorId} type", await queries.FindVendorTypeAsync(vendorId));
            snapshot.Add($"vendor {vendorId} employee count", await queries.CountEmployeesAsync(vendorId));
            snapshot.Add($"vendor {vendorId} employees", await queries.GetEmployeesAsync(vendorId));
            snapshot.Add($"vendor {vendorId} contacts", await queries.GetContactsAsync(vendorId));
        }

        snapshot.Add("employee candidates", await queries.GetEmployeeCandidatesAsync());
        foreach (var employeeId in assigned.Union(others).Concat([0, -1, int.MaxValue]))
        {
            snapshot.Add($"employee {employeeId} eligible", await queries.IsEligibleEmployeeAsync(employeeId));
            snapshot.Add($"employee {employeeId} vendor", await queries.FindVendorOfEmployeeAsync(employeeId));
            await AddReadAsync(snapshot, $"vendors by employee {employeeId}", () => queries.FindVendorsByEmployeeAsync(employeeId, null));
        }

        await AddReadAsync(snapshot, "vendors by employee: no filter", () => queries.FindVendorsByEmployeeAsync(null, null));
        foreach (var prefix in lastNames.Concat([fullLastName, fullLastName + " ", fullLastName.ToLowerInvariant(), "", " ", "%", "_", "[", "\\", "O'", "Z%", "ZZZZ"]))
        {
            await AddReadAsync(snapshot, $"vendors by last name '{prefix}'", () => queries.FindVendorsByEmployeeAsync(null, prefix));
        }

        await AddReadAsync(snapshot, "vendors by employee and last name", () => queries.FindVendorsByEmployeeAsync(assigned[0], fullLastName));
        await AddReadAsync(snapshot, "vendors by employee and other last name", () => queries.FindVendorsByEmployeeAsync(assigned[0], "ZZZZ"));

        foreach (var (vendorId, contactId) in contacts)
        {
            snapshot.Add($"contact {vendorId}/{contactId}", await queries.FindContactAsync(vendorId, contactId));
        }

        snapshot.Add("contact of another vendor", await queries.FindContactAsync(contacts[0].VendorId + 1, contacts[0].ContactId));
        snapshot.Add("vendor resource contact", await queries.FindContactAsync(resourceContact.VendorId, resourceContact.ContactId));
        snapshot.Add("unknown contact", await queries.FindContactAsync(contacts[0].VendorId, 0));

        snapshot.Verify();
    }

    [LocalDatabaseFact]
    public async Task Vendor_repository_reads_return_the_recorded_rows()
    {
        await using var db = await LocalDatabase.OpenAsync();
        var repository = new VendorReadRepository(db.Context, db.Dapper);
        var snapshot = new ResultSnapshot("VendorReadRepository");

        var vendors = await db.QueryAsync<int>(
            "SELECT [vndr_id] FROM (SELECT TOP (8) [vndr_id] FROM [dbo].[vendor] ORDER BY [vndr_id]) f " +
            "UNION SELECT [vndr_id] FROM (SELECT TOP (4) [vndr_id] FROM [dbo].[vendor] WHERE [last_update_userid] NOT IN (SELECT [emp_id] FROM [dbo].[employee]) ORDER BY [vndr_id]) u " +
            "UNION SELECT [vndr_id] FROM (SELECT TOP (4) [vndr_id] FROM [dbo].[vendor] WHERE [vndr_type_cd] NOT IN (SELECT [vndr_type_cd] FROM [dbo].[vndr_type]) " +
            "OR [terms_cd] NOT IN (SELECT [terms_cd] FROM [dbo].[terms_of_billing]) ORDER BY [vndr_id]) m " +
            "UNION SELECT [vndr_id] FROM (SELECT TOP (4) [vndr_id] FROM [dbo].[vendor] ORDER BY [vndr_id] DESC) l ORDER BY 1;");
        Assert.NotEmpty(vendors);

        snapshot.Add("page 1", await repository.GetPageAsync<VendorDto>(new PageRequest()));
        snapshot.Add("page 3 of 25", await repository.GetPageAsync<VendorDto>(new PageRequest { Page = 3, PageSize = 25 }));
        snapshot.Add("page beyond the end", await repository.GetPageAsync<VendorDto>(new PageRequest { Page = 10000, PageSize = 50 }));
        snapshot.Add("active only", await repository.GetPageAsync<VendorDto>(new PageRequest { ActiveOnly = true }));
        snapshot.Add("search", await repository.GetPageAsync<VendorDto>(new PageRequest { Search = "Inc" }));
        foreach (var vendorId in vendors.Concat([0, -1]))
        {
            snapshot.Add($"vendor {vendorId}", await repository.GetByKeyAsync<VendorDto>([vendorId]));
        }

        snapshot.Verify();
    }

    /// <summary>Adds the rows of a read, or how it fails (the current employee-id search throws before reaching SQL).</summary>
    private static async Task AddReadAsync<T>(ResultSnapshot snapshot, string scenario, Func<Task<T>> read)
    {
        try
        {
            snapshot.Add(scenario, await read());
        }
        catch (Exception exception)
        {
            snapshot.Add(scenario, new { Exception = exception.GetType().Name, exception.Message });
        }
    }

    private static List<KeyValuePair<string, string>> Sorted(IReadOnlyDictionary<string, string> names) =>
        [.. names.OrderBy(n => n.Key, StringComparer.Ordinal)];
}
