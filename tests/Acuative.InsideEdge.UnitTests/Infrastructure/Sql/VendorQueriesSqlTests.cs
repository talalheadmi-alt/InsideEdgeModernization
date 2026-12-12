using Acuative.InsideEdge.Application.Setup.Vendors.Contracts;
using Acuative.InsideEdge.Infrastructure.Persistence;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Vendors.Queries;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>
/// Every read, update and delete of the Vendor screen and its Vendor Employee and Vendor Contact popups, checked against
/// Baselines/VendorQueries.sql.txt. The inserts (SaveChanges) are covered by the database tests.
/// </summary>
public sealed class VendorQueriesSqlTests
{
    private static readonly byte[] RowVersion = [0, 0, 0, 0, 0, 0, 7, 209];

    [Fact]
    public async Task Vendor_sql_matches_its_baseline()
    {
        var baseline = new SqlBaseline("VendorQueries");
        var values = new VendorContactValues(
            "Ann", "Lee", "V-P", "Buyer", "alee", "ann@example.com", null, "1 Main St", null, "Atlanta", "GA", "30301", "US", "Y");

        await baseline.RunAsync("country", (_, c) => Queries(c).FindCountryAsync("US"));
        await baseline.RunAsync("country: over-long code", (_, c) => Queries(c).FindCountryAsync("USAX"));
        await baseline.RunAsync("vendor types", (_, c) => Queries(c).GetVendorTypesAsync());
        await baseline.RunAsync("terms", (_, c) => Queries(c).GetTermsAsync());
        await baseline.RunAsync("vendor type names", (_, c) => Queries(c).GetVendorTypeNamesAsync());
        await baseline.RunAsync("terms names", (_, c) => Queries(c).GetTermsNamesAsync());
        await baseline.RunAsync("vendor type of a vendor", (_, c) => Queries(c).FindVendorTypeAsync(12));
        await baseline.RunAsync("employee count", (_, c) => Queries(c).CountEmployeesAsync(12), 0);
        await baseline.RunAsync("vendor employees", (_, c) => Queries(c).GetEmployeesAsync(12));
        await baseline.RunAsync("employee candidates", (_, c) => Queries(c).GetEmployeeCandidatesAsync());
        await baseline.RunAsync("eligible employee", (_, c) => Queries(c).IsEligibleEmployeeAsync(15), false);
        await baseline.RunAsync("vendor of an employee", (_, c) => Queries(c).FindVendorOfEmployeeAsync(15));
        await baseline.RunAsync("vendors by employee: no name", (_, c) => Queries(c).FindVendorsByEmployeeAsync(15, null));
        await baseline.RunAsync("vendors by last name", (_, c) => Queries(c).FindVendorsByEmployeeAsync(null, "Sm"));
        await baseline.RunAsync("vendors by employee and LIKE characters", (_, c) => Queries(c).FindVendorsByEmployeeAsync(15, "O'B_%[x\\"));
        await baseline.RunAsync("vendors by an over-long last name", (_, c) => Queries(c).FindVendorsByEmployeeAsync(null, new string('A', 45)));
        await baseline.RunAsync("delete employee", (_, c) => Queries(c).DeleteEmployeeAsync(12, 15, RowVersion), 1);
        await baseline.RunAsync("delete employee: stale", (_, c) => Queries(c).DeleteEmployeeAsync(12, 15, RowVersion), 0);
        await baseline.RunAsync("contacts", (_, c) => Queries(c).GetContactsAsync(12));
        await baseline.RunAsync("contact: not found", (_, c) => Queries(c).FindContactAsync(12, 40));
        await baseline.RunAsync("contact: found", (_, c) => Queries(c).FindContactAsync(12, 40), SqlBaseline.Rows(ContactRow()));
        await baseline.RunAsync("contact types", (_, c) => Queries(c).GetContactTypesAsync());
        await baseline.RunAsync("update contact", (_, c) => Queries(c).UpdateContactAsync(40, values, RowVersion, 99), 1);
        await baseline.RunAsync(
            "update contact: over-long values, stale",
            (_, c) => Queries(c).UpdateContactAsync(40, values with { FirstName = new string('F', 35), Country = "US X", ActiveInd = "YY" }, RowVersion, 99),
            0);
        await baseline.RunAsync("delete contact: used by purchase orders", (_, c) => Queries(c).DeleteContactAsync(12, 40), true);
        await baseline.RunAsync("delete contact", (_, c) => Queries(c).DeleteContactAsync(12, 40), false, 1, 2, 1);
        await baseline.RunAsync("save phones: none", (_, c) => Queries(c).SavePhonesAsync(40, [], 99), 2);
        await baseline.RunAsync(
            "save phones: keep and update two",
            (_, c) => Queries(c).SavePhonesAsync(
                40,
                [new VendorContactPhoneValues(7, "P", "404-555-0100", "12", RowVersion), new VendorContactPhoneValues(8, "F", new string('9', 25), null, RowVersion)],
                99),
            1, 1, 1);
        await baseline.RunAsync(
            "save phones: stale",
            (_, c) => Queries(c).SavePhonesAsync(40, [new VendorContactPhoneValues(7, "P", "404-555-0100", null, null)], 99),
            0, 0);

        baseline.Verify();
    }

    /// <summary>A row of the contact read, its columns in the order of the LINQ projection.</summary>
    private static object ContactRow() => new
    {
        ContactId = 40,
        VndrId = 12,
        ContactFirstName = (string?)"Ann",
        ContactLastName = (string?)"Lee",
        ContactTypeCd = "V-P",
        TitleDesc = (string?)null,
        VndrUserId = (string?)null,
        ContactEmailAddr = (string?)null,
        ContactEmailAddrExternal = (string?)null,
        ContactAddr1 = (string?)null,
        ContactAddr2 = (string?)null,
        ContactCity = (string?)null,
        ContactState = (string?)null,
        ContactZip = (string?)null,
        ContactCountry = "US",
        ActiveInd = "Y",
        LastUpdateUserId = 99,
        LastUpdateDt = new DateTime(2026, 1, 2),
        LastUpdateUserName = (string?)"99 - Doe, Jo",
        RowVersion,
    };

    private static VendorQueries Queries(AppDbContext context) => new(context);
}
