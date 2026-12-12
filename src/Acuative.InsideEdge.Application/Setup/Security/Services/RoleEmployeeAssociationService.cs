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
/// Role Employee Association (legacy Security\RoleEmployeeAssociation.cs, RoleMenuOperPermComponent.GetEmployees and
/// usp_employee_role). The right list is every employee in the role; the left list is the active employees not in it,
/// optionally of one employee type (active types) or title (every title). Save adds and removes the moved employees
/// together; an employee already in the role is skipped like the procedure does. Only active employees can be added. The
/// save is rolled back when it would take the signed-in user's own Update on the screen away.
/// </summary>
public sealed class RoleEmployeeAssociationService(
    IUnitOfWork unitOfWork,
    ISecurityQueries queries,
    ISecurityStore store,
    IEmployeeSearchQueries employeeSearch,
    ICurrentUser currentUser,
    IPermissionCacheInvalidator cache) : IRoleEmployeeAssociationService
{
    public const string Screen = "Employee Role Association";

    public Task<IReadOnlyList<RoleOption>> GetRolesAsync(CancellationToken ct = default) => queries.GetRoleOptionsAsync(ct);

    public Task<IReadOnlyList<EmployeeTypeOption>> GetEmployeeTypesAsync(CancellationToken ct = default) => employeeSearch.GetEmployeeTypesAsync(ct);

    public Task<IReadOnlyList<EmployeeTitleOption>> GetEmployeeTitlesAsync(CancellationToken ct = default) => queries.GetEmployeeTitlesAsync(ct);

    public async Task<Result<RoleEmployeesDto>> GetEmployeesAsync(int roleId, string? filterBy, string? code, CancellationToken ct = default)
    {
        var filter = string.IsNullOrWhiteSpace(filterBy) ? null : filterBy.Trim().ToLowerInvariant();
        var value = string.IsNullOrWhiteSpace(code) ? null : code.Trim().ToUpperInvariant();
        if (filter is not (null or RoleEmployeeFilter.EmployeeType or RoleEmployeeFilter.EmployeeTitle))
        {
            return ObjectValidator.Field("FilterBy", ErrorMessages.LookupValueInvalid);
        }

        if (filter is not null && value is null)
        {
            return ObjectValidator.Field("Code", ErrorMessages.LookupValueInvalid);
        }

        var role = roleId > 0 ? (await queries.GetRoleOptionsAsync(ct)).FirstOrDefault(r => r.RoleId == roleId) : null;
        if (role is null)
        {
            return GenericErrors.NotFound;
        }

        var members = await queries.GetRoleMembersAsync(roleId, ct);
        var available = await queries.GetRoleCandidatesAsync(roleId, filter, filter is null ? null : value, ct);
        return new RoleEmployeesDto(role.RoleId, role.RoleName, members, available);
    }

    public async Task<Result<SaveRoleEmployeesResult>> SaveAsync(int roleId, SaveRoleEmployeesRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (currentUser.EmployeeId is not { } userId)
        {
            return AuthErrors.NotAuthenticated;
        }

        var add = (request.Add ?? []).Distinct().ToList();
        var remove = (request.Remove ?? []).Distinct().ToList();
        if (add.Count + remove.Count == 0)
        {
            return ObjectValidator.Field(nameof(SaveRoleEmployeesRequest.Add), ErrorMessages.SkillChangesRequired);
        }

        var errors = new FieldErrors();
        foreach (var id in add.Concat(remove).Where(id => id <= 0).Distinct())
        {
            errors.Add(nameof(SaveRoleEmployeesRequest.Add), ErrorMessages.LoginActivityEmployeeInvalid);
        }

        foreach (var both in add.Intersect(remove))
        {
            errors.Add(nameof(SaveRoleEmployeesRequest.Remove), SecurityRules.Format(ErrorMessages.RoleEmployeeAddAndRemove, both));
        }

        if (errors.ToError() is { } invalid)
        {
            return invalid;
        }

        if ((await queries.GetRoleOptionsAsync(ct)).All(r => r.RoleId != roleId))
        {
            return GenericErrors.NotFound;
        }

        if (add.Count > 0)
        {
            var active = (await queries.GetActiveEmployeeIdsAsync(add, ct)).ToHashSet();
            foreach (var id in add.Where(id => !active.Contains(id)))
            {
                errors.Add(nameof(SaveRoleEmployeesRequest.Add), SecurityRules.Format(ErrorMessages.EmployeeInactive, id));
            }

            if (errors.ToError() is { } inactive)
            {
                return inactive;
            }
        }

        var added = 0;
        var removed = 0;
        try
        {
            await unitOfWork.ExecuteInTransactionAsync(
                async token =>
                {
                    foreach (var id in add)
                    {
                        added += await store.AddEmployeeRoleAsync(roleId, id, userId, token) ? 1 : 0;
                    }

                    foreach (var id in remove)
                    {
                        removed += await store.RemoveEmployeeRoleAsync(roleId, id, token) ? 1 : 0;
                    }

                    if (remove.Contains(userId))
                    {
                        await SecurityRules.EnsureKeepsUpdateAsync(store, userId, LegacyMenus.RoleEmployeeAssociation, Screen, token);
                    }
                },
                ct: ct);
        }
        catch (SelfLockoutException ex)
        {
            return SecurityRules.SelfLockout(ex.Screen);
        }
        catch (ReferenceConstraintException)
        {
            return GenericErrors.InvalidReference;
        }

        await cache.InvalidateEmployeesAsync(add.Concat(remove), ct);
        return new SaveRoleEmployeesResult(added, removed);
    }
}
