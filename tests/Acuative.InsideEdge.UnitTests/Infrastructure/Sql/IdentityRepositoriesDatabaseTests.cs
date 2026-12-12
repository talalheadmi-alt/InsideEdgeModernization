using Acuative.InsideEdge.Application.Identity.Models;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.Infrastructure.Persistence.Repositories;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>
/// The login reads and writes (permissions, accounts, login activity) against the local copy. Each LINQ read is
/// compared with the same rule written as plain SQL over the legacy tables; writes run in a rolled-back transaction.
/// </summary>
[Collection(LocalDatabaseCollection.Name)]
public sealed class IdentityRepositoriesDatabaseTests
{
    private const string MostPermissionsEmployee = """
        SELECT TOP 1 re.emp_id
        FROM dbo.role_emp re
            JOIN dbo.role_oper_perm p ON p.role_id = re.role_id
            JOIN dbo.employee e ON e.emp_id = re.emp_id AND e.active_ind = 'Y'
        WHERE p.permission_ind IN ('U', 'V')
        GROUP BY re.emp_id
        ORDER BY COUNT(*) DESC, re.emp_id;
        """;

    private const string LegacyMenuLevels = """
        SELECT m.menu_id AS MenuId,
               MIN(CASE p.permission_ind WHEN 'U' THEN 0 WHEN 'V' THEN 1 ELSE 2 END) AS Rank
        FROM dbo.role_emp re
            JOIN dbo.role_oper_perm p ON p.role_id = re.role_id
            JOIN dbo.operation o ON o.oper_id = p.oper_id
            JOIN dbo.menu m ON m.menu_id = o.menu_id
        WHERE re.emp_id = @employeeId AND m.menu_name = o.oper_name AND m.active_ind = 'Y' AND m.display_ind = 'Y'
        GROUP BY m.menu_id;
        """;

    private const string LegacyOperationLevels = """
        SELECT o.oper_id AS OperationId,
               MIN(CASE p.permission_ind WHEN 'U' THEN 0 WHEN 'V' THEN 1 ELSE 2 END) AS Rank
        FROM dbo.role_emp re
            JOIN dbo.role_oper_perm p ON p.role_id = re.role_id
            JOIN dbo.operation o ON o.oper_id = p.oper_id
            JOIN dbo.menu m ON m.menu_id = o.menu_id
        WHERE re.emp_id = @employeeId
        GROUP BY o.oper_id;
        """;

    [LocalDatabaseFact]
    public async Task Menu_and_operation_levels_match_the_legacy_role_tables()
    {
        await using var db = await LocalDatabase.OpenAsync();
        var employeeId = (await db.QueryAsync<int>(MostPermissionsEmployee)).Single();
        var repository = new PermissionRepository(db.Context);

        var menus = await repository.GetMenuPermissionsAsync(employeeId);
        var operations = await repository.GetOperationPermissionsAsync(employeeId);

        var expectedMenus = (await db.QueryAsync<LevelRow>(LegacyMenuLevels, new { employeeId })).ToDictionary(r => r.MenuId, r => Level(r.Rank));
        var expectedOperations = (await db.QueryAsync<LevelRow>(LegacyOperationLevels, new { employeeId })).ToDictionary(r => r.OperationId, r => Level(r.Rank));
        Assert.NotEmpty(menus);
        Assert.Equal(expectedMenus.OrderBy(p => p.Key), menus.ToDictionary(m => m.MenuId, m => m.Level).OrderBy(p => p.Key));
        Assert.Equal(expectedOperations.OrderBy(p => p.Key), operations.ToDictionary(o => o.OperationId, o => o.Level).OrderBy(p => p.Key));
        Assert.Equal(menus.OrderBy(m => m.DisplayName, StringComparer.Ordinal).ThenBy(m => m.MenuId).Select(m => m.MenuId), menus.Select(m => m.MenuId));
        Assert.All(menus, m => Assert.Equal(m.MenuName, m.MenuName.Trim()));
    }

    [LocalDatabaseFact]
    public async Task An_employee_without_roles_has_no_permissions()
    {
        await using var db = await LocalDatabase.OpenAsync();
        var repository = new PermissionRepository(db.Context);

        Assert.Empty(await repository.GetMenuPermissionsAsync(-1));
        Assert.Empty(await repository.GetOperationPermissionsAsync(-1));
    }

    [LocalDatabaseFact]
    public async Task Accounts_are_found_only_when_active_by_id_or_lan_id()
    {
        await using var db = await LocalDatabase.OpenAsync();
        var repository = Accounts(db);
        var active = (await db.ReadRowsAsync(
            "SELECT TOP 1 emp_id, RTRIM(emp_lan_id) AS lan_id, emp_first_name AS first_name, emp_last_name AS last_name FROM dbo.employee " +
            "WHERE active_ind = 'Y' AND LEN(RTRIM(ISNULL(emp_lan_id, ''))) > 0 ORDER BY emp_id DESC;")).Single();
        var inactiveId = (await db.QueryAsync<int>("SELECT TOP 1 emp_id FROM dbo.employee WHERE active_ind <> 'Y' ORDER BY emp_id DESC;")).Single();
        var employeeId = (int)active["emp_id"]!;
        var lanId = (string)active["lan_id"]!;

        var byId = await repository.FindActiveByIdAsync(employeeId);
        var byLan = await repository.FindActiveByLanIdAsync(" " + lanId + " ");

        Assert.Equal(employeeId, byId!.EmployeeId);
        Assert.Equal(lanId, byId.LanId);
        Assert.Equal(byId, byLan);
        Assert.Equal($"{Capitalized(active["last_name"])}, {Capitalized(active["first_name"])}", byId.FullName);
        Assert.Null(await repository.FindActiveByIdAsync(inactiveId));
        Assert.Null(await repository.FindActiveByLanIdAsync("no-such-lan-id-" + Guid.NewGuid().ToString("N")[..8]));
        await Assert.ThrowsAsync<ArgumentException>(() => repository.FindActiveByLanIdAsync(" "));
    }

    [LocalDatabaseFact]
    public async Task Credentials_come_from_the_legacy_password_procedure()
    {
        await using var db = await LocalDatabase.OpenAsync();
        var repository = Accounts(db);
        var employeeId = (await db.QueryAsync<int>(
            "SELECT TOP 1 emp_id FROM dbo.employee WHERE active_ind = 'Y' AND web_pw IS NOT NULL ORDER BY emp_id DESC;")).Single();

        var credentials = await repository.GetCredentialsAsync(employeeId);

        Assert.Equal(employeeId, credentials!.EmployeeId);
        Assert.False(string.IsNullOrWhiteSpace(credentials.WebPassword));
        Assert.Null(await repository.GetCredentialsAsync(-1));
        var databaseNow = await repository.GetDatabaseTimeAsync();
        Assert.InRange(databaseNow, DateTime.Now.AddMinutes(-5), DateTime.Now.AddMinutes(5));
    }

    [LocalDatabaseFact]
    public async Task Failed_logins_count_until_the_next_successful_login_and_the_previous_login_is_the_second_newest()
    {
        await using var db = await LocalDatabase.OpenAsync();
        var repository = Accounts(db);
        var employeeId = (await db.QueryAsync<int>("SELECT TOP 1 emp_id FROM dbo.employee WHERE active_ind = 'Y' ORDER BY emp_id DESC;")).Single();
        var window = TimeSpan.FromMinutes(15);

        await repository.AddLoginActivityAsync(LoginActivity.LoginSucceeded(employeeId, "10.0.0.1"));
        await Task.Delay(20);
        var before = await repository.CountRecentFailedLoginsAsync(employeeId, window);
        await repository.AddLoginActivityAsync(LoginActivity.LoginFailed(employeeId, "10.0.0.2"));
        await repository.AddLoginActivityAsync(LoginActivity.LoginFailed(employeeId, new string('9', 80)));
        var afterFailures = await repository.CountRecentFailedLoginsAsync(employeeId, window);
        await Task.Delay(20);
        await repository.AddLoginActivityAsync(LoginActivity.LoginSucceeded(employeeId, "10.0.0.3"));
        var afterSuccess = await repository.CountRecentFailedLoginsAsync(employeeId, window);
        var previous = await repository.GetPreviousLoginAsync(employeeId);

        Assert.Equal(0, before);
        Assert.Equal(2, afterFailures);
        Assert.Equal(0, afterSuccess);
        Assert.Equal("10.0.0.1", previous!.IpAddress);
        var storedIp = (await db.QueryAsync<string>(
            $"SELECT TOP 1 ip_address FROM dbo.emp_login_activity WHERE emp_id = {employeeId} AND successful_login = 'N' ORDER BY last_login_dt DESC, activity_id DESC;")).Single();
        Assert.Equal(50, storedIp.TrimEnd().Length);
    }

    [LocalDatabaseFact]
    public async Task An_invalid_password_lifetime_never_reaches_the_procedure()
    {
        await using var db = await LocalDatabase.OpenAsync();

        await Assert.ThrowsAsync<ArgumentException>(() => Accounts(db).UpdatePasswordAsync(
            LegacyPasswordUpdate.Change, 1, "x", new() { DatePart = "dd; DROP TABLE x", Value = 1 }));
    }

    private static EmployeeAccountRepository Accounts(LocalDatabase db) => new(db.Context, db.Dapper, TimeProvider.System);

    private static PermissionLevel Level(int rank) => rank switch
    {
        0 => PermissionLevel.Update,
        1 => PermissionLevel.View,
        _ => PermissionLevel.None,
    };

    private static string Capitalized(object? name)
    {
        var value = ((string?)name)?.Trim() ?? string.Empty;
        return value.Length == 0 ? value : char.ToUpperInvariant(value[0]) + value[1..].ToLowerInvariant();
    }

    private sealed class LevelRow
    {
        public int MenuId { get; set; }

        public int OperationId { get; set; }

        public int Rank { get; set; }
    }
}
