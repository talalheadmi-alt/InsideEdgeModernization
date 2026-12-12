using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Employees.Queries;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>Every read of the Employee Phone Numbers screen against a local copy of the legacy database (see <see cref="ResultSnapshot"/>).</summary>
[Collection(LocalDatabaseCollection.Name)]
public sealed class EmployeePhoneQueriesDatabaseTests
{
    [LocalDatabaseFact]
    public async Task Employee_phone_reads_return_the_recorded_rows()
    {
        await using var db = await LocalDatabase.OpenAsync();
        var queries = new EmployeePhoneQueries(db.Context);
        var snapshot = new ResultSnapshot("EmployeePhoneQueries");

        var employees = await db.QueryAsync<int>(
            "SELECT [emp_id] FROM (SELECT TOP (8) [emp_id] FROM [dbo].[emp_phone_num] GROUP BY [emp_id] ORDER BY COUNT(*) DESC, [emp_id]) p " +
            "UNION SELECT [emp_id] FROM (SELECT TOP (4) [emp_id] FROM [dbo].[employee] ORDER BY [emp_id]) f ORDER BY 1;");
        var phones = await db.QueryAsync<int>("SELECT TOP (8) [emp_phone_num_id] FROM [dbo].[emp_phone_num] ORDER BY [emp_phone_num_id] DESC;");
        var types = await db.QueryAsync<string>("SELECT RTRIM([emp_type_cd]) FROM [dbo].[emp_type] ORDER BY [emp_type_cd];");
        var regions = await db.QueryAsync<int>("SELECT TOP (3) CAST([zone] AS int) FROM [dbo].[employee] WHERE [zone] IS NOT NULL GROUP BY [zone] ORDER BY COUNT(*) DESC, [zone];");
        var phoneTypes = await db.QueryAsync<string>("SELECT RTRIM([emp_phone_type_cd]) FROM [dbo].[emp_phone_type] ORDER BY 1;");
        Assert.NotEmpty(employees);
        Assert.NotEmpty(phones);

        var none = new EmployeePhoneEmployeeFilter(null, null, null, false);
        snapshot.Add("employees", await queries.GetEmployeesAsync(none, 1, 50));
        snapshot.Add("employees page 5 of 30", await queries.GetEmployeesAsync(none, 5, 30));
        snapshot.Add("active employees", await queries.GetEmployeesAsync(none with { ActiveOnly = true }, 1, 50));
        foreach (var type in types.Take(8))
        {
            snapshot.Add($"employees of type {type}", await queries.GetEmployeesAsync(none with { EmployeeTypeCode = type }, 1, 40));
        }

        foreach (var region in regions)
        {
            snapshot.Add($"active employees of region {region}", await queries.GetEmployeesAsync(none with { Region = region, ActiveOnly = true }, 1, 40));
        }

        foreach (var employeeId in employees.Append(-1))
        {
            snapshot.Add($"employee {employeeId} in the list", await queries.GetEmployeesAsync(none with { EmployeeId = employeeId }, 1, 50));
            snapshot.Add($"employee {employeeId}", await queries.FindEmployeeAsync(employeeId));
            snapshot.Add($"phones of {employeeId}", await queries.GetPhonesAsync(employeeId));
            foreach (var phoneType in phoneTypes)
            {
                snapshot.Add($"{employeeId} has a {phoneType} phone", await queries.HasPhoneOfTypeAsync(employeeId, phoneType, null));
                snapshot.Add($"{employeeId} has another {phoneType} phone", await queries.HasPhoneOfTypeAsync(employeeId, phoneType, phones[0]));
            }
        }

        foreach (var phoneId in phones.Append(-1))
        {
            snapshot.Add($"phone {phoneId}", await queries.FindPhoneAsync(phoneId));
        }

        snapshot.Add("phone types", await queries.GetPhoneTypesAsync());
        snapshot.Add("carriers", await queries.GetCarriersAsync());

        snapshot.Verify();
    }
}
