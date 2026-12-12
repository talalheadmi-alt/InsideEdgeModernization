using Acuative.InsideEdge.Infrastructure.Persistence;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Employees.Queries;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>Every command of the employee search and combos, checked against Baselines/EmployeeSearchQueries.sql.txt.</summary>
public sealed class EmployeeSearchQueriesSqlTests
{
    [Fact]
    public async Task Employee_search_sql_matches_its_baseline()
    {
        var baseline = new SqlBaseline("EmployeeSearchQueries");

        await baseline.RunAsync("search: prefix", (d, c) => Queries(c).SearchByLastNameAsync("SMI"));
        await baseline.RunAsync("search: empty prefix", (d, c) => Queries(c).SearchByLastNameAsync(string.Empty));
        await baseline.RunAsync("search: LIKE characters", (d, c) => Queries(c).SearchByLastNameAsync("O'Br_%[x\\"));
        await baseline.RunAsync("employee types", (d, c) => Queries(c).GetEmployeeTypesAsync());
        await baseline.RunAsync("regions", (d, c) => Queries(c).GetRegionsAsync());
        await baseline.RunAsync("dispatch zones", (d, c) => Queries(c).GetDispatchZonesAsync());

        baseline.Verify();
    }

    private static EmployeeSearchQueries Queries(AppDbContext context) => new(context);
}
