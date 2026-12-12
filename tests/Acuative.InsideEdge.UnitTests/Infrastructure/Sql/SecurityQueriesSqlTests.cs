using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Security.Contracts;
using Acuative.InsideEdge.Infrastructure.Persistence;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Security.Queries;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>
/// Every command of the Maintain > System > Security screens (SecurityQueries), checked against
/// Baselines/SecurityQueries.sql.txt. The inserts that go through SaveChanges (role, role permissions, role member) are
/// covered by SecurityQueriesWriteDatabaseTests.
/// </summary>
public sealed class SecurityQueriesSqlTests
{
    private static readonly byte[] Version = [0, 0, 0, 0, 0, 0, 7, 209];

    [Fact]
    public async Task Security_sql_matches_its_baseline()
    {
        var baseline = new SqlBaseline("SecurityQueries");
        var role = new RoleValues("ADMIN", "Administrators", "Comment", "Y");
        var menu = new MenuValues("frmClient", "Clients", "Client", 3, "Y", "Y");
        var operation = new OperationValues(3, "btnSave", "Y");

        await baseline.RunAsync("roles", (d, c) => Queries(d, c).GetRolesAsync());
        await baseline.RunAsync("role page", (d, c) => Queries(d, c).GetRolePageAsync(null, 2, 25), 30);
        await baseline.RunAsync("role page: search", (d, c) => Queries(d, c).GetRolePageAsync("ADM", 1, 50), 1);
        await baseline.RunAsync("role page: id search past smallint", (d, c) => Queries(d, c).GetRolePageAsync("99999", 1, 50), 0);
        await baseline.RunAsync("role", (d, c) => Queries(d, c).FindRoleAsync(4));
        await baseline.RunAsync("role: id outside smallint", (d, c) => Queries(d, c).FindRoleAsync(99999));
        await baseline.RunAsync("role name exists", (d, c) => Queries(d, c).RoleNameExistsAsync("ADMIN", null), false);
        await baseline.RunAsync("role name exists: one excluded", (d, c) => Queries(d, c).RoleNameExistsAsync("ADMIN", 4), false);
        await baseline.RunAsync("role name exists: name past 50 characters", (d, c) => Queries(d, c).RoleNameExistsAsync(new string('A', 55), null), false);
        await baseline.RunAsync("role options", (d, c) => Queries(d, c).GetRoleOptionsAsync());
        await baseline.RunAsync("update role", (d, c) => Queries(d, c).UpdateRoleAsync(4, role, Version, 99), 1);
        await baseline.RunAsync("delete role", (d, c) => Queries(d, c).DeleteRoleAsync(4), 3, 1, 1);

        await baseline.RunAsync("menus", (d, c) => Queries(d, c).GetMenusAsync());
        await baseline.RunAsync("menu page", (d, c) => Queries(d, c).GetMenuPageAsync(null, 2, 25), 30);
        await baseline.RunAsync("menu page: search", (d, c) => Queries(d, c).GetMenuPageAsync("12", 1, 50), 1);
        await baseline.RunAsync("menu", (d, c) => Queries(d, c).FindMenuAsync(12));
        await baseline.RunAsync("menu options", (d, c) => Queries(d, c).GetMenuOptionsAsync());
        await baseline.RunAsync("menu name exists", (d, c) => Queries(d, c).MenuNameExistsAsync("frmClient", null), false);
        await baseline.RunAsync("menu name exists: one excluded", (d, c) => Queries(d, c).MenuNameExistsAsync("frmClient", 12), false);
        await baseline.RunAsync("insert menu", (d, c) => Queries(d, c).InsertMenuAsync(menu, 99), 1, 40);
        await baseline.RunAsync("update menu", (d, c) => Queries(d, c).UpdateMenuAsync(12, menu, Version, 99), 1, 1);
        await baseline.RunAsync("delete menu", (d, c) => Queries(d, c).DeleteMenuAsync(12, 99), 1);

        await baseline.RunAsync("operations", (d, c) => Queries(d, c).GetOperationsAsync());
        await baseline.RunAsync("operation page", (d, c) => Queries(d, c).GetOperationPageAsync(null, false, 2, 25), 30);
        await baseline.RunAsync("operation page: search with menu operations", (d, c) => Queries(d, c).GetOperationPageAsync("btn", true, 1, 50), 1);
        await baseline.RunAsync("operation", (d, c) => Queries(d, c).FindOperationAsync(15));
        await baseline.RunAsync("operation name exists", (d, c) => Queries(d, c).OperationNameExistsAsync("btnSave", null), false);
        await baseline.RunAsync("operation name exists: one excluded", (d, c) => Queries(d, c).OperationNameExistsAsync("btnSave", 15), false);
        await baseline.RunAsync("insert operation", (d, c) => Queries(d, c).InsertOperationAsync(operation, 99), 1, 400);
        await baseline.RunAsync("update operation", (d, c) => Queries(d, c).UpdateOperationAsync(15, operation, Version, 99), 1, 1);
        await baseline.RunAsync("delete operation", (d, c) => Queries(d, c).DeleteOperationAsync(15, 99), 1);

        await baseline.RunAsync("role permissions", (d, c) => Queries(d, c).GetRolePermissionsAsync(4));
        await baseline.RunAsync("update permission", (d, c) => Queries(d, c).UpdatePermissionAsync(4, 15, "U", Version, 99), 1);

        await baseline.RunAsync("role members", (d, c) => Queries(d, c).GetRoleMembersAsync(4));
        await baseline.RunAsync("role candidates: no filter", (d, c) => Queries(d, c).GetRoleCandidatesAsync(4, null, null));
        await baseline.RunAsync("role candidates: by type", (d, c) => Queries(d, c).GetRoleCandidatesAsync(4, "type", "TECH"));
        await baseline.RunAsync("role candidates: by title", (d, c) => Queries(d, c).GetRoleCandidatesAsync(4, "title", "MGR"));
        await baseline.RunAsync("role candidates: by type without a code", (d, c) => Queries(d, c).GetRoleCandidatesAsync(4, "type", null));
        await baseline.RunAsync("role candidates: role outside smallint", (d, c) => Queries(d, c).GetRoleCandidatesAsync(99999, null, null));
        await baseline.RunAsync("employee titles", (d, c) => Queries(d, c).GetEmployeeTitlesAsync());
        await baseline.RunAsync("active employee ids", (d, c) => Queries(d, c).GetActiveEmployeeIdsAsync([15, 16]));
        await baseline.RunAsync("active employee ids: none asked", (d, c) => Queries(d, c).GetActiveEmployeeIdsAsync([]));
        await baseline.RunAsync("employee", (d, c) => Queries(d, c).FindEmployeeAsync(15));
        await baseline.RunAsync("employee roles", (d, c) => Queries(d, c).GetEmployeeRolesAsync(15));
        await baseline.RunAsync("role menu tree", (d, c) => Queries(d, c).GetRoleMenuTreeAsync(4));
        await baseline.RunAsync("role employee ids", (d, c) => Queries(d, c).GetRoleEmployeeIdsAsync(4));
        await baseline.RunAsync("add employee role: already a member", (d, c) => Queries(d, c).AddEmployeeRoleAsync(4, 15, 99), true);
        await baseline.RunAsync("remove employee role", (d, c) => Queries(d, c).RemoveEmployeeRoleAsync(4, 15), 1);
        await baseline.RunAsync("form permission", (d, c) => Queries(d, c).GetFormPermissionAsync(15, "frmClient"), 1);

        baseline.Verify();
    }

    private static SecurityQueries Queries(IDapperContext dapper, AppDbContext context) => new(dapper, context);
}
