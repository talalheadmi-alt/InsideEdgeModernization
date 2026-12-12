using Acuative.InsideEdge.Application.Common.Exceptions;
using Acuative.InsideEdge.Application.Common.Resources;
using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Interfaces.Identity;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using Acuative.InsideEdge.Application.Setup.Employees.Persistence;
using Acuative.InsideEdge.Application.Setup.Security.Contracts;
using Acuative.InsideEdge.Application.Setup.Security.Persistence;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.Application.Setup.Security.Services;

/// <summary>
/// Employee Role Details (legacy Security\EmployeeRoleDetails.cs). Pick an employee to see its roles and, for a role, the
/// menu tree with the role's U/V/N permission on each menu (legacy GetMenu). The legacy Save and Copy To buttons both add
/// every role of the first employee to the second one (usp_employee_role mode A; a role the employee has is skipped);
/// nothing is removed.
/// </summary>
public sealed class EmployeeRoleDetailsService(
    IUnitOfWork unitOfWork,
    ISecurityQueries queries,
    ISecurityStore store,
    IEmployeeSearchQueries employeeSearch,
    ICurrentUser currentUser,
    IPermissionCacheInvalidator cache) : IEmployeeRoleDetailsService
{
    public async Task<IReadOnlyList<EmployeeSearchResult>> SearchByLastNameAsync(string? lastName, CancellationToken ct = default) =>
        string.IsNullOrWhiteSpace(lastName) ? [] : await employeeSearch.SearchByLastNameAsync(lastName.Trim(), ct);

    public async Task<Result<EmployeeRolesDto>> GetEmployeeAsync(int employeeId, CancellationToken ct = default)
    {
        var employee = employeeId > 0 ? await queries.FindEmployeeAsync(employeeId, ct) : null;
        if (employee is null)
        {
            return ObjectValidator.Field("EmployeeId", ErrorMessages.LoginActivityEmployeeInvalid);
        }

        var roles = await queries.GetEmployeeRolesAsync(employeeId, ct);
        return new EmployeeRolesDto(employee.EmployeeId, employee.EmployeeName, employee.ActiveIndicator, roles);
    }

    public async Task<Result<IReadOnlyList<RoleMenuNodeDto>>> GetRoleMenusAsync(int roleId, CancellationToken ct = default)
    {
        if (roleId <= 0 || (await queries.GetRoleOptionsAsync(ct)).All(r => r.RoleId != roleId))
        {
            return GenericErrors.NotFound;
        }

        return Result<IReadOnlyList<RoleMenuNodeDto>>.Success(await queries.GetRoleMenuTreeAsync(roleId, ct));
    }

    public async Task<Result<CopyEmployeeRolesResult>> CopyRolesAsync(CopyEmployeeRolesRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (currentUser.EmployeeId is not { } userId)
        {
            return AuthErrors.NotAuthenticated;
        }

        var errors = new FieldErrors();
        if (request.FromEmployeeId <= 0)
        {
            errors.Add(nameof(CopyEmployeeRolesRequest.FromEmployeeId), ErrorMessages.LoginActivityEmployeeInvalid);
        }

        if (request.ToEmployeeId <= 0)
        {
            errors.Add(nameof(CopyEmployeeRolesRequest.ToEmployeeId), ErrorMessages.EmployeeRoleTargetRequired);
        }
        else if (request.ToEmployeeId == request.FromEmployeeId)
        {
            errors.Add(nameof(CopyEmployeeRolesRequest.ToEmployeeId), ErrorMessages.EmployeeRoleCopySame);
        }

        if (errors.ToError() is { } invalid)
        {
            return invalid;
        }

        if (await queries.FindEmployeeAsync(request.FromEmployeeId, ct) is null)
        {
            errors.Add(nameof(CopyEmployeeRolesRequest.FromEmployeeId), ErrorMessages.LoginActivityEmployeeInvalid);
        }

        if (await queries.FindEmployeeAsync(request.ToEmployeeId, ct) is null)
        {
            errors.Add(nameof(CopyEmployeeRolesRequest.ToEmployeeId), ErrorMessages.LoginActivityEmployeeInvalid);
        }

        if (errors.ToError() is { } unknown)
        {
            return unknown;
        }

        var roles = await queries.GetEmployeeRolesAsync(request.FromEmployeeId, ct);
        if (roles.Count == 0)
        {
            return ObjectValidator.Field(nameof(CopyEmployeeRolesRequest.FromEmployeeId), ErrorMessages.EmployeeRoleNotAssigned);
        }

        var added = 0;
        try
        {
            await unitOfWork.ExecuteInTransactionAsync(
                async token =>
                {
                    foreach (var role in roles)
                    {
                        added += await store.AddEmployeeRoleAsync(role.RoleId, request.ToEmployeeId, userId, token) ? 1 : 0;
                    }
                },
                ct: ct);
        }
        catch (ReferenceConstraintException)
        {
            return GenericErrors.InvalidReference;
        }

        await cache.InvalidateEmployeesAsync([request.ToEmployeeId], ct);
        return new CopyEmployeeRolesResult(request.ToEmployeeId, added, roles.Count - added);
    }
}
