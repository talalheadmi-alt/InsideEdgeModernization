using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using Acuative.InsideEdge.Infrastructure.Persistence;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Employees.Queries;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>Every command of the Employee Phone Numbers screen, checked against Baselines/EmployeePhoneQueries.sql.txt.</summary>
public sealed class EmployeePhoneQueriesSqlTests
{
    [Fact]
    public async Task Employee_phone_sql_matches_its_baseline()
    {
        var baseline = new SqlBaseline("EmployeePhoneQueries");
        var employees = SqlBaseline.Rows(Employee(15, "SMITH", "JO", "N"), Employee(16, "JONES", "AL", "Y"));
        var employee = SqlBaseline.Rows(Employee(15, "SMITH", "JO", "N"));
        var types = SqlBaseline.Rows(new { EmployeeId = 15, Description = "TECHNICIAN" }, new { EmployeeId = 16, Description = "DRIVER" });

        await baseline.RunAsync("employees: no filter", (d, c) => Queries(c).GetEmployeesAsync(new EmployeePhoneEmployeeFilter(null, null, null, false), 1, 50), 0);
        await baseline.RunAsync(
            "employees: every filter, page 2 of 25, with rows",
            (d, c) => Queries(c).GetEmployeesAsync(new EmployeePhoneEmployeeFilter(15, "TECH", 3, true), 2, 25),
            2,
            employees,
            types);
        await baseline.RunAsync("employee: not found", (d, c) => Queries(c).FindEmployeeAsync(15));
        await baseline.RunAsync("employee: found", (d, c) => Queries(c).FindEmployeeAsync(15), employee, types);
        await baseline.RunAsync("phones", (d, c) => Queries(c).GetPhonesAsync(15));
        await baseline.RunAsync("phone", (d, c) => Queries(c).FindPhoneAsync(7));
        await baseline.RunAsync("phone types", (d, c) => Queries(c).GetPhoneTypesAsync());
        await baseline.RunAsync("carriers", (d, c) => Queries(c).GetCarriersAsync());
        await baseline.RunAsync("phone of type", (d, c) => Queries(c).HasPhoneOfTypeAsync(15, "PRI", null), false);
        await baseline.RunAsync("phone of type: one excluded", (d, c) => Queries(c).HasPhoneOfTypeAsync(15, "CEL", 7), false);

        baseline.Verify();
    }

    /// <summary>A row of the employee list, its columns in the order of the LINQ projection.</summary>
    private static object Employee(int id, string lastName, string firstName, string consultant) => new
    {
        EmployeeId = id,
        LastName = lastName,
        FirstName = firstName,
        City = (string?)"ATLANTA",
        State = (string?)"GA",
        Zip = (string?)"30301",
        Country = (string?)"USA",
        OfficeCode = (string?)null,
        Region = (int?)3,
        ConsultantIndicator = consultant,
        ActiveIndicator = "Y",
        PhoneMask = (string?)"(###) ###-####",
        UsTerritoryIndicator = (string?)null
    };

    private static EmployeePhoneQueries Queries(AppDbContext context) => new(context);
}
