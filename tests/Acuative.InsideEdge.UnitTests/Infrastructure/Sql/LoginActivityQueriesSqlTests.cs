using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using Acuative.InsideEdge.Infrastructure.Persistence;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Employees.Queries;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>Every command of the Employee Login Activity screen, checked against Baselines/LoginActivityQueries.sql.txt.</summary>
public sealed class LoginActivityQueriesSqlTests
{
    [Fact]
    public async Task Login_activity_sql_matches_its_baseline()
    {
        var baseline = new SqlBaseline("LoginActivityQueries");

        await baseline.RunAsync("search: everything", (d, c) => Queries(d, c).SearchAsync(new LoginActivityFilter(null, "ALL", null, null), 1, 50), 0);
        await baseline.RunAsync(
            "search: employee, type and dates, page 3 of 25",
            (d, c) => Queries(d, c).SearchAsync(new LoginActivityFilter(15, "SL", new DateTime(2026, 1, 2, 13, 14, 15), new DateTime(2026, 2, 3, 16, 17, 18)), 3, 25), 0);
        await baseline.RunAsync("search: start date only", (d, c) => Queries(d, c).SearchAsync(new LoginActivityFilter(null, "FL", new DateTime(2026, 1, 2), null), 1, 50), 0);
        await baseline.RunAsync("search: end date only", (d, c) => Queries(d, c).SearchAsync(new LoginActivityFilter(null, "CP", null, new DateTime(2026, 2, 3)), 1, 50), 0);
        await baseline.RunAsync("employee", (d, c) => Queries(d, c).FindEmployeeAsync(15));
        await baseline.RunAsync("mark today's change as reset", (d, c) => Queries(d, c).MarkTodaysPasswordChangeAsResetAsync(15, 99));
        await baseline.RunAsync("administrator reset", (d, c) => Queries(d, c).AddAdministratorResetAsync(15, "10.0.0.1", 99, "Reset by the administrator"));
        await baseline.RunAsync("administrator reset: no address", (d, c) => Queries(d, c).AddAdministratorResetAsync(15, null, 99, string.Empty));
        await baseline.RunAsync(
            "administrator reset: long address and comments cut",
            (d, c) => Queries(d, c).AddAdministratorResetAsync(15, new string('1', 60), 99, new string('c', 510)));

        baseline.Verify();
    }

    private static LoginActivityQueries Queries(IDapperContext dapper, AppDbContext context) => new(dapper, context);
}
