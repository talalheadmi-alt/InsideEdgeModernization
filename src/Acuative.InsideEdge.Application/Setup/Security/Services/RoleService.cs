using Acuative.InsideEdge.Application.Common.Exceptions;
using Acuative.InsideEdge.Application.Common.Resources;
using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Interfaces.Identity;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Security.Contracts;
using Acuative.InsideEdge.Application.Setup.Security.Persistence;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.Application.Setup.Security.Services;

/// <summary>
/// Role Master (legacy Security\RoleMaster.cs and RoleComponent). Role Name is required (50 characters) and unique
/// ignoring case (legacy messages 1107 on add, 60 on change); description 100 (the column; the legacy text box allowed
/// 150 and failed in SQL), comments 1000. A new role gets 'N' on every operation, like InsertRoles. A change matches
/// curr_timestamp (legacy message 20001). Delete removes the role's permissions and employee assignments, then the role
/// (legacy DeleteRoles has no in-use check); it is rolled back when it would take the signed-in user's own Update on
/// Role Master away.
/// </summary>
public sealed class RoleService(
    IUnitOfWork unitOfWork,
    ISecurityQueries queries,
    ISecurityStore store,
    ICurrentUser currentUser,
    IPermissionCacheInvalidator cache) : IRoleService
{
    public const int NameMaxLength = 50;
    public const int DescriptionMaxLength = 100;
    public const int CommentsMaxLength = 1000;
    public const string Screen = "Role Master";

    public Task<PagedResult<RoleDto>> GetPageAsync(PageRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var page = request.Normalize();
        return queries.GetRolePageAsync(page.Search, page.Page, page.PageSize, ct);
    }

    public async Task<Result<RoleDto>> GetAsync(int roleId, CancellationToken ct = default)
    {
        var role = roleId > 0 ? await queries.FindRoleAsync(roleId, ct) : null;
        return role is null ? GenericErrors.NotFound : role;
    }

    public async Task<Result<RoleDto>> CreateAsync(CreateRoleRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (currentUser.EmployeeId is not { } userId)
        {
            return AuthErrors.NotAuthenticated;
        }

        var errors = new FieldErrors();
        var values = Parse(request, errors);
        if (errors.ToError() is { } invalid)
        {
            return invalid;
        }

        if (await queries.RoleNameExistsAsync(values!.RoleName, null, ct))
        {
            return Exists();
        }

        int roleId;
        try
        {
            roleId = await unitOfWork.ExecuteInTransactionAsync(token => store.InsertRoleAsync(values, userId, token), ct: ct);
        }
        catch (DuplicateKeyException)
        {
            return Exists();
        }

        // A new role has no employees; the permissions of other roles are unchanged. Nothing cached depends on it yet.
        var saved = await queries.FindRoleAsync(roleId, ct);
        return saved is null ? GenericErrors.NotFound : saved;
    }

    public async Task<Result<RoleDto>> UpdateAsync(int roleId, UpdateRoleRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (currentUser.EmployeeId is not { } userId)
        {
            return AuthErrors.NotAuthenticated;
        }

        var existing = roleId > 0 ? await queries.FindRoleAsync(roleId, ct) : null;
        if (existing is null)
        {
            return GenericErrors.NotFound;
        }

        if (request.RowVersion is not { Length: > 0 })
        {
            return GenericErrors.RowVersionRequired;
        }

        var errors = new FieldErrors();
        var values = Parse(request, errors);
        if (errors.ToError() is { } invalid)
        {
            return invalid;
        }

        if (await queries.RoleNameExistsAsync(values!.RoleName, roleId, ct))
        {
            return Duplicate();
        }

        try
        {
            await unitOfWork.ExecuteInTransactionAsync(token => store.UpdateRoleAsync(roleId, values, request.RowVersion, userId, token), ct: ct);
        }
        catch (ConcurrencyConflictException)
        {
            return GenericErrors.ConcurrencyConflict;
        }
        catch (DuplicateKeyException)
        {
            return Duplicate();
        }

        await cache.InvalidateEmployeesAsync(await queries.GetRoleEmployeeIdsAsync(roleId, ct), ct);
        var saved = await queries.FindRoleAsync(roleId, ct);
        return saved is null ? GenericErrors.NotFound : saved;
    }

    public async Task<Result> DeleteAsync(int roleId, CancellationToken ct = default)
    {
        if (currentUser.EmployeeId is not { } userId)
        {
            return AuthErrors.NotAuthenticated;
        }

        var existing = roleId > 0 ? await queries.FindRoleAsync(roleId, ct) : null;
        if (existing is null)
        {
            return GenericErrors.NotFound;
        }

        var members = await queries.GetRoleEmployeeIdsAsync(roleId, ct);
        bool deleted;
        try
        {
            deleted = await unitOfWork.ExecuteInTransactionAsync(
                async token =>
                {
                    var removed = await store.DeleteRoleAsync(roleId, token);
                    if (removed && members.Contains(userId))
                    {
                        await SecurityRules.EnsureKeepsUpdateAsync(store, userId, LegacyMenus.RoleMaster, Screen, token);
                    }

                    return removed;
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

        if (!deleted)
        {
            return GenericErrors.NotFound;
        }

        await cache.InvalidateEmployeesAsync(members, ct);
        return Result.Success();
    }

    private static RoleValues? Parse(IRoleRequest request, FieldErrors errors)
    {
        var name = SecurityRules.RequiredText(request.RoleName, nameof(IRoleRequest.RoleName), "Role Name", NameMaxLength, errors);
        var description = SecurityRules.OptionalText(request.RoleDesc, nameof(IRoleRequest.RoleDesc), DescriptionMaxLength, errors);
        var comments = SecurityRules.OptionalText(request.Comments, nameof(IRoleRequest.Comments), CommentsMaxLength, errors);
        var active = SecurityRules.Flag(request.ActiveInd, nameof(IRoleRequest.ActiveInd), errors);
        return name is null ? null : new RoleValues(name, description, comments, active);
    }

    private static Error Exists() =>
        ObjectValidator.Field(nameof(IRoleRequest.RoleName), SecurityRules.Format(ErrorMessages.SecurityRecordExists, "Role"));

    private static Error Duplicate() => ObjectValidator.Field(nameof(IRoleRequest.RoleName), ErrorMessages.SecurityDuplicateRecord);
}
