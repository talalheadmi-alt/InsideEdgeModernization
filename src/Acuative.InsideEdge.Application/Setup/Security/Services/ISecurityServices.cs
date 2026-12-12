using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using Acuative.InsideEdge.Application.Setup.Security.Contracts;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.Application.Setup.Security.Services;

/// <summary>Role Master (legacy menu "Role Master"): add, change and delete roles.</summary>
public interface IRoleService
{
    /// <summary>One page of the roles ordered by name, filtered by the search (Role Id, name or description).</summary>
    Task<PagedResult<RoleDto>> GetPageAsync(PageRequest request, CancellationToken ct = default);

    Task<Result<RoleDto>> GetAsync(int roleId, CancellationToken ct = default);

    Task<Result<RoleDto>> CreateAsync(CreateRoleRequest request, CancellationToken ct = default);

    Task<Result<RoleDto>> UpdateAsync(int roleId, UpdateRoleRequest request, CancellationToken ct = default);

    /// <summary>Removes the role, its permissions and its employee assignments (legacy DeleteRoles).</summary>
    Task<Result> DeleteAsync(int roleId, CancellationToken ct = default);
}

/// <summary>Menu Master (legacy menu "Menu Master"): add, change and delete menu items.</summary>
public interface IMenuMasterService
{
    /// <summary>One page of the menus ordered by name, filtered by the search (Menu Id, name, display or parent name).</summary>
    Task<PagedResult<MenuMasterDto>> GetPageAsync(PageRequest request, CancellationToken ct = default);

    Task<Result<MenuMasterDto>> GetAsync(int menuId, CancellationToken ct = default);

    Task<IReadOnlyList<MenuOption>> GetParentOptionsAsync(CancellationToken ct = default);

    Task<Result<MenuMasterDto>> CreateAsync(CreateMenuRequest request, CancellationToken ct = default);

    Task<Result<MenuMasterDto>> UpdateAsync(int menuId, UpdateMenuRequest request, CancellationToken ct = default);

    Task<Result> DeleteAsync(int menuId, CancellationToken ct = default);
}

/// <summary>Operations Master (legacy menu "Operations Master"): the operations (sub-form permissions) of the menus.</summary>
public interface IOperationMasterService
{
    /// <summary>
    /// One page of the operations ordered by menu and operation name, filtered by the search (Oper Id, operation or menu
    /// name); the menus' own operations only when <paramref name="includeMenuOperations"/>.
    /// </summary>
    Task<PagedResult<OperationDto>> GetPageAsync(PageRequest request, bool includeMenuOperations, CancellationToken ct = default);

    Task<Result<OperationDto>> GetAsync(int operId, CancellationToken ct = default);

    Task<IReadOnlyList<MenuOption>> GetMenuOptionsAsync(CancellationToken ct = default);

    Task<Result<OperationDto>> CreateAsync(CreateOperationRequest request, CancellationToken ct = default);

    Task<Result<OperationDto>> UpdateAsync(int operId, UpdateOperationRequest request, CancellationToken ct = default);

    Task<Result> DeleteAsync(int operId, CancellationToken ct = default);
}

/// <summary>Role Permissions (legacy menu "Assign Permission"): U/V/N of a role on every menu and operation.</summary>
public interface IRolePermissionService
{
    Task<IReadOnlyList<RoleOption>> GetRolesAsync(CancellationToken ct = default);

    Task<Result<RolePermissionsDto>> GetAsync(int roleId, CancellationToken ct = default);

    Task<Result<SaveRolePermissionsResult>> SaveAsync(int roleId, SaveRolePermissionsRequest request, CancellationToken ct = default);
}

/// <summary>Role Employee Association (legacy menu "Role Employee Association"): the employees of a role.</summary>
public interface IRoleEmployeeAssociationService
{
    Task<IReadOnlyList<RoleOption>> GetRolesAsync(CancellationToken ct = default);

    Task<Result<RoleEmployeesDto>> GetEmployeesAsync(int roleId, string? filterBy, string? code, CancellationToken ct = default);

    Task<Result<SaveRoleEmployeesResult>> SaveAsync(int roleId, SaveRoleEmployeesRequest request, CancellationToken ct = default);

    Task<IReadOnlyList<EmployeeTypeOption>> GetEmployeeTypesAsync(CancellationToken ct = default);

    Task<IReadOnlyList<EmployeeTitleOption>> GetEmployeeTitlesAsync(CancellationToken ct = default);
}

/// <summary>Employee Role Details (legacy menu "Employee Role Details"): the roles of an employee and copying them.</summary>
public interface IEmployeeRoleDetailsService
{
    Task<IReadOnlyList<EmployeeSearchResult>> SearchByLastNameAsync(string? lastName, CancellationToken ct = default);

    Task<Result<EmployeeRolesDto>> GetEmployeeAsync(int employeeId, CancellationToken ct = default);

    Task<Result<IReadOnlyList<RoleMenuNodeDto>>> GetRoleMenusAsync(int roleId, CancellationToken ct = default);

    Task<Result<CopyEmployeeRolesResult>> CopyRolesAsync(CopyEmployeeRolesRequest request, CancellationToken ct = default);
}
