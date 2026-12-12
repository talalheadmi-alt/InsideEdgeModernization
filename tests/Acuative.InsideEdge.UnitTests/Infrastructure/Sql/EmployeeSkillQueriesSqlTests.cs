using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using Acuative.InsideEdge.Infrastructure.Persistence;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Employees.Queries;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>Every command of the Employee Skill Assignment screen, checked against Baselines/EmployeeSkillQueries.sql.txt.</summary>
public sealed class EmployeeSkillQueriesSqlTests
{
    private static readonly EmployeeSkillFilter NoFilter = new(null, null, null, null, null);
    private static readonly EmployeeSkillFilter EveryFilter = new(15, 3, 2, "TECH", "A1");

    [Fact]
    public async Task Employee_skill_sql_matches_its_baseline()
    {
        var baseline = new SqlBaseline("EmployeeSkillQueries");

        await baseline.RunAsync("assignments: no filter", (d, c) => Queries(c).GetAssignmentsAsync(NoFilter, 1, 50), 0);
        await baseline.RunAsync("assignments: every filter, page 2 of 25", (d, c) => Queries(c).GetAssignmentsAsync(EveryFilter, 2, 25), 0);
        await baseline.RunAsync("candidates: no filter", (d, c) => Queries(c).GetCandidatesAsync(NoFilter));
        await baseline.RunAsync("candidates: every filter", (d, c) => Queries(c).GetCandidatesAsync(EveryFilter));
        await baseline.RunAsync("skills", (d, c) => Queries(c).GetSkillsAsync());
        await baseline.RunAsync("active employee ids: none asked", (d, c) => Queries(c).GetActiveEmployeeIdsAsync([]));
        await baseline.RunAsync("active employee ids", (d, c) => Queries(c).GetActiveEmployeeIdsAsync([15, 16]));
        await baseline.RunAsync("employee", (d, c) => Queries(c).FindEmployeeAsync(15));

        baseline.Verify();
    }

    private static EmployeeSkillQueries Queries(AppDbContext context) => new(context);
}
