using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Inventory.Queries;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>
/// The employee reads of the Warehouse screen with the inputs <see cref="WarehouseQueriesDatabaseTests"/> does not try:
/// employees of every employee type, employees without one, and edge keys.
/// </summary>
[Collection(LocalDatabaseCollection.Name)]
public sealed class WarehouseQueriesExtraDatabaseTests
{
    [LocalDatabaseFact]
    public async Task Warehouse_employee_reads_return_the_recorded_rows()
    {
        await using var db = await LocalDatabase.OpenAsync();
        var queries = new WarehouseQueries(db.Context);
        var snapshot = new ResultSnapshot("WarehouseQueriesExtra");

        var perType = await db.QueryAsync<int>(
            "SELECT MIN([emp_id]) FROM [dbo].[emp_emp_type] GROUP BY [emp_type_cd] " +
            "UNION SELECT MAX([emp_id]) FROM [dbo].[emp_emp_type] GROUP BY [emp_type_cd] ORDER BY 1;");
        var withoutType = await db.QueryAsync<int>(
            "SELECT TOP (5) e.[emp_id] FROM [dbo].[employee] e WHERE NOT EXISTS (SELECT 1 FROM [dbo].[emp_emp_type] t WHERE t.[emp_id] = e.[emp_id]) ORDER BY e.[emp_id];");
        var inactive = await db.QueryAsync<int>(
            "SELECT TOP (5) e.[emp_id] FROM [dbo].[employee] e JOIN [dbo].[emp_emp_type] t ON t.[emp_id] = e.[emp_id] WHERE e.[active_ind] <> 'Y' ORDER BY e.[emp_id] DESC;");
        var noFirstName = await db.QueryAsync<int>(
            "SELECT TOP (5) e.[emp_id] FROM [dbo].[employee] e JOIN [dbo].[emp_emp_type] t ON t.[emp_id] = e.[emp_id] " +
            "WHERE e.[emp_first_name] IS NULL OR RTRIM(e.[emp_first_name]) = '' ORDER BY e.[emp_id];");
        Assert.NotEmpty(perType);
        Assert.NotEmpty(withoutType);

        foreach (var employeeId in perType.Concat(withoutType).Concat(inactive).Concat(noFirstName).Concat([0, int.MaxValue, int.MinValue]).Distinct().Order())
        {
            snapshot.Add($"employee {employeeId}", await queries.FindEmployeeAsync(employeeId));
        }

        var employees = await queries.GetEmployeesAsync();
        snapshot.Add("employees count", employees.Count);
        snapshot.Add("employees without a first name", employees.Where(e => noFirstName.Contains(e.EmpId)).ToList());
        snapshot.Add("inactive employees", employees.Where(e => inactive.Contains(e.EmpId)).ToList());

        snapshot.Verify();
    }
}
