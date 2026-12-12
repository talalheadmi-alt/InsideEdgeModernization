using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Employees.Queries;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>
/// Every read of the Employees screen against a local copy of the legacy database, compared with the rows the same reads
/// returned before a change (see <see cref="ResultSnapshot"/>). Inputs are picked from the data by plain lookups that do
/// not use the code under test. Reads only, inside a transaction that is rolled back.
/// </summary>
[Collection(LocalDatabaseCollection.Name)]
public sealed class EmployeeQueriesDatabaseTests
{
    private static readonly string[] SortKeys = [.. EmployeeListSort.Keys, "LASTNAME", "notAColumn"];

    [LocalDatabaseFact]
    public async Task Employee_reads_return_the_recorded_rows()
    {
        await using var db = await LocalDatabase.OpenAsync();
        var queries = new EmployeeQueries(db.Dapper, db.Context);
        var snapshot = new ResultSnapshot("EmployeeQueries");

        var employees = await db.QueryAsync<int>(
            "SELECT [emp_id] FROM (SELECT TOP (10) [emp_id] FROM [dbo].[employee] ORDER BY [emp_id]) f " +
            "UNION SELECT [emp_id] FROM (SELECT TOP (10) [emp_id] FROM [dbo].[employee] WHERE [active_ind] = 'Y' ORDER BY [emp_id] DESC) a " +
            "UNION SELECT [emp_id] FROM (SELECT TOP (8) [emp_id] FROM [dbo].[emp_chg] GROUP BY [emp_id] ORDER BY COUNT(*) DESC, [emp_id]) c " +
            "UNION SELECT [emp_id] FROM (SELECT TOP (8) [emp_id] FROM [dbo].[emp_emp_skill_set] GROUP BY [emp_id] ORDER BY COUNT(*) DESC, [emp_id]) s " +
            "UNION SELECT [emp_id] FROM (SELECT TOP (5) [emp_id] FROM [dbo].[employee] WHERE [truck_id] IS NOT NULL ORDER BY [emp_id]) t " +
            "UNION SELECT [emp_id] FROM (SELECT TOP (5) [emp_id] FROM [dbo].[employee] WHERE [reports_to] IS NOT NULL ORDER BY [emp_id] DESC) r " +
            "UNION SELECT [emp_id] FROM (SELECT TOP (5) e.[emp_id] FROM [dbo].[employee] e WHERE NOT EXISTS " +
            "(SELECT 1 FROM [dbo].[emp_emp_type] x WHERE x.[emp_id] = e.[emp_id]) ORDER BY e.[emp_id]) n " +
            "UNION SELECT [emp_id] FROM (SELECT TOP (5) [emp_id] FROM [dbo].[warehouse] WHERE [emp_id] IS NOT NULL GROUP BY [emp_id] " +
            "ORDER BY COUNT(*) DESC, [emp_id]) w " +
            "UNION SELECT [emp_id] FROM (SELECT TOP (5) [emp_id] FROM [dbo].[employee] WHERE [comm_payable_ind] = 'A' ORDER BY [emp_id]) p " +
            "UNION SELECT [emp_id] FROM (SELECT TOP (5) e.[emp_id] FROM [dbo].[employee] e WHERE e.[last_update_userid] IS NOT NULL AND NOT EXISTS " +
            "(SELECT 1 FROM [dbo].[employee] u WHERE u.[emp_id] = e.[last_update_userid]) ORDER BY e.[emp_id]) u " +
            "UNION SELECT [emp_id] FROM (SELECT TOP (5) [emp_id] FROM [dbo].[employee] WHERE [emp_employment_type_cd] IS NOT NULL ORDER BY [emp_id] DESC) m " +
            "ORDER BY [emp_id];");
        var historyWithUnknownUser = await db.QueryAsync<int>(
            "SELECT TOP (5) c.[emp_id] FROM [dbo].[emp_chg] c WHERE NOT EXISTS (SELECT 1 FROM [dbo].[employee] u WHERE u.[emp_id] = c.[last_update_userid]) " +
            "GROUP BY c.[emp_id] ORDER BY c.[emp_id];");
        var names = await db.QueryAsync<(string LastName, string FirstName)>(
            "SELECT TOP (8) RTRIM([emp_last_name]), RTRIM([emp_first_name]) FROM [dbo].[employee] " +
            "WHERE [emp_last_name] IS NOT NULL AND [emp_first_name] IS NOT NULL ORDER BY [emp_id] DESC;");
        var lanIds = await db.QueryAsync<(int EmployeeId, string LanId)>(
            "SELECT TOP (6) [emp_id], RTRIM([emp_lan_id]) FROM [dbo].[employee] WHERE [active_ind] = 'Y' AND RTRIM([emp_lan_id]) <> '' ORDER BY [emp_id] DESC;");
        var sharedLanIds = await db.QueryAsync<(int EmployeeId, string LanId)>(
            "SELECT e.[emp_id], RTRIM(e.[emp_lan_id]) FROM [dbo].[employee] e WHERE e.[active_ind] = 'Y' AND e.[emp_lan_id] IN " +
            "(SELECT [emp_lan_id] FROM [dbo].[employee] WHERE [active_ind] = 'Y' AND [emp_lan_id] IS NOT NULL GROUP BY [emp_lan_id] HAVING COUNT(*) > 1) " +
            "ORDER BY e.[emp_lan_id], e.[emp_id];");
        var inactiveLanId = (await db.QueryAsync<(int EmployeeId, string LanId)>(
            "SELECT TOP (1) e.[emp_id], RTRIM(e.[emp_lan_id]) FROM [dbo].[employee] e WHERE e.[active_ind] <> 'Y' AND RTRIM(e.[emp_lan_id]) <> '' " +
            "AND NOT EXISTS (SELECT 1 FROM [dbo].[employee] a WHERE a.[active_ind] = 'Y' AND a.[emp_lan_id] = e.[emp_lan_id]) ORDER BY e.[emp_id];")).Single();
        var lastNamePrefix = (await db.QueryAsync<string>(
            "SELECT TOP (1) LEFT(RTRIM([emp_last_name]), 2) FROM [dbo].[employee] WHERE [active_ind] = 'Y' ORDER BY [emp_id];")).Single();
        var firstNamePrefix = (await db.QueryAsync<string>(
            "SELECT TOP (1) LEFT(RTRIM([emp_first_name]), 1) FROM [dbo].[employee] WHERE [active_ind] = 'Y' ORDER BY [emp_id] DESC;")).Single();
        var lanIdPrefix = (await db.QueryAsync<string>(
            "SELECT TOP (1) LEFT(RTRIM([emp_lan_id]), 2) FROM [dbo].[employee] WHERE RTRIM([emp_lan_id]) <> '' ORDER BY [emp_id];")).Single();
        var quoteName = (await db.QueryAsync<string>(
            "SELECT TOP (1) LEFT(RTRIM([emp_last_name]), CHARINDEX('''', [emp_last_name])) FROM [dbo].[employee] " +
            "WHERE CHARINDEX('''', [emp_last_name]) > 0 ORDER BY [emp_id];")).SingleOrDefault() ?? "O'";
        var activeEmployee = (await db.QueryAsync<int>("SELECT TOP (1) [emp_id] FROM [dbo].[employee] WHERE [active_ind] = 'Y' ORDER BY [emp_id];")).Single();
        var inactiveEmployee = (await db.QueryAsync<int>("SELECT TOP (1) [emp_id] FROM [dbo].[employee] WHERE [active_ind] <> 'Y' ORDER BY [emp_id];")).Single();
        var activeWithoutType = (await db.QueryAsync<int>(
            "SELECT TOP (1) e.[emp_id] FROM [dbo].[employee] e WHERE e.[active_ind] = 'Y' AND NOT EXISTS " +
            "(SELECT 1 FROM [dbo].[emp_emp_type] x WHERE x.[emp_id] = e.[emp_id]) ORDER BY e.[emp_id];")).SingleOrDefault();
        var unknownEmployee = (await db.QueryAsync<int>("SELECT MAX([emp_id]) + 1000 FROM [dbo].[employee];")).Single();
        Assert.NotEmpty(employees);
        Assert.NotEmpty(names);
        Assert.NotEmpty(lanIds);

        // Search. Today a null name or LAN id prefix makes Dapper throw (a null DbString member), so every filter set runs
        // twice: without prefixes (the failure is recorded) and with last name, first name and LAN id prefixes from the data.
        var prefixes = await db.QueryAsync<(string LastName, string FirstName, string LanId)>(
            "SELECT TOP (3) LEFT([emp_last_name], 1), LEFT([emp_first_name], 1), LEFT([emp_lan_id], 1) FROM [dbo].[employee] " +
            "WHERE RTRIM([emp_lan_id]) <> '' GROUP BY LEFT([emp_last_name], 1), LEFT([emp_first_name], 1), LEFT([emp_lan_id], 1) " +
            "ORDER BY COUNT(*) DESC, LEFT([emp_last_name], 1), LEFT([emp_first_name], 1), LEFT([emp_lan_id], 1);");
        var quoteEmployee = (await db.QueryAsync<(string FirstName, string LanId)>(
            "SELECT TOP (1) LEFT([emp_first_name], 1), LEFT([emp_lan_id], 1) FROM [dbo].[employee] WHERE CHARINDEX('''', [emp_last_name]) > 0 " +
            "AND RTRIM([emp_lan_id]) <> '' ORDER BY [emp_id];")).SingleOrDefault();
        Assert.NotEmpty(prefixes);

        foreach (var (label, all) in new[]
        {
            ("list", new EmployeeListFilter(null, null, null, null, false)),
            ("list (all prefixes)", new EmployeeListFilter(null, prefixes[0].LastName, prefixes[0].FirstName, prefixes[0].LanId, false)),
        })
        {
            Task Search(string scenario, EmployeeListFilter filter, string? sortBy, bool descending, int page, int pageSize) =>
                snapshot.AddOutcomeAsync($"{label}: {scenario}", () => queries.SearchAsync(filter, sortBy, descending, page, pageSize));

            await Search("defaults", all, null, false, 1, 50);
            await Search("defaults descending (ignored without a key)", all, null, true, 1, 50);
            await Search("active only", all with { ActiveOnly = true }, null, false, 1, 50);
            await Search("page 2 of 5", all, null, false, 2, 5);
            await Search("page size 1", all, null, false, 1, 1);
            await Search("last page of 10", all, null, false, 3, 10);
            await Search("page past the end", all, null, false, 1000, 100);
            await Search("page 0", all, null, false, 0, 10);
            foreach (var key in SortKeys)
            {
                await Search($"by {key}", all, key, false, 1, 50);
                await Search($"by {key} descending", all, key, true, 1, 50);
                await Search($"by {key} page 2 of 5", all, key, false, 2, 5);
            }

            await Search("employee id", all with { EmployeeId = activeEmployee }, null, false, 1, 50);
            await Search("inactive employee id", all with { EmployeeId = inactiveEmployee }, null, false, 1, 50);
            await Search("inactive employee id active only", all with { EmployeeId = inactiveEmployee, ActiveOnly = true }, null, false, 1, 50);
            await Search("unknown employee id", all with { EmployeeId = unknownEmployee }, null, false, 1, 50);
            foreach (var employeeId in employees.Take(10))
            {
                await Search($"employee {employeeId}", all with { EmployeeId = employeeId }, null, false, 1, 50);
            }

            foreach (var text in new[] { lastNamePrefix, lastNamePrefix.ToLowerInvariant(), $"  {lastNamePrefix}  ", "   ", "", quoteName, "%", "_", "[", "\\", "a%b", "zzzzzz" }.Distinct(StringComparer.Ordinal))
            {
                await Search($"last name '{text}'", all with { LastName = text }, null, false, 1, 50);
            }

            foreach (var text in new[] { firstNamePrefix, $" {firstNamePrefix} ", "%", "_", "[" }.Distinct(StringComparer.Ordinal))
            {
                await Search($"first name '{text}'", all with { FirstName = text }, null, false, 1, 50);
            }

            foreach (var text in new[] { lanIdPrefix, lanIds[0].LanId, "%", "_", "zzzzzz" }.Distinct(StringComparer.Ordinal))
            {
                await Search($"LAN id '{text}'", all with { LanId = text }, null, false, 1, 50);
            }

            await Search("name prefix longer than the column", all with { LastName = new string('A', 40) }, null, false, 1, 50);
        }

        // Filters that narrow the prefix set to rows of the data: ids, longer prefixes and the wildcard character of a real LAN id.
        var (baseLast, baseFirst, baseLanId) = prefixes[0];
        var matching = await db.QueryAsync<(int EmployeeId, string LastName, string FirstName, string LanId)>(
            "SELECT TOP (6) [emp_id], LEFT(RTRIM([emp_last_name]), 3), LEFT(RTRIM([emp_first_name]), 2), LEFT(RTRIM([emp_lan_id]), 3) FROM [dbo].[employee] " +
            "WHERE LEFT([emp_last_name], 1) = @baseLast AND LEFT([emp_first_name], 1) = @baseFirst AND LEFT([emp_lan_id], 1) = @baseLanId ORDER BY [emp_id];",
            new { baseLast, baseFirst, baseLanId });
        foreach (var (employeeId, lastName, firstName, lanId) in matching)
        {
            var filter = new EmployeeListFilter(null, baseLast, baseFirst, baseLanId, false);
            await snapshot.AddOutcomeAsync($"list (matching): employee {employeeId}", () => queries.SearchAsync(filter with { EmployeeId = employeeId }, null, false, 1, 50));
            await snapshot.AddOutcomeAsync($"list (matching): employee {employeeId} active only", () => queries.SearchAsync(filter with { EmployeeId = employeeId, ActiveOnly = true }, null, false, 1, 50));
            await snapshot.AddOutcomeAsync($"list (matching): '{lastName}' '{firstName}' '{lanId}'", () => queries.SearchAsync(new(null, lastName, firstName, lanId, false), "lastName", true, 1, 50));
            await snapshot.AddOutcomeAsync($"list (matching): ' {lastName.ToLowerInvariant()} ' '{firstName.ToLowerInvariant()}' '{lanId.ToLowerInvariant()} '",
                () => queries.SearchAsync(new(null, $" {lastName.ToLowerInvariant()} ", firstName.ToLowerInvariant(), lanId.ToLowerInvariant() + " ", false), null, false, 1, 50));
        }

        var underscore = (await db.QueryAsync<(string LastName, string FirstName, string LanId)>(
            "SELECT TOP (1) LEFT([emp_last_name], 1), LEFT([emp_first_name], 1), LEFT([emp_lan_id], CHARINDEX('_', [emp_lan_id])) FROM [dbo].[employee] " +
            "WHERE CHARINDEX('_', [emp_lan_id]) > 1 ORDER BY [emp_id];")).SingleOrDefault();
        if (underscore.LanId is not null)
        {
            await snapshot.AddOutcomeAsync("list: LAN id prefix ending with an underscore", () => queries.SearchAsync(
                new(null, underscore.LastName, underscore.FirstName, underscore.LanId, false), null, false, 1, 50));
            await snapshot.AddOutcomeAsync("list: LAN id prefix with the underscore as a wildcard", () => queries.SearchAsync(
                new(null, "%", "%", underscore.LanId[..^1] + "%", false), null, false, 1, 50));
        }

        foreach (var (lastName, firstName, lanId) in prefixes.Skip(1))
        {
            await snapshot.AddOutcomeAsync($"list: prefixes '{lastName}' '{firstName}' '{lanId}' active by city descending", () => queries.SearchAsync(
                new EmployeeListFilter(null, lastName, firstName, lanId, true), "city", true, 1, 50));
        }

        await snapshot.AddOutcomeAsync($"list: prefixes '{quoteName}' with a quote", () => queries.SearchAsync(
            new EmployeeListFilter(null, quoteName, quoteEmployee.FirstName ?? "A", quoteEmployee.LanId ?? "A", false), null, false, 1, 50));

        // Form, history, skills and credit cards per employee.
        foreach (var employeeId in employees.Concat(historyWithUnknownUser).Distinct().Order())
        {
            snapshot.Add($"employee {employeeId}", await queries.FindAsync(employeeId));
            snapshot.Add($"history {employeeId}", await queries.GetHistoryAsync(employeeId));
            snapshot.Add($"skills {employeeId}", await queries.GetSkillsAsync(employeeId));
            snapshot.Add($"credit cards {employeeId}", await queries.GetCreditCardsAsync(employeeId));
        }

        foreach (var employeeId in new[] { unknownEmployee, 0, -1 })
        {
            snapshot.Add($"employee {employeeId} (unknown)", await queries.FindAsync(employeeId));
            snapshot.Add($"history {employeeId} (unknown)", await queries.GetHistoryAsync(employeeId));
            snapshot.Add($"skills {employeeId} (unknown)", await queries.GetSkillsAsync(employeeId));
            snapshot.Add($"credit cards {employeeId} (unknown)", await queries.GetCreditCardsAsync(employeeId));
        }

        // Guards of the save.
        foreach (var employeeId in employees.Take(5).Concat([unknownEmployee, 0, -1]))
        {
            snapshot.Add($"exists {employeeId}", await queries.ExistsAsync(employeeId));
        }

        foreach (var (lastName, firstName) in names.Distinct())
        {
            snapshot.Add($"name exists '{lastName}' '{firstName}'", await queries.NameExistsAsync(lastName, firstName));
            snapshot.Add($"name exists '{lastName}  ' ' {firstName}'", await queries.NameExistsAsync(lastName + "  ", " " + firstName));
            snapshot.Add($"name exists upper '{lastName}' '{firstName}'", await queries.NameExistsAsync(lastName.ToUpperInvariant(), firstName.ToUpperInvariant()));
        }

        snapshot.Add("name exists unknown", await queries.NameExistsAsync("Zzzzzz Unknown", "Nobody"));
        snapshot.Add("name exists empty", await queries.NameExistsAsync(string.Empty, string.Empty));
        snapshot.Add("name exists longer than the column", await queries.NameExistsAsync(names[0].LastName + new string(' ', 30) + "x", names[0].FirstName));

        foreach (var (employeeId, lanId) in lanIds.Concat(sharedLanIds).Distinct())
        {
            snapshot.Add($"LAN id conflict {employeeId} '{lanId}'", await queries.FindLanIdConflictAsync(employeeId, lanId));
        }

        foreach (var lanId in lanIds.Concat(sharedLanIds).Select(l => l.LanId).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            snapshot.Add($"LAN id conflict other '{lanId}'", await queries.FindLanIdConflictAsync(0, lanId));
            snapshot.Add($"LAN id conflict other '{lanId} ' lower", await queries.FindLanIdConflictAsync(0, lanId.ToLowerInvariant() + " "));
        }

        snapshot.Add("LAN id conflict inactive holder", await queries.FindLanIdConflictAsync(0, inactiveLanId.LanId));
        snapshot.Add("LAN id conflict unknown", await queries.FindLanIdConflictAsync(0, "zz-no-such-lan-id"));
        snapshot.Add("LAN id conflict empty", await queries.FindLanIdConflictAsync(0, string.Empty));
        snapshot.Add("LAN id conflict LIKE characters", await queries.FindLanIdConflictAsync(0, "%"));

        // Lookups.
        snapshot.Add("employee types", await queries.GetEmployeeTypesAsync());
        snapshot.Add("employment types", await queries.GetEmploymentTypesAsync());
        snapshot.Add("titles", await queries.GetTitlesAsync());
        snapshot.Add("departments", await queries.GetDepartmentsAsync());
        snapshot.Add("offices", await queries.GetOfficesAsync());
        snapshot.Add("GPS sources", await queries.GetGpsSourcesAsync());
        snapshot.Add("reason codes", await queries.GetReasonCodesAsync());
        snapshot.Add("credit card types", await queries.GetCreditCardTypesAsync());

        // Reports-to search. Today it throws unless both name prefixes are given (see the list), so the cases run both ways.
        async Task<(string LastName, string FirstName)> NamePrefixesAsync(int employeeId) =>
            (await db.QueryAsync<(string, string)>(
                "SELECT LEFT(RTRIM([emp_last_name]), 3), LEFT(RTRIM([emp_first_name]), 1) FROM [dbo].[employee] WHERE [emp_id] = @employeeId;",
                new { employeeId })).SingleOrDefault();
        var activeNames = await NamePrefixesAsync(activeEmployee);
        var inactiveNames = await NamePrefixesAsync(inactiveEmployee);
        var withoutTypeNames = await NamePrefixesAsync(activeWithoutType);
        var commonNames = (await db.QueryAsync<(string, string)>(
            "SELECT TOP (1) LEFT([emp_last_name], 1), LEFT([emp_first_name], 1) FROM [dbo].[employee] WHERE [active_ind] = 'Y' " +
            "GROUP BY LEFT([emp_last_name], 1), LEFT([emp_first_name], 1) ORDER BY COUNT(*) DESC, LEFT([emp_last_name], 1), LEFT([emp_first_name], 1);")).Single();

        foreach (var (employeeId, last, first, take) in new (int?, string?, string?, int)[]
        {
            (null, null, null, 20), (null, null, null, 0), (null, null, null, 1000),
            (activeEmployee, null, null, 20), (inactiveEmployee, null, null, 20), (unknownEmployee, null, null, 20),
            (null, lastNamePrefix, null, 50), (null, null, firstNamePrefix, 50), (null, "  ", "", 20),
            (null, commonNames.Item1, commonNames.Item2, 20), (null, commonNames.Item1, commonNames.Item2, 0),
            (null, commonNames.Item1, commonNames.Item2, -5), (null, commonNames.Item1, commonNames.Item2, 1),
            (null, commonNames.Item1, commonNames.Item2, 200), (null, commonNames.Item1, commonNames.Item2, 1000),
            (null, commonNames.Item1.ToLowerInvariant(), $" {commonNames.Item2} ", 50),
            (activeEmployee, activeNames.LastName, activeNames.FirstName, 20), (inactiveEmployee, inactiveNames.LastName, inactiveNames.FirstName, 20),
            (null, inactiveNames.LastName, inactiveNames.FirstName, 20),
            (activeWithoutType, withoutTypeNames.LastName, withoutTypeNames.FirstName, 20), (null, withoutTypeNames.LastName, withoutTypeNames.FirstName, 20),
            (unknownEmployee, commonNames.Item1, commonNames.Item2, 20), (activeEmployee, "zzzz", activeNames.FirstName, 20),
            (null, quoteName, "%", 20), (null, quoteName, quoteEmployee.FirstName ?? "A", 20), (null, "%", "%", 20), (null, "_", "_", 20),
            (null, "[", commonNames.Item2, 20), (null, new string('A', 40), "A", 20),
        })
        {
            await snapshot.AddOutcomeAsync($"reports to {employeeId} '{last}' '{first}' take {take}", () => queries.SearchReportsToAsync(employeeId, last, first, take));
        }

        snapshot.Verify();
    }
}
