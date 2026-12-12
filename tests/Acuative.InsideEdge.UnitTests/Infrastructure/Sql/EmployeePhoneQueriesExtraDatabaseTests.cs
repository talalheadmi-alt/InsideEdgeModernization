using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Employees.Queries;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>
/// The employee list and employee reads of the Employee Phone Numbers screen beyond <see cref="EmployeePhoneQueriesDatabaseTests"/>:
/// paging edges, filter combinations, employees without a country or an employee type, several employee types and a
/// blank phone mask (the last two seeded inside the rolled-back transaction).
/// </summary>
[Collection(LocalDatabaseCollection.Name)]
public sealed class EmployeePhoneQueriesExtraDatabaseTests
{
    private static readonly EmployeePhoneEmployeeFilter None = new(null, null, null, false);

    [LocalDatabaseFact]
    public async Task Employee_list_edges_return_the_recorded_rows()
    {
        await using var db = await LocalDatabase.OpenAsync();
        var queries = new EmployeePhoneQueries(db.Context);
        var snapshot = new ResultSnapshot("EmployeePhoneQueriesExtra");

        var total = (await queries.GetEmployeesAsync(None, 1, 1)).TotalCount;
        foreach (var (page, pageSize) in new[] { (1, 1), (2, 1), (1, 7), (3, 7), ((total + 49) / 50, 50), ((total + 49) / 50 + 1, 50), (1000, 50), (1, 5000) })
        {
            await snapshot.AddOutcomeAsync($"employees page {page} of {pageSize}", () => queries.GetEmployeesAsync(None, page, pageSize));
        }

        await snapshot.AddOutcomeAsync("employees page 0", () => queries.GetEmployeesAsync(None, 0, 50));
        await snapshot.AddOutcomeAsync("employees page size 0", () => queries.GetEmployeesAsync(None, 1, 0));
        await snapshot.AddOutcomeAsync("active employees last page", () => queries.GetEmployeesAsync(None with { ActiveOnly = true }, 10, 100));

        var types = await db.QueryAsync<string>("SELECT RTRIM([emp_type_cd]) FROM [dbo].[emp_type] ORDER BY [emp_type_cd];");
        foreach (var type in types.Skip(8))
        {
            snapshot.Add($"employees of type {type}", await queries.GetEmployeesAsync(None with { EmployeeTypeCode = type }, 1, 20));
            snapshot.Add($"active employees of type {type}", await queries.GetEmployeesAsync(None with { EmployeeTypeCode = type, ActiveOnly = true }, 1, 20));
        }

        var commonType = (await db.QueryAsync<string>(
            "SELECT TOP (1) RTRIM([emp_type_cd]) FROM [dbo].[emp_emp_type] GROUP BY [emp_type_cd] ORDER BY COUNT(*) DESC, [emp_type_cd];"))[0];
        foreach (var type in new[] { commonType.ToLowerInvariant(), commonType + " ", commonType + "XYZ", "ZZZZ", string.Empty, " " })
        {
            await snapshot.AddOutcomeAsync($"employees of type '{type}'", () => queries.GetEmployeesAsync(None with { EmployeeTypeCode = type }, 1, 20));
        }

        var regions = await db.QueryAsync<int>(
            "SELECT CAST([zone] AS int) FROM [dbo].[employee] WHERE [zone] IS NOT NULL GROUP BY [zone] ORDER BY COUNT(*) DESC, [zone];");
        foreach (var region in regions.Take(4).Append(-1))
        {
            snapshot.Add($"employees of region {region}", await queries.GetEmployeesAsync(None with { Region = region }, 1, 30));
            snapshot.Add($"employees of region {region} and type {commonType}", await queries.GetEmployeesAsync(None with { Region = region, EmployeeTypeCode = commonType }, 1, 30));
            snapshot.Add($"active employees of region {region} and type {commonType}", await queries.GetEmployeesAsync(new(null, commonType, region, true), 2, 10));
        }

        var typed = await db.QueryAsync<(int EmployeeId, string TypeCode)>(
            "SELECT TOP (3) t.[emp_id], RTRIM(t.[emp_type_cd]) FROM [dbo].[emp_emp_type] t JOIN [dbo].[employee] e ON e.[emp_id] = t.[emp_id] " +
            "JOIN [dbo].[country] c ON c.[country] = e.[emp_country] ORDER BY t.[emp_id] DESC, t.[emp_type_cd];");
        foreach (var (employeeId, typeCode) in typed)
        {
            snapshot.Add($"employee {employeeId} with its type", await queries.GetEmployeesAsync(None with { EmployeeId = employeeId, EmployeeTypeCode = typeCode }, 1, 10));
            snapshot.Add($"employee {employeeId} with another type", await queries.GetEmployeesAsync(None with { EmployeeId = employeeId, EmployeeTypeCode = "ZZZZ" }, 1, 10));
            snapshot.Add($"employee {employeeId} active only", await queries.GetEmployeesAsync(None with { EmployeeId = employeeId, ActiveOnly = true }, 1, 10));
        }

        var special = await db.QueryAsync<int>(
            "SELECT [emp_id] FROM (SELECT TOP (3) e.[emp_id] FROM [dbo].[employee] e WHERE NOT EXISTS (SELECT 1 FROM [dbo].[country] c WHERE c.[country] = e.[emp_country]) ORDER BY e.[emp_id]) a " +
            "UNION SELECT [emp_id] FROM (SELECT TOP (3) e.[emp_id] FROM [dbo].[employee] e WHERE NOT EXISTS (SELECT 1 FROM [dbo].[emp_emp_type] t WHERE t.[emp_id] = e.[emp_id]) ORDER BY e.[emp_id] DESC) b " +
            "UNION SELECT [emp_id] FROM (SELECT TOP (3) e.[emp_id] FROM [dbo].[employee] e WHERE e.[active_ind] <> 'Y' ORDER BY e.[emp_id] DESC) c " +
            "UNION SELECT [emp_id] FROM (SELECT TOP (2) e.[emp_id] FROM [dbo].[employee] e WHERE e.[zone] IS NULL ORDER BY e.[emp_id]) d " +
            "UNION SELECT [emp_id] FROM (SELECT TOP (2) e.[emp_id] FROM [dbo].[employee] e JOIN [dbo].[country] c ON c.[country] = e.[emp_country] WHERE c.[us_territory_ind] = 'N' ORDER BY e.[emp_id] DESC) f ORDER BY 1;");
        foreach (var employeeId in special.Append(0).Append(int.MaxValue))
        {
            snapshot.Add($"special employee {employeeId} in the list", await queries.GetEmployeesAsync(None with { EmployeeId = employeeId }, 1, 10));
            snapshot.Add($"special employee {employeeId}", await queries.FindEmployeeAsync(employeeId));
        }

        snapshot.Verify();
    }

    [LocalDatabaseFact]
    public async Task Seeded_types_and_blank_mask_return_the_recorded_rows()
    {
        await using var db = await LocalDatabase.OpenAsync();
        var queries = new EmployeePhoneQueries(db.Context);
        var snapshot = new ResultSnapshot("EmployeePhoneQueriesExtra.Seeded");

        // An employee of the least used country (with employees of a type), with exactly one employee type.
        var employee = (await db.QueryAsync<(int EmployeeId, string Country, string TypeCode, int UserId)>(
            "SELECT TOP (1) e.[emp_id], e.[emp_country], t.[emp_type_cd], t.[last_update_userid] FROM [dbo].[employee] e " +
            "JOIN [dbo].[emp_emp_type] t ON t.[emp_id] = e.[emp_id] JOIN [dbo].[country] c ON c.[country] = e.[emp_country] " +
            "WHERE (SELECT COUNT(*) FROM [dbo].[emp_emp_type] x WHERE x.[emp_id] = e.[emp_id]) = 1 " +
            "ORDER BY (SELECT COUNT(*) FROM [dbo].[employee] y WHERE y.[emp_country] = e.[emp_country]), e.[emp_country], e.[emp_id];"))[0];
        var added = await db.QueryAsync<string>(
            "SELECT [emp_type_cd] FROM (SELECT TOP (1) [emp_type_cd], [emp_type_desc] FROM [dbo].[emp_type] WHERE [emp_type_cd] <> @code ORDER BY [emp_type_desc]) a " +
            "UNION SELECT [emp_type_cd] FROM (SELECT TOP (1) [emp_type_cd] FROM [dbo].[emp_type] WHERE [emp_type_cd] <> @code ORDER BY [emp_type_desc] DESC) b;",
            new { code = employee.TypeCode });

        var filter = None with { EmployeeId = employee.EmployeeId };
        snapshot.Add("before", await queries.GetEmployeesAsync(filter, 1, 10));

        foreach (var code in added)
        {
            await db.Dapper.ExecuteAsync(
                "INSERT INTO [dbo].[emp_emp_type] ([emp_type_cd], [emp_id], [last_update_userid], [last_update_dt]) VALUES (@code, @id, @user, '2001-01-01');",
                new { code, id = employee.EmployeeId, user = employee.UserId });
        }

        snapshot.Add("three types in the list", await queries.GetEmployeesAsync(filter, 1, 10));
        snapshot.Add("three types", await queries.FindEmployeeAsync(employee.EmployeeId));
        foreach (var code in added)
        {
            snapshot.Add($"by added type {code.TrimEnd()}", await queries.GetEmployeesAsync(filter with { EmployeeTypeCode = code.TrimEnd() }, 1, 10));
        }

        await db.Dapper.ExecuteAsync(
            "UPDATE [dbo].[country] SET [phone_mask] = '   ', [us_territory_ind] = ' ' WHERE [country] = @country;", new { country = employee.Country });
        snapshot.Add("blank mask in the list", await queries.GetEmployeesAsync(filter, 1, 10));
        snapshot.Add("blank mask", await queries.FindEmployeeAsync(employee.EmployeeId));

        await db.Dapper.ExecuteAsync(
            "UPDATE [dbo].[country] SET [phone_mask] = NULL, [us_territory_ind] = NULL WHERE [country] = @country;", new { country = employee.Country });
        snapshot.Add("null mask", await queries.FindEmployeeAsync(employee.EmployeeId));

        snapshot.Verify();
    }
}
