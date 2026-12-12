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
/// Menu Master (legacy Security\MenuMaster.cs, MenuComponent and usp_security_i_u_menu_operation). Menu Name (50) and
/// Display Name (50) are required, description 100; the parent is any menu or none. A menu name is unique ignoring case
/// and is also the name of the menu's own operation, so it may not be taken by an operation either (legacy message 1107
/// "Menu/Operation" on add, 60 on change). Adding creates the menu, its operation and 'N' for every role; a change
/// matches curr_timestamp and renames the operation; delete removes the menu, its operations and their permissions.
/// Added safety (the legacy screen had none): the parent cannot make a loop, a menu with sub-menus cannot be deleted,
/// the menu names the portal checks permissions by cannot be renamed, and a change that takes the signed-in user's own
/// Update on Menu Master away is rolled back.
/// </summary>
public sealed class MenuMasterService(
    IUnitOfWork unitOfWork,
    ISecurityQueries queries,
    ISecurityStore store,
    ICurrentUser currentUser,
    IPermissionCacheInvalidator cache) : IMenuMasterService
{
    public const int NameMaxLength = 50;
    public const int DescriptionMaxLength = 100;
    public const string Screen = "Menu Master";
    private const string ExistsLabel = "Menu/Operation";

    public Task<PagedResult<MenuMasterDto>> GetPageAsync(PageRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var page = request.Normalize();
        return queries.GetMenuPageAsync(page.Search, page.Page, page.PageSize, ct);
    }

    public async Task<Result<MenuMasterDto>> GetAsync(int menuId, CancellationToken ct = default)
    {
        var menu = menuId > 0 ? await queries.FindMenuAsync(menuId, ct) : null;
        return menu is null ? GenericErrors.NotFound : menu;
    }

    public Task<IReadOnlyList<MenuOption>> GetParentOptionsAsync(CancellationToken ct = default) => queries.GetMenuOptionsAsync(ct);

    public async Task<Result<MenuMasterDto>> CreateAsync(CreateMenuRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (currentUser.EmployeeId is not { } userId)
        {
            return AuthErrors.NotAuthenticated;
        }

        var parsed = await ParseAsync(request, null, ct);
        if (parsed.Error is not null)
        {
            return parsed.Error;
        }

        var values = parsed.Values!;
        if (await queries.MenuNameExistsAsync(values.MenuName, null, ct) || await queries.OperationNameExistsAsync(values.MenuName, null, ct))
        {
            return Exists();
        }

        int menuId;
        try
        {
            menuId = await unitOfWork.ExecuteInTransactionAsync(token => store.InsertMenuAsync(values, userId, token), ct: ct);
        }
        catch (DuplicateKeyException)
        {
            return Exists();
        }

        await cache.InvalidateMenusAsync(ct);
        var saved = await queries.FindMenuAsync(menuId, ct);
        return saved is null ? GenericErrors.NotFound : saved;
    }

    public async Task<Result<MenuMasterDto>> UpdateAsync(int menuId, UpdateMenuRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (currentUser.EmployeeId is not { } userId)
        {
            return AuthErrors.NotAuthenticated;
        }

        var existing = menuId > 0 ? await queries.FindMenuAsync(menuId, ct) : null;
        if (existing is null)
        {
            return GenericErrors.NotFound;
        }

        if (request.RowVersion is not { Length: > 0 })
        {
            return GenericErrors.RowVersionRequired;
        }

        var parsed = await ParseAsync(request, menuId, ct);
        if (parsed.Error is not null)
        {
            return parsed.Error;
        }

        var values = parsed.Values!;
        var renamed = !string.Equals(existing.MenuName.Trim(), values.MenuName, StringComparison.OrdinalIgnoreCase);
        if (renamed && SecurityRules.PortalMenuNames.Contains(existing.MenuName.Trim()))
        {
            return ObjectValidator.Field(nameof(IMenuMasterRequest.MenuName), ErrorMessages.MenuNameUsedByPortal);
        }

        if (await queries.MenuNameExistsAsync(values.MenuName, menuId, ct))
        {
            return ObjectValidator.Field(nameof(IMenuMasterRequest.MenuName), ErrorMessages.SecurityDuplicateRecord);
        }

        if (renamed && await queries.OperationNameExistsAsync(values.MenuName, null, ct))
        {
            return Exists();
        }

        try
        {
            await unitOfWork.ExecuteInTransactionAsync(
                async token =>
                {
                    await store.UpdateMenuAsync(menuId, values, request.RowVersion, userId, token);
                    await SecurityRules.EnsureKeepsUpdateAsync(store, userId, LegacyMenus.MenuMaster, Screen, token);
                },
                ct: ct);
        }
        catch (ConcurrencyConflictException)
        {
            return GenericErrors.ConcurrencyConflict;
        }
        catch (DuplicateKeyException)
        {
            return Exists();
        }
        catch (SelfLockoutException ex)
        {
            return SecurityRules.SelfLockout(ex.Screen);
        }

        await cache.InvalidateMenusAsync(ct);
        var saved = await queries.FindMenuAsync(menuId, ct);
        return saved is null ? GenericErrors.NotFound : saved;
    }

    public async Task<Result> DeleteAsync(int menuId, CancellationToken ct = default)
    {
        if (currentUser.EmployeeId is not { } userId)
        {
            return AuthErrors.NotAuthenticated;
        }

        var existing = menuId > 0 ? await queries.FindMenuAsync(menuId, ct) : null;
        if (existing is null)
        {
            return GenericErrors.NotFound;
        }

        if (existing.ChildCount > 0)
        {
            return ObjectValidator.Field(string.Empty, SecurityRules.Format(ErrorMessages.MenuHasChildren, existing.ChildCount));
        }

        try
        {
            await unitOfWork.ExecuteInTransactionAsync(
                async token =>
                {
                    await store.DeleteMenuAsync(menuId, userId, token);
                    await SecurityRules.EnsureKeepsUpdateAsync(store, userId, LegacyMenus.MenuMaster, Screen, token);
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

        await cache.InvalidateMenusAsync(ct);
        return Result.Success();
    }

    private async Task<ParsedMenu> ParseAsync(IMenuMasterRequest request, int? menuId, CancellationToken ct)
    {
        var errors = new FieldErrors();
        var name = SecurityRules.RequiredText(request.MenuName, nameof(IMenuMasterRequest.MenuName), "Menu Name", NameMaxLength, errors);
        var display = SecurityRules.RequiredText(request.DisplayMenuName, nameof(IMenuMasterRequest.DisplayMenuName), "Display Name", NameMaxLength, errors);
        var description = SecurityRules.OptionalText(request.MenuDesc, nameof(IMenuMasterRequest.MenuDesc), DescriptionMaxLength, errors);
        var active = SecurityRules.Flag(request.ActiveInd, nameof(IMenuMasterRequest.ActiveInd), errors);
        var displayed = SecurityRules.Flag(request.DisplayInd, nameof(IMenuMasterRequest.DisplayInd), errors);

        // No parent is a top-level menu; 0 means the same in the legacy rows.
        int? parentId = request.ParentMenuId is > 0 ? request.ParentMenuId : null;
        if (parentId is not null)
        {
            var menus = await queries.GetMenuOptionsAsync(ct);
            if (menus.All(m => m.MenuId != parentId))
            {
                errors.Add(nameof(IMenuMasterRequest.ParentMenuId), ErrorMessages.MenuParentNotFound);
            }
            else if (menuId is not null && MakesLoop(menus, menuId.Value, parentId.Value))
            {
                errors.Add(nameof(IMenuMasterRequest.ParentMenuId), ErrorMessages.MenuParentCycle);
            }
        }

        return errors.ToError() is { } invalid
            ? new ParsedMenu(null, invalid)
            : new ParsedMenu(new MenuValues(name!, description, display!, parentId, active, displayed), null);
    }

    /// <summary>True when the parent is the menu itself or one of its sub-menus (walking up from the parent reaches the menu).</summary>
    public static bool MakesLoop(IReadOnlyList<MenuOption> menus, int menuId, int parentId)
    {
        var parents = menus.ToDictionary(m => m.MenuId, m => m.ParentMenuId);
        var seen = new HashSet<int>();
        int? current = parentId;
        while (current is > 0 && seen.Add(current.Value))
        {
            if (current == menuId)
            {
                return true;
            }

            current = parents.GetValueOrDefault(current.Value);
        }

        return false;
    }

    private static Error Exists() =>
        ObjectValidator.Field(nameof(IMenuMasterRequest.MenuName), SecurityRules.Format(ErrorMessages.SecurityRecordExists, ExistsLabel));

    private sealed record ParsedMenu(MenuValues? Values, Error? Error);
}
