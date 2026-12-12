using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using Acuative.InsideEdge.Infrastructure.Persistence;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Employees.Queries;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>Every read and set-based write of the Employees screen, for each filter, sort and value shape, checked against Baselines/EmployeeQueries.sql.txt.</summary>
public sealed class EmployeeQueriesSqlTests
{
    private static readonly byte[] Version = [0, 0, 0, 0, 0, 0, 0, 9];

    [Fact]
    public async Task Employee_sql_matches_its_baseline()
    {
        var baseline = new SqlBaseline("EmployeeQueries");
        var all = new EmployeeListFilter(null, null, null, null, false);
        var prefixes = new EmployeeListFilter(null, " Sm ", "Jo", "j_s%", false);

        await baseline.RunAsync("search: defaults", (d, c) => Queries(d, c).SearchAsync(all, null, false, 1, 25), 0);
        await baseline.RunAsync(
            "search: id, prefixes with LIKE characters, active only, page 3 of 10",
            (d, c) => Queries(d, c).SearchAsync(new EmployeeListFilter(42, " O'Br_%[x\\ ", "Jo", "j_s%", true), null, true, 3, 10), 0);
        foreach (var key in EmployeeListSort.Keys)
        {
            await baseline.RunAsync($"search: sorted by {key} descending", (d, c) => Queries(d, c).SearchAsync(prefixes, key, true, 1, 25), 0);
        }

        await baseline.RunAsync("search: sorted by lastName ascending", (d, c) => Queries(d, c).SearchAsync(prefixes, "lastName", false, 1, 25), 0);
        await baseline.RunAsync("search: unknown sort key", (d, c) => Queries(d, c).SearchAsync(prefixes, "notAColumn", true, 1, 25), 0);
        await baseline.RunAsync("find", (d, c) => Queries(d, c).FindAsync(42));
        await baseline.RunAsync("exists", (d, c) => Queries(d, c).ExistsAsync(42), false);
        await baseline.RunAsync("name exists", (d, c) => Queries(d, c).NameExistsAsync("Smith", "John"), false);
        await baseline.RunAsync("name exists: longer than the column", (d, c) => Queries(d, c).NameExistsAsync(new string('S', 35), "John"), false);
        await baseline.RunAsync("LAN id conflict", (d, c) => Queries(d, c).FindLanIdConflictAsync(42, "jsmith"));
        await baseline.RunAsync("history", (d, c) => Queries(d, c).GetHistoryAsync(42));
        await baseline.RunAsync("employee types", (d, c) => Queries(d, c).GetEmployeeTypesAsync());
        await baseline.RunAsync("employment types", (d, c) => Queries(d, c).GetEmploymentTypesAsync());
        await baseline.RunAsync("titles", (d, c) => Queries(d, c).GetTitlesAsync());
        await baseline.RunAsync("departments", (d, c) => Queries(d, c).GetDepartmentsAsync());
        await baseline.RunAsync("offices", (d, c) => Queries(d, c).GetOfficesAsync());
        await baseline.RunAsync("GPS sources", (d, c) => Queries(d, c).GetGpsSourcesAsync());
        await baseline.RunAsync("reason codes", (d, c) => Queries(d, c).GetReasonCodesAsync());
        await baseline.RunAsync("reports to: no filter", (d, c) => Queries(d, c).SearchReportsToAsync(null, null, null, 0));
        await baseline.RunAsync("reports to: id and prefixes", (d, c) => Queries(d, c).SearchReportsToAsync(42, "Sm", "J_", 500));
        await baseline.RunAsync("skills", (d, c) => Queries(d, c).GetSkillsAsync(42));
        await baseline.RunAsync("credit cards", (d, c) => Queries(d, c).GetCreditCardsAsync(42));
        await baseline.RunAsync("credit card types", (d, c) => Queries(d, c).GetCreditCardTypesAsync());
        await baseline.RunAsync("save: update reads the commission flag", (d, c) => Queries(d, c).SaveAsync(new EmployeeSaveValues { EmployeeId = 42 }, 7));
        await baseline.RunAsync(
            "update credit card",
            (d, c) => Queries(d, c).UpdateCreditCardAsync(42, new("VISA", "4111", new DateTime(2028, 1, 15, 8, 0, 0)), Version, 7), 1);
        await baseline.RunAsync(
            "update credit card: nothing updated",
            (d, c) => Queries(d, c).UpdateCreditCardAsync(42, new("VISA", "1234567890123456789", new DateTime(2028, 1, 15)), Version, 7), 0);
        await baseline.RunAsync("delete credit card", (d, c) => Queries(d, c).DeleteCreditCardAsync(42, "VISA", Version), 1);
        await baseline.RunAsync("delete credit card: nothing deleted", (d, c) => Queries(d, c).DeleteCreditCardAsync(42, "VISA", Version), 0);

        baseline.Verify();
    }

    private static EmployeeQueries Queries(IDapperContext dapper, AppDbContext context) => new(dapper, context);
}
