using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Employees.Queries;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>Every read of the employee search and combos against a local copy of the legacy database (see <see cref="ResultSnapshot"/>).</summary>
[Collection(LocalDatabaseCollection.Name)]
public sealed class EmployeeSearchQueriesDatabaseTests
{
    [LocalDatabaseFact]
    public async Task Employee_search_reads_return_the_recorded_rows()
    {
        await using var db = await LocalDatabase.OpenAsync();
        var queries = new EmployeeSearchQueries(db.Context);
        var snapshot = new ResultSnapshot("EmployeeSearchQueries");

        foreach (var prefix in new[] { string.Empty, "A", "S", "MC", "SMITH", "O'", "%", "_", "[", "ZZZZ", "s" })
        {
            snapshot.Add($"search '{prefix}'", await queries.SearchByLastNameAsync(prefix));
        }

        snapshot.Add("employee types", await queries.GetEmployeeTypesAsync());
        snapshot.Add("regions", await queries.GetRegionsAsync());
        snapshot.Add("dispatch zones", await queries.GetDispatchZonesAsync());

        snapshot.Verify();
    }
}
