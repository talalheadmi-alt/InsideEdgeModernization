using Acuative.InsideEdge.Application.Setup.Security.Contracts;
using Acuative.InsideEdge.SharedKernel.Paging;

namespace Acuative.InsideEdge.Application.Setup.Security.Persistence;

/// <summary>Read-only queries of the Maintain > System > Security screens (dbo.role, menu, operation, role_oper_perm, role_emp).</summary>
public interface ISecurityQueries
{
    Task<IReadOnlyList<RoleDto>> GetRolesAsync(CancellationToken ct = default);

    /// <summary>
    /// One page of the roles ordered by name. <paramref name="search"/> matches the Role Id exactly or is contained in
    /// the name or description.
    /// </summary>
    Task<PagedResult<RoleDto>> GetRolePageAsync(string? search, int page, int pageSize, CancellationToken ct = default);

    Task<RoleDto?> FindRoleAsync(int roleId, CancellationToken ct = default);

    /// <summary>True when another role (not <paramref name="excludeRoleId"/>) has the name, ignoring case.</summary>
    Task<bool> RoleNameExistsAsync(string roleName, int? excludeRoleId, CancellationToken ct = default);

    /// <summary>All roles ordered by name (legacy RoleComponent.ShowAll).</summary>
    Task<IReadOnlyList<RoleOption>> GetRoleOptionsAsync(CancellationToken ct = default);

    Task<IReadOnlyList<MenuMasterDto>> GetMenusAsync(CancellationToken ct = default);

    /// <summary>
    /// One page of the menus ordered by name. <paramref name="search"/> matches the Menu Id exactly or is contained in
    /// the name, display name or parent name.
    /// </summary>
    Task<PagedResult<MenuMasterDto>> GetMenuPageAsync(string? search, int page, int pageSize, CancellationToken ct = default);

    Task<MenuMasterDto?> FindMenuAsync(int menuId, CancellationToken ct = default);

    /// <summary>Every menu with its id and parent, ordered by menu_name (legacy GetParentList / GetMenuList).</summary>
    Task<IReadOnlyList<MenuOption>> GetMenuOptionsAsync(CancellationToken ct = default);

    /// <summary>True when a menu (not <paramref name="excludeMenuId"/>) has the name, ignoring case.</summary>
    Task<bool> MenuNameExistsAsync(string menuName, int? excludeMenuId, CancellationToken ct = default);

    /// <summary>Operations whose menu exists (legacy ShowAllOperations joins the menu).</summary>
    Task<IReadOnlyList<OperationDto>> GetOperationsAsync(CancellationToken ct = default);

    /// <summary>
    /// One page of the operations ordered like <see cref="GetOperationsAsync"/>. <paramref name="search"/> matches the
    /// Oper Id exactly or is contained in the operation or menu name; the menus' own operations (oper_name = menu_name)
    /// are left out unless <paramref name="includeMenuOperations"/>.
    /// </summary>
    Task<PagedResult<OperationDto>> GetOperationPageAsync(
        string? search, bool includeMenuOperations, int page, int pageSize, CancellationToken ct = default);

    Task<OperationDto?> FindOperationAsync(int operId, CancellationToken ct = default);

    /// <summary>True when an operation (not <paramref name="excludeOperId"/>) has the name, ignoring case (ndx_Operation_OperName).</summary>
    Task<bool> OperationNameExistsAsync(string operName, int? excludeOperId, CancellationToken ct = default);

    /// <summary>The role_oper_perm rows of the role with their operation and menu (legacy SQL_Menu and SQL_Operation).</summary>
    Task<IReadOnlyList<RolePermissionRow>> GetRolePermissionsAsync(int roleId, CancellationToken ct = default);

    /// <summary>Employees in the role (any active flag), ordered by name.</summary>
    Task<IReadOnlyList<RoleEmployeeDto>> GetRoleMembersAsync(int roleId, CancellationToken ct = default);

    /// <summary>Active employees not in the role, optionally of one employee type or title.</summary>
    Task<IReadOnlyList<RoleEmployeeDto>> GetRoleCandidatesAsync(int roleId, string? filterBy, string? code, CancellationToken ct = default);

    Task<IReadOnlyList<EmployeeTitleOption>> GetEmployeeTitlesAsync(CancellationToken ct = default);

    /// <summary>The ids among <paramref name="employeeIds"/> that are active employees.</summary>
    Task<IReadOnlyList<int>> GetActiveEmployeeIdsAsync(IReadOnlyCollection<int> employeeIds, CancellationToken ct = default);

    Task<EmployeeNameDto?> FindEmployeeAsync(int employeeId, CancellationToken ct = default);

    /// <summary>The roles of the employee ordered by name (legacy ShowAll_SQL_EmpId).</summary>
    Task<IReadOnlyList<RoleOption>> GetEmployeeRolesAsync(int employeeId, CancellationToken ct = default);

    /// <summary>The menu operations of the role with their permission (legacy RoleMenuOperPermComponent.GetMenu).</summary>
    Task<IReadOnlyList<RoleMenuNodeDto>> GetRoleMenuTreeAsync(int roleId, CancellationToken ct = default);

    /// <summary>The employees assigned to the role.</summary>
    Task<IReadOnlyList<int>> GetRoleEmployeeIdsAsync(int roleId, CancellationToken ct = default);
}

/// <summary>
/// Writes of the security screens. They run in the caller's unit of work transaction and set last_update_userid and
/// last_update_dt like the legacy statements and procedures. A row version that no longer matches throws
/// ConcurrencyConflictException; a unique name index throws DuplicateKeyException.
/// </summary>
public interface ISecurityStore
{
    /// <summary>Legacy InsertRoles: the role plus a role_oper_perm row 'N' for every operation. Returns the new role_id.</summary>
    Task<int> InsertRoleAsync(RoleValues values, int userId, CancellationToken ct = default);

    Task UpdateRoleAsync(int roleId, RoleValues values, byte[] rowVersion, int userId, CancellationToken ct = default);

    /// <summary>Legacy DeleteRoles: role_oper_perm, role_emp, then role. False when the role does not exist.</summary>
    Task<bool> DeleteRoleAsync(int roleId, CancellationToken ct = default);

    /// <summary>usp_security_i_u_menu_operation mode I, table M: the menu, its own operation and 'N' for every role. Returns the menu_id.</summary>
    Task<int> InsertMenuAsync(MenuValues values, int userId, CancellationToken ct = default);

    /// <summary>usp_security_i_u_menu_operation mode U, table M: the menu and its own operation (renamed with it).</summary>
    Task UpdateMenuAsync(int menuId, MenuValues values, byte[] rowVersion, int userId, CancellationToken ct = default);

    /// <summary>usp_security_i_u_menu_operation mode D, table M: the menu, its operations and their permissions.</summary>
    Task DeleteMenuAsync(int menuId, int userId, CancellationToken ct = default);

    /// <summary>usp_security_i_u_menu_operation mode I, table O: the operation and 'N' for every role. Returns the oper_id.</summary>
    Task<int> InsertOperationAsync(OperationValues values, int userId, CancellationToken ct = default);

    Task UpdateOperationAsync(int operId, OperationValues values, byte[] rowVersion, int userId, CancellationToken ct = default);

    /// <summary>usp_security_i_u_menu_operation mode D, table O: the operation and its permissions.</summary>
    Task DeleteOperationAsync(int operId, int userId, CancellationToken ct = default);

    /// <summary>usp_u_assign_permission for one row, matching the row version read.</summary>
    Task UpdatePermissionAsync(int roleId, int operId, string permission, byte[] rowVersion, int userId, CancellationToken ct = default);

    /// <summary>usp_employee_role mode A: adds the role to the employee unless it has it. True when a row was added.</summary>
    Task<bool> AddEmployeeRoleAsync(int roleId, int employeeId, int userId, CancellationToken ct = default);

    /// <summary>usp_employee_role mode D. True when a row was removed.</summary>
    Task<bool> RemoveEmployeeRoleAsync(int roleId, int employeeId, CancellationToken ct = default);

    /// <summary>
    /// The form level of the employee on a legacy menu as the API evaluates it (role_emp, role_oper_perm and the operation
    /// named like the menu; the best permission of the employee's roles). Read inside the transaction, so it sees the
    /// pending changes: "U", "V" or "N".
    /// </summary>
    Task<string> GetFormPermissionAsync(int employeeId, string menuName, CancellationToken ct = default);
}
