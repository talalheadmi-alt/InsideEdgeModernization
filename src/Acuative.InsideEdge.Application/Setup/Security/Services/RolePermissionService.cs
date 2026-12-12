using Acuative.InsideEdge.Application.Common.Exceptions;
using Acuative.InsideEdge.Application.Common.Resources;
using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Interfaces.Identity;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Security.Contracts;
using Acuative.InsideEdge.Application.Setup.Security.Persistence;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.Application.Setup.Security.Services;

/// <summary>
/// Role Permissions (legacy Security\Operations.cs "Assign Permissions", RoleMenuOperPermComponent and
/// usp_u_assign_permission). The menu grid lists the role's permission on each menu's own operation (the operation named
/// like the menu), ordered by menu name; the operation grid lists the other operations (names that are no menu name).
/// Save sends only the changed rows, all applied together like the legacy AssignPermission batch; each row is U, V or N
/// and, unlike the legacy blind update, must match the curr_timestamp it was read with. Like usp_u_assign_permission only
/// existing role_oper_perm rows are updated. The save is rolled back when it would take the signed-in user's own Update
/// on Role Permissions ("Assign Permission") away.
/// </summary>
public sealed class RolePermissionService(
    IUnitOfWork unitOfWork,
    ISecurityQueries queries,
    ISecurityStore store,
    ICurrentUser currentUser,
    IPermissionCacheInvalidator cache) : IRolePermissionService
{
    public const string Screen = "Role Permissions";

    public Task<IReadOnlyList<RoleOption>> GetRolesAsync(CancellationToken ct = default) => queries.GetRoleOptionsAsync(ct);

    public async Task<Result<RolePermissionsDto>> GetAsync(int roleId, CancellationToken ct = default)
    {
        var role = roleId > 0 ? (await queries.GetRoleOptionsAsync(ct)).FirstOrDefault(r => r.RoleId == roleId) : null;
        if (role is null)
        {
            return GenericErrors.NotFound;
        }

        var rows = await queries.GetRolePermissionsAsync(roleId, ct);
        var menuNames = (await queries.GetMenuOptionsAsync(ct)).Select(m => m.MenuName.Trim()).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var menus = rows
            .Where(r => string.Equals(r.OperName.Trim(), r.MenuName.Trim(), StringComparison.OrdinalIgnoreCase))
            .OrderBy(r => r.MenuName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(r => r.MenuId)
            .ToList();
        var operations = rows
            .Where(r => !menuNames.Contains(r.OperName.Trim()))
            .OrderBy(r => r.MenuName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(r => r.OperName, StringComparer.OrdinalIgnoreCase)
            .ToList();
        return new RolePermissionsDto(role.RoleId, role.RoleName, menus, operations);
    }

    public async Task<Result<SaveRolePermissionsResult>> SaveAsync(int roleId, SaveRolePermissionsRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (currentUser.EmployeeId is not { } userId)
        {
            return AuthErrors.NotAuthenticated;
        }

        var changes = request.Changes ?? [];
        if (changes.Count == 0)
        {
            return ObjectValidator.Field(nameof(SaveRolePermissionsRequest.Changes), ErrorMessages.SkillChangesRequired);
        }

        var errors = new FieldErrors();
        for (var i = 0; i < changes.Count; i++)
        {
            var permission = changes[i].Permission?.Trim().ToUpperInvariant();
            if (permission is null || !SecurityRules.Permissions.Contains(permission))
            {
                errors.Add($"{nameof(SaveRolePermissionsRequest.Changes)}[{i}].{nameof(RolePermissionChange.Permission)}", ErrorMessages.SecurityPermissionInvalid);
            }
        }

        foreach (var duplicate in changes.GroupBy(c => c.OperId).Where(g => g.Count() > 1))
        {
            errors.Add(nameof(SaveRolePermissionsRequest.Changes), SecurityRules.Format(ErrorMessages.SecurityPermissionDuplicate, duplicate.Key));
        }

        if (errors.ToError() is { } invalid)
        {
            return invalid;
        }

        if (changes.Any(c => c.RowVersion is not { Length: > 0 }))
        {
            return GenericErrors.RowVersionRequired;
        }

        if ((await queries.GetRoleOptionsAsync(ct)).All(r => r.RoleId != roleId))
        {
            return GenericErrors.NotFound;
        }

        var existing = (await queries.GetRolePermissionsAsync(roleId, ct)).Select(r => r.OperId).ToHashSet();
        foreach (var missing in changes.Where(c => !existing.Contains(c.OperId)))
        {
            errors.Add(nameof(SaveRolePermissionsRequest.Changes), SecurityRules.Format(ErrorMessages.SecurityPermissionRowMissing, missing.OperId));
        }

        if (errors.ToError() is { } unknown)
        {
            return unknown;
        }

        var members = await queries.GetRoleEmployeeIdsAsync(roleId, ct);
        try
        {
            await unitOfWork.ExecuteInTransactionAsync(
                async token =>
                {
                    foreach (var change in changes)
                    {
                        await store.UpdatePermissionAsync(roleId, change.OperId, change.Permission!.Trim().ToUpperInvariant(), change.RowVersion!, userId, token);
                    }

                    if (members.Contains(userId))
                    {
                        await SecurityRules.EnsureKeepsUpdateAsync(store, userId, LegacyMenus.AssignPermission, Screen, token);
                    }
                },
                ct: ct);
        }
        catch (ConcurrencyConflictException)
        {
            return GenericErrors.ConcurrencyConflict;
        }
        catch (SelfLockoutException ex)
        {
            return SecurityRules.SelfLockout(ex.Screen);
        }

        await cache.InvalidateEmployeesAsync(members, ct);
        return new SaveRolePermissionsResult(changes.Count);
    }
}
