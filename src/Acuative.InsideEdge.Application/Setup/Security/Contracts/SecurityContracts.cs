namespace Acuative.InsideEdge.Application.Setup.Security.Contracts;

// Contracts of the Maintain > System > Security screens: Role Master, Menu Master, Operations Master, Assign Permission
// (Role Permissions), Role Employee Association and Employee Role Details. The rows are the legacy tables role, menu,
// operation, role_oper_perm and role_emp; RowVersion is their curr_timestamp.

/// <summary>A row of dbo.role (legacy Role Master grid).</summary>
public sealed class RoleDto
{
    public int RoleId { get; init; }

    public string RoleName { get; init; } = string.Empty;

    public string? RoleDesc { get; init; }

    public string? Comments { get; init; }

    public string ActiveInd { get; init; } = "N";

    public int LastUpdateUserId { get; init; }

    public DateTime LastUpdateDt { get; init; }

    public string? LastUpdateUserName { get; init; }

    public byte[] RowVersion { get; init; } = [];

    /// <summary>Employees assigned to the role (role_emp); shown before a delete, which removes the assignments too.</summary>
    public int EmployeeCount { get; init; }
}

public interface IRoleRequest
{
    string? RoleName { get; set; }

    string? RoleDesc { get; set; }

    string? Comments { get; set; }

    string? ActiveInd { get; set; }
}

public sealed class CreateRoleRequest : IRoleRequest
{
    public string? RoleName { get; set; }

    public string? RoleDesc { get; set; }

    public string? Comments { get; set; }

    public string? ActiveInd { get; set; }
}

public sealed class UpdateRoleRequest : IRoleRequest
{
    public string? RoleName { get; set; }

    public string? RoleDesc { get; set; }

    public string? Comments { get; set; }

    public string? ActiveInd { get; set; }

    public byte[]? RowVersion { get; set; }
}

/// <summary>The checked values of a role save.</summary>
public sealed record RoleValues(string RoleName, string? RoleDesc, string? Comments, string ActiveInd);

/// <summary>A row of dbo.menu (legacy Menu Master grid) with the name of its parent.</summary>
public sealed class MenuMasterDto
{
    public int MenuId { get; init; }

    public string MenuName { get; init; } = string.Empty;

    public string? MenuDesc { get; init; }

    public string DisplayMenuName { get; init; } = string.Empty;

    /// <summary>Null (or 0 in a few legacy rows) for a top-level menu.</summary>
    public int? ParentMenuId { get; init; }

    public string? ParentMenuName { get; init; }

    public string ActiveInd { get; init; } = "N";

    public string DisplayInd { get; init; } = "N";

    public int LastUpdateUserId { get; init; }

    public DateTime LastUpdateDt { get; init; }

    public string? LastUpdateUserName { get; init; }

    public byte[] RowVersion { get; init; } = [];

    /// <summary>Menus whose parent is this menu (a menu with children cannot be deleted).</summary>
    public int ChildCount { get; init; }
}

public interface IMenuMasterRequest
{
    string? MenuName { get; set; }

    string? MenuDesc { get; set; }

    string? DisplayMenuName { get; set; }

    int? ParentMenuId { get; set; }

    string? ActiveInd { get; set; }

    string? DisplayInd { get; set; }
}

public sealed class CreateMenuRequest : IMenuMasterRequest
{
    public string? MenuName { get; set; }

    public string? MenuDesc { get; set; }

    public string? DisplayMenuName { get; set; }

    public int? ParentMenuId { get; set; }

    public string? ActiveInd { get; set; }

    public string? DisplayInd { get; set; }
}

public sealed class UpdateMenuRequest : IMenuMasterRequest
{
    public string? MenuName { get; set; }

    public string? MenuDesc { get; set; }

    public string? DisplayMenuName { get; set; }

    public int? ParentMenuId { get; set; }

    public string? ActiveInd { get; set; }

    public string? DisplayInd { get; set; }

    public byte[]? RowVersion { get; set; }
}

/// <summary>The checked values of a menu save (usp_security_i_u_menu_operation with table type M).</summary>
public sealed record MenuValues(string MenuName, string? MenuDesc, string DisplayMenuName, int? ParentMenuId, string ActiveInd, string DisplayInd);

/// <summary>A menu of a lookup (parent menu, operation menu): id and menu_name, ordered by name like the legacy combos.</summary>
public sealed class MenuOption
{
    public int MenuId { get; init; }

    public string MenuName { get; init; } = string.Empty;

    public int? ParentMenuId { get; init; }
}

/// <summary>A row of dbo.operation with its menu (legacy Operations Master grid).</summary>
public sealed class OperationDto
{
    public int OperId { get; init; }

    public int MenuId { get; init; }

    public string MenuName { get; init; } = string.Empty;

    public string OperName { get; init; } = string.Empty;

    public string ActiveInd { get; init; } = "N";

    public int LastUpdateUserId { get; init; }

    public DateTime LastUpdateDt { get; init; }

    public string? LastUpdateUserName { get; init; }

    public byte[] RowVersion { get; init; } = [];

    /// <summary>
    /// True for the operation named like its menu: it is the menu's own permission (created and renamed by Menu Master),
    /// so here only its active flag can change.
    /// </summary>
    public bool IsMenuOperation { get; init; }
}

public interface IOperationRequest
{
    int? MenuId { get; set; }

    string? OperName { get; set; }

    string? ActiveInd { get; set; }
}

public sealed class CreateOperationRequest : IOperationRequest
{
    public int? MenuId { get; set; }

    public string? OperName { get; set; }

    public string? ActiveInd { get; set; }
}

public sealed class UpdateOperationRequest : IOperationRequest
{
    public int? MenuId { get; set; }

    public string? OperName { get; set; }

    public string? ActiveInd { get; set; }

    public byte[]? RowVersion { get; set; }
}

/// <summary>The checked values of an operation save (usp_security_i_u_menu_operation with table type O).</summary>
public sealed record OperationValues(int MenuId, string OperName, string ActiveInd);

/// <summary>A role of the role combos (legacy RoleComponent.ShowAll, ordered by role_name).</summary>
public sealed class RoleOption
{
    public int RoleId { get; init; }

    public string RoleName { get; init; } = string.Empty;

    public string? RoleDesc { get; init; }

    public string ActiveInd { get; init; } = "N";
}

/// <summary>Permission of a role on one operation (role_oper_perm): U (update), V (view) or N (none).</summary>
public sealed class RolePermissionRow
{
    public int OperId { get; init; }

    public int MenuId { get; init; }

    public string MenuName { get; init; } = string.Empty;

    public string DisplayMenuName { get; init; } = string.Empty;

    public int? ParentMenuId { get; init; }

    public string OperName { get; init; } = string.Empty;

    public string Permission { get; init; } = "N";

    public byte[] RowVersion { get; init; } = [];
}

/// <summary>
/// The legacy Assign Permission screen of one role: the menu grid (the operations named like their menu, ordered by
/// menu_name) and the operation grid (the other operations, shown for the selected menu).
/// </summary>
public sealed record RolePermissionsDto(int RoleId, string RoleName, IReadOnlyList<RolePermissionRow> Menus, IReadOnlyList<RolePermissionRow> Operations);

/// <summary>One changed permission of the role. RowVersion is the one read with the row.</summary>
public sealed class RolePermissionChange
{
    public int OperId { get; set; }

    public string? Permission { get; set; }

    public byte[]? RowVersion { get; set; }
}

public sealed class SaveRolePermissionsRequest
{
    public IReadOnlyList<RolePermissionChange>? Changes { get; set; }
}

public sealed record SaveRolePermissionsResult(int Updated);

/// <summary>An employee of the Role Employee Association lists (legacy "Id--First Last--Type--Title").</summary>
public sealed class RoleEmployeeDto
{
    public int EmployeeId { get; init; }

    public string? FirstName { get; init; }

    public string? LastName { get; init; }

    public string? EmployeeTypeCode { get; init; }

    public string? EmployeeTitleCode { get; init; }

    public string? ActiveIndicator { get; init; }
}

/// <summary>The employees in the role and the active employees not in it (optionally of one type or title).</summary>
public sealed record RoleEmployeesDto(int RoleId, string RoleName, IReadOnlyList<RoleEmployeeDto> Members, IReadOnlyList<RoleEmployeeDto> Available);

/// <summary>The legacy "Filter By" choices of Role Employee Association.</summary>
public static class RoleEmployeeFilter
{
    public const string EmployeeType = "type";
    public const string EmployeeTitle = "title";
}

/// <summary>The employees added to and removed from the role in one Save (legacy usp_employee_role modes A and D).</summary>
public sealed class SaveRoleEmployeesRequest
{
    public IReadOnlyList<int>? Add { get; set; }

    public IReadOnlyList<int>? Remove { get; set; }
}

public sealed record SaveRoleEmployeesResult(int Added, int Removed);

/// <summary>An employee title of the filter (emp_title; the legacy list shows every title).</summary>
public sealed record EmployeeTitleOption(string Code, string Description);

/// <summary>An employee of Employee Role Details and its roles (legacy RoleComponent.ShowAll(empId)).</summary>
public sealed record EmployeeRolesDto(int EmployeeId, string EmployeeName, string? ActiveIndicator, IReadOnlyList<RoleOption> Roles);

/// <summary>Name and active flag of an employee.</summary>
public sealed class EmployeeNameDto
{
    public int EmployeeId { get; init; }

    public string EmployeeName { get; init; } = string.Empty;

    public string? ActiveIndicator { get; init; }
}

/// <summary>A menu of the role's permission tree (legacy GetMenu: the menu operations of the role).</summary>
public sealed class RoleMenuNodeDto
{
    public int MenuId { get; init; }

    public int? ParentMenuId { get; init; }

    public string MenuName { get; init; } = string.Empty;

    public string DisplayMenuName { get; init; } = string.Empty;

    public string Permission { get; init; } = "N";
}

/// <summary>Copy every role of one employee to another (legacy Save / Copy To).</summary>
public sealed class CopyEmployeeRolesRequest
{
    public int FromEmployeeId { get; set; }

    public int ToEmployeeId { get; set; }
}

public sealed record CopyEmployeeRolesResult(int ToEmployeeId, int Added, int AlreadyAssigned);
