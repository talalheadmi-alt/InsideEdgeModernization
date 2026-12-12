using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Setup.Catalog;
using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using Acuative.InsideEdge.Application.Setup.Employees.Persistence;
using Acuative.InsideEdge.Application.Setup.Security.Contracts;
using Acuative.InsideEdge.Application.Setup.Security.Services;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.UnitTests.Application;

/// <summary>
/// The Maintain > System > Security screens (legacy RoleMaster, MenuMaster, OperationMaster, Operations,
/// RoleEmployeeAssociation and EmployeeRoleDetails) over an in-memory copy of the security tables.
/// </summary>
public sealed class SecurityServiceTests
{
    private const int Admin = 7;
    private const int AdminRole = 1;
    private const int ClerkRole = 2;

    private readonly FakeSecurityDb _db = new();
    private readonly RecordingInvalidator _cache = new();
    private readonly RollbackUnitOfWork _unitOfWork;

    public SecurityServiceTests()
    {
        _unitOfWork = new RollbackUnitOfWork(_db);
        _db.AddMenu(149, "System")
            .AddMenu(93, LegacyMenus.RoleMaster, 149)
            .AddMenu(63, LegacyMenus.MenuMaster, 149)
            .AddMenu(66, LegacyMenus.OperationsMaster, 149)
            .AddMenu(3, LegacyMenus.AssignPermission, 149)
            .AddMenu(92, LegacyMenus.RoleEmployeeAssociation, 149)
            .AddMenu(39, LegacyMenus.EmployeeRoleDetails, 149)
            .AddMenu(500, "Site Search")
            .AddOperation(5001, 500, "SiteDelete")
            .AddRole(AdminRole, "Administrator", "U")
            .AddRole(ClerkRole, "Clerk")
            .AddEmployee(Admin, "ADMIN, SYS")
            .AddEmployee(8, "DOE, JOHN", type: "OFFC", title: "CLK")
            .AddEmployee(9, "GONE, OLD", active: false)
            .Assign(AdminRole, Admin)
            .Assign(ClerkRole, 8);
    }

    private RoleService Roles(int? user = Admin) => new(_unitOfWork, _db, _db, new FakeCurrentUser(user), _cache);

    private MenuMasterService Menus() => new(_unitOfWork, _db, _db, new FakeCurrentUser(Admin), _cache);

    private OperationMasterService Operations() => new(_unitOfWork, _db, _db, new FakeCurrentUser(Admin), _cache);

    private RolePermissionService Permissions() => new(_unitOfWork, _db, _db, new FakeCurrentUser(Admin), _cache);

    private RoleEmployeeAssociationService RoleEmployees() => new(_unitOfWork, _db, _db, new NoEmployeeSearch(), new FakeCurrentUser(Admin), _cache);

    private EmployeeRoleDetailsService Details() => new(_unitOfWork, _db, _db, new NoEmployeeSearch(), new FakeCurrentUser(Admin), _cache);

    private static string[] Errors(Result result, string field) => result.Error.ValidationErrors![field];

    private static string[] Errors<T>(Result<T> result, string field) => result.Error.ValidationErrors![field];

    // ---- Lists (server-side pages) ----

    [Fact]
    public async Task The_role_list_is_paged_by_name_and_searched_by_id_name_or_description()
    {
        _db.AddRole(3, "Billing");

        var first = await Roles().GetPageAsync(new PageRequest { Page = 1, PageSize = 2 });
        Assert.Equal(3, first.TotalCount);
        Assert.Equal(["Administrator", "Billing"], first.Items.Select(r => r.RoleName));

        var second = await Roles().GetPageAsync(new PageRequest { Page = 2, PageSize = 2 });
        Assert.Equal(["Clerk"], second.Items.Select(r => r.RoleName));

        var byName = await Roles().GetPageAsync(new PageRequest { Search = "  cler " });
        Assert.Equal([ClerkRole], byName.Items.Select(r => r.RoleId));

        var byId = await Roles().GetPageAsync(new PageRequest { Search = "1" });
        Assert.Equal([AdminRole], byId.Items.Select(r => r.RoleId));
    }

    [Fact]
    public async Task A_page_out_of_range_is_clamped()
    {
        var page = await Menus().GetPageAsync(new PageRequest { Page = 0, PageSize = 100_000 });

        Assert.Equal(1, page.Page);
        Assert.Equal(PageRequest.MaxPageSize, page.PageSize);
        Assert.Equal(page.TotalCount, page.Items.Count);
    }

    [Fact]
    public async Task The_menu_list_is_searched_by_name_or_parent_name()
    {
        var byParent = await Menus().GetPageAsync(new PageRequest { Search = "system" });

        Assert.Contains(byParent.Items, m => m.MenuName == LegacyMenus.RoleMaster);
        Assert.Contains(byParent.Items, m => m.MenuName == "System");
        Assert.DoesNotContain(byParent.Items, m => m.MenuName == "Site Search");
    }

    [Fact]
    public async Task The_operation_list_leaves_out_the_menus_own_operations_unless_asked()
    {
        var withoutMenus = await Operations().GetPageAsync(new PageRequest(), includeMenuOperations: false);
        var withMenus = await Operations().GetPageAsync(new PageRequest(), includeMenuOperations: true);

        Assert.DoesNotContain(withoutMenus.Items, o => o.IsMenuOperation);
        Assert.Contains(withoutMenus.Items, o => o.OperName == "SiteDelete");
        Assert.True(withMenus.TotalCount >= withoutMenus.TotalCount);

        var search = await Operations().GetPageAsync(new PageRequest { Search = "sitedel" }, includeMenuOperations: true);
        Assert.Equal([5001], search.Items.Select(o => o.OperId));
    }

    // ---- Role Master ----

    [Fact]
    public async Task A_role_needs_a_name_of_at_most_50_characters_and_unique_ignoring_case()
    {
        var missing = await Roles().CreateAsync(new CreateRoleRequest { RoleDesc = new string('d', 101), ActiveInd = "X" });
        Assert.Equal(["Role Name is required."], Errors(missing, "RoleName"));
        Assert.Equal(["Use at most 100 characters."], Errors(missing, "RoleDesc"));
        Assert.Equal(["Use Y or N."], Errors(missing, "ActiveInd"));

        var duplicate = await Roles().CreateAsync(new CreateRoleRequest { RoleName = " administrator " });
        Assert.Equal(["This Role Already Exists."], Errors(duplicate, "RoleName"));
        Assert.Empty(_db.Writes);
    }

    [Fact]
    public async Task A_new_role_is_inactive_unless_checked_and_gets_none_on_every_operation()
    {
        var result = await Roles().CreateAsync(new CreateRoleRequest { RoleName = " Billing ", RoleDesc = " Billing team " });

        Assert.True(result.IsSuccess);
        Assert.Equal(("Billing", "Billing team", "N"), (result.Value.RoleName, result.Value.RoleDesc, result.Value.ActiveInd));
        var permissions = _db.Permissions.Where(p => p.RoleId == result.Value.RoleId).ToList();
        Assert.Equal(_db.Operations.Count, permissions.Count);
        Assert.All(permissions, p => Assert.Equal("N", p.Level));
    }

    [Fact]
    public async Task A_role_change_matches_the_row_version_and_keeps_names_unique()
    {
        var role = (await Roles().GetAsync(ClerkRole)).Value;

        Assert.Equal(GenericErrorsCodes.RowVersionRequired, (await Roles().UpdateAsync(ClerkRole, new UpdateRoleRequest { RoleName = "Clerks" })).Error.Code);

        var duplicate = await Roles().UpdateAsync(ClerkRole, new UpdateRoleRequest { RoleName = "ADMINISTRATOR", RowVersion = role.RowVersion });
        Assert.Equal(["Can not add duplicate record."], Errors(duplicate, "RoleName"));

        var saved = await Roles().UpdateAsync(ClerkRole, new UpdateRoleRequest { RoleName = "Clerks", ActiveInd = "Y", RowVersion = role.RowVersion });
        Assert.True(saved.IsSuccess);
        Assert.Equal([8], _cache.Employees);

        var stale = await Roles().UpdateAsync(ClerkRole, new UpdateRoleRequest { RoleName = "Clerks 2", RowVersion = role.RowVersion });
        Assert.Equal(GenericErrorsCodes.Concurrency, stale.Error.Code);
    }

    [Fact]
    public async Task Deleting_a_role_removes_its_permissions_and_assignments_like_the_legacy_screen()
    {
        var result = await Roles().DeleteAsync(ClerkRole);

        Assert.True(result.IsSuccess);
        Assert.DoesNotContain(_db.Roles, r => r.RoleId == ClerkRole);
        Assert.DoesNotContain(_db.Permissions, p => p.RoleId == ClerkRole);
        Assert.DoesNotContain(_db.RoleEmployees, r => r.RoleId == ClerkRole);
        Assert.Equal([8], _cache.Employees);
        Assert.Equal(GenericErrorsCodes.NotFound, (await Roles().DeleteAsync(ClerkRole)).Error.Code);
    }

    [Fact]
    public async Task Deleting_the_users_own_last_admin_role_is_rolled_back()
    {
        var result = await Roles().DeleteAsync(AdminRole);

        Assert.Equal("security.self_lockout", result.Error.Code);
        Assert.Contains("Role Master", Errors(result, string.Empty)[0], StringComparison.Ordinal);
        Assert.Contains(_db.Roles, r => r.RoleId == AdminRole);
        Assert.Contains((AdminRole, Admin), _db.RoleEmployees);
        Assert.Equal(1, _unitOfWork.Rollbacks);
        Assert.Empty(_cache.Employees);
    }

    // ---- Menu Master ----

    [Fact]
    public async Task A_menu_needs_names_and_may_not_take_an_operation_name()
    {
        var missing = await Menus().CreateAsync(new CreateMenuRequest());
        Assert.Equal(["Menu Name is required."], Errors(missing, "MenuName"));
        Assert.Equal(["Display Name is required."], Errors(missing, "DisplayMenuName"));

        var taken = await Menus().CreateAsync(new CreateMenuRequest { MenuName = "sitedelete", DisplayMenuName = "Delete" });
        Assert.Equal(["This Menu/Operation Already Exists."], Errors(taken, "MenuName"));

        var parent = await Menus().CreateAsync(new CreateMenuRequest { MenuName = "Trucks", DisplayMenuName = "Trucks", ParentMenuId = 9999 });
        Assert.Equal(["The parent menu does not exist."], Errors(parent, "ParentMenuId"));
    }

    [Fact]
    public async Task Adding_a_menu_creates_its_operation_and_drops_the_cached_menus()
    {
        var result = await Menus().CreateAsync(new CreateMenuRequest { MenuName = "Trucks", DisplayMenuName = "&Trucks", ParentMenuId = 0, ActiveInd = "Y", DisplayInd = "Y" });

        Assert.True(result.IsSuccess);
        Assert.Null(result.Value.ParentMenuId);
        Assert.Contains(_db.Operations, o => o.MenuId == result.Value.MenuId && o.Name == "Trucks");
        Assert.Equal(1, _cache.Menus);
    }

    [Fact]
    public async Task A_menu_cannot_sit_under_itself_or_its_sub_menus()
    {
        var system = (await Menus().GetAsync(149)).Value;

        var self = await Menus().UpdateAsync(149, new UpdateMenuRequest { MenuName = "System", DisplayMenuName = "System", ParentMenuId = 149, RowVersion = system.RowVersion });
        var child = await Menus().UpdateAsync(149, new UpdateMenuRequest { MenuName = "System", DisplayMenuName = "System", ParentMenuId = 93, RowVersion = system.RowVersion });

        Assert.Equal(["A menu cannot be its own parent or sit under one of its own sub-menus."], Errors(self, "ParentMenuId"));
        Assert.Equal(["A menu cannot be its own parent or sit under one of its own sub-menus."], Errors(child, "ParentMenuId"));
        Assert.True(MenuMasterService.MakesLoop([new() { MenuId = 1, ParentMenuId = 2 }, new() { MenuId = 2, ParentMenuId = 1 }], 3, 1) is false);
    }

    [Fact]
    public async Task The_menus_the_portal_checks_cannot_be_renamed_and_a_menu_with_sub_menus_cannot_be_deleted()
    {
        var roleMaster = (await Menus().GetAsync(93)).Value;
        var renamed = await Menus().UpdateAsync(93, new UpdateMenuRequest { MenuName = "Roles", DisplayMenuName = "Roles", ParentMenuId = 149, RowVersion = roleMaster.RowVersion });
        Assert.Equal(["The web portal checks permissions by this menu name, so it cannot be renamed."], Errors(renamed, "MenuName"));

        var deleted = await Menus().DeleteAsync(149);
        Assert.Equal(["This menu has 6 sub-menus. Move or delete them first."], Errors(deleted, string.Empty));

        var sites = (await Menus().GetAsync(500)).Value;
        var ok = await Menus().UpdateAsync(500, new UpdateMenuRequest { MenuName = "Site List", DisplayMenuName = "Sites", ActiveInd = "Y", DisplayInd = "Y", RowVersion = sites.RowVersion });
        Assert.True(ok.IsSuccess);
        Assert.Contains(_db.Operations, o => o.MenuId == 500 && o.Name == "Site List");
        Assert.True((await Menus().DeleteAsync(500)).IsSuccess);
        Assert.DoesNotContain(_db.Operations, o => o.MenuId == 500);
        Assert.Equal(2, _cache.Menus);
    }

    // ---- Operations Master ----

    [Fact]
    public async Task The_menus_own_operation_only_changes_its_active_flag()
    {
        var own = (await Operations().GetAsync(5000)).Value;
        Assert.True(own.IsMenuOperation);

        var renamed = await Operations().UpdateAsync(5000, new UpdateOperationRequest { MenuId = 500, OperName = "Other", ActiveInd = "Y", RowVersion = own.RowVersion });
        Assert.Equal("validation.failed", renamed.Error.Code);
        Assert.Equal("validation.failed", (await Operations().DeleteAsync(5000)).Error.Code);

        var deactivated = await Operations().UpdateAsync(5000, new UpdateOperationRequest { MenuId = 500, OperName = "SITE SEARCH", ActiveInd = "N", RowVersion = own.RowVersion });
        Assert.True(deactivated.IsSuccess);
        Assert.Equal(1, _cache.AllPermissions);
    }

    [Fact]
    public async Task Operations_are_added_changed_and_deleted_with_unique_names()
    {
        var missing = await Operations().CreateAsync(new CreateOperationRequest());
        Assert.Equal(["Menu Name is required."], Errors(missing, "MenuId"));
        Assert.Equal(["Operation Name is required."], Errors(missing, "OperName"));

        var duplicate = await Operations().CreateAsync(new CreateOperationRequest { MenuId = 500, OperName = "SITEDELETE" });
        Assert.Equal(["This Operation Already Exists."], Errors(duplicate, "OperName"));

        var created = await Operations().CreateAsync(new CreateOperationRequest { MenuId = 500, OperName = "SiteMerge", ActiveInd = "Y" });
        Assert.True(created.IsSuccess);
        Assert.Equal(2, _db.Permissions.Count(p => p.OperId == created.Value.OperId));

        Assert.True((await Operations().DeleteAsync(created.Value.OperId)).IsSuccess);
        Assert.DoesNotContain(_db.Permissions, p => p.OperId == created.Value.OperId);
    }

    // ---- Role Permissions ----

    [Fact]
    public async Task The_role_screen_lists_menu_permissions_and_the_other_operations()
    {
        var result = await Permissions().GetAsync(ClerkRole);

        Assert.True(result.IsSuccess);
        Assert.Equal(_db.Menus.Count, result.Value.Menus.Count);
        Assert.Equal(_db.Menus.Select(m => m.Name).Order(StringComparer.OrdinalIgnoreCase), result.Value.Menus.Select(m => m.MenuName));
        Assert.Equal(["SiteDelete"], result.Value.Operations.Select(o => o.OperName));
        Assert.Equal(GenericErrorsCodes.NotFound, (await Permissions().GetAsync(99)).Error.Code);
    }

    [Fact]
    public async Task Permission_changes_are_checked_then_saved_together_and_drop_the_members_cache()
    {
        var invalid = await Permissions().SaveAsync(ClerkRole, new SaveRolePermissionsRequest
        {
            Changes = [new() { OperId = 5001, Permission = "X", RowVersion = [1] }, new() { OperId = 5001, Permission = "U", RowVersion = [1] }]
        });
        Assert.Equal(["Use U (update), V (view) or N (none)."], Errors(invalid, "Changes[0].Permission"));
        Assert.Equal(["Operation 5001 is listed more than once."], Errors(invalid, "Changes"));

        var saved = await Permissions().SaveAsync(ClerkRole, new SaveRolePermissionsRequest
        {
            Changes = [new() { OperId = 5001, Permission = "v", RowVersion = _db.VersionOf(ClerkRole, 5001) }, new() { OperId = 5000, Permission = "U", RowVersion = _db.VersionOf(ClerkRole, 5000) }]
        });
        Assert.True(saved.IsSuccess);
        Assert.Equal(2, saved.Value.Updated);
        Assert.Equal("V", _db.Permissions.Single(p => p.RoleId == ClerkRole && p.OperId == 5001).Level);
        Assert.Equal([8], _cache.Employees);
    }

    [Fact]
    public async Task A_stale_permission_rolls_the_whole_save_back()
    {
        var result = await Permissions().SaveAsync(ClerkRole, new SaveRolePermissionsRequest
        {
            Changes = [new() { OperId = 5000, Permission = "U", RowVersion = _db.VersionOf(ClerkRole, 5000) }, new() { OperId = 5001, Permission = "U", RowVersion = [9, 9] }]
        });

        Assert.Equal(GenericErrorsCodes.Concurrency, result.Error.Code);
        Assert.Equal("N", _db.Permissions.Single(p => p.RoleId == ClerkRole && p.OperId == 5000).Level);
    }

    [Fact]
    public async Task Removing_the_users_own_update_on_role_permissions_is_rolled_back()
    {
        var result = await Permissions().SaveAsync(AdminRole, new SaveRolePermissionsRequest
        {
            Changes = [new() { OperId = 30, Permission = "V", RowVersion = _db.VersionOf(AdminRole, 30) }]
        });

        Assert.Equal("security.self_lockout", result.Error.Code);
        Assert.Equal("U", _db.Permissions.Single(p => p.RoleId == AdminRole && p.OperId == 30).Level);
        Assert.Empty(_cache.Employees);
    }

    // ---- Role Employee Association ----

    [Fact]
    public async Task The_role_lists_its_members_and_the_active_employees_not_in_it_by_type_or_title()
    {
        var all = await RoleEmployees().GetEmployeesAsync(ClerkRole, null, null);
        Assert.Equal([8], all.Value.Members.Select(m => m.EmployeeId));
        Assert.Equal([Admin], all.Value.Available.Select(m => m.EmployeeId));

        var byType = await RoleEmployees().GetEmployeesAsync(AdminRole, "TYPE", "offc");
        Assert.Equal([8], byType.Value.Available.Select(m => m.EmployeeId));

        Assert.Equal("validation.failed", (await RoleEmployees().GetEmployeesAsync(AdminRole, "zone", "1")).Error.Code);
        Assert.Equal("validation.failed", (await RoleEmployees().GetEmployeesAsync(AdminRole, "title", null)).Error.Code);
    }

    [Fact]
    public async Task Saving_adds_active_employees_and_removes_members_together()
    {
        Assert.Equal(["Employee 9 does not exist or is not active."], Errors(await RoleEmployees().SaveAsync(ClerkRole, new SaveRoleEmployeesRequest { Add = [9] }), "Add"));
        Assert.Equal(["Employee 8 cannot be added and removed in the same save."], Errors(await RoleEmployees().SaveAsync(ClerkRole, new SaveRoleEmployeesRequest { Add = [8], Remove = [8] }), "Remove"));
        Assert.Equal(["There are no changes to save."], Errors(await RoleEmployees().SaveAsync(ClerkRole, new SaveRoleEmployeesRequest()), "Add"));

        var result = await RoleEmployees().SaveAsync(ClerkRole, new SaveRoleEmployeesRequest { Add = [Admin], Remove = [8] });

        Assert.Equal(new SaveRoleEmployeesResult(1, 1), result.Value);
        Assert.Contains((ClerkRole, Admin), _db.RoleEmployees);
        Assert.DoesNotContain((ClerkRole, 8), _db.RoleEmployees);
        Assert.Equal([Admin, 8], _cache.Employees);
    }

    [Fact]
    public async Task Removing_yourself_from_your_only_admin_role_is_rolled_back()
    {
        var result = await RoleEmployees().SaveAsync(AdminRole, new SaveRoleEmployeesRequest { Remove = [Admin] });

        Assert.Equal("security.self_lockout", result.Error.Code);
        Assert.Contains((AdminRole, Admin), _db.RoleEmployees);
    }

    // ---- Employee Role Details ----

    [Fact]
    public async Task The_employee_shows_its_roles_and_a_role_its_menu_permissions()
    {
        var employee = await Details().GetEmployeeAsync(Admin);
        Assert.Equal(["Administrator"], employee.Value.Roles.Select(r => r.RoleName));
        Assert.Equal(["Please enter a valid Employee Id."], Errors(await Details().GetEmployeeAsync(404), "EmployeeId"));

        var menus = await Details().GetRoleMenusAsync(AdminRole);
        Assert.Contains(menus.Value, m => m.MenuName == LegacyMenus.RoleMaster && m.Permission == "U" && m.ParentMenuId == 149);
    }

    [Fact]
    public async Task Copy_adds_the_roles_the_target_does_not_have_and_removes_nothing()
    {
        _db.Assign(ClerkRole, Admin);

        var result = await Details().CopyRolesAsync(new CopyEmployeeRolesRequest { FromEmployeeId = Admin, ToEmployeeId = 8 });

        Assert.Equal(new CopyEmployeeRolesResult(8, 1, 1), result.Value);
        Assert.Contains((AdminRole, 8), _db.RoleEmployees);
        Assert.Equal([8], _cache.Employees);
    }

    [Fact]
    public async Task Copy_needs_two_different_employees_and_roles_to_copy()
    {
        Assert.Equal(["Enter Value for Employee to be updated."], Errors(await Details().CopyRolesAsync(new CopyEmployeeRolesRequest { FromEmployeeId = Admin }), "ToEmployeeId"));
        Assert.Equal(["Choose a different employee to copy the roles to."], Errors(await Details().CopyRolesAsync(new CopyEmployeeRolesRequest { FromEmployeeId = 8, ToEmployeeId = 8 }), "ToEmployeeId"));
        Assert.Equal(["This Employee have not been assigned a role yet."], Errors(await Details().CopyRolesAsync(new CopyEmployeeRolesRequest { FromEmployeeId = 9, ToEmployeeId = 8 }), "FromEmployeeId"));
    }

    // ---- Cache and menus ----

    [Fact]
    public async Task The_invalidator_drops_the_employee_keys_or_the_permission_and_menu_tags()
    {
        var cache = new RecordingCache();
        var invalidator = new PermissionCacheInvalidator(cache);

        await invalidator.InvalidateEmployeesAsync([7, 8, 7]);
        await invalidator.InvalidateAllPermissionsAsync();
        await invalidator.InvalidateMenusAsync();

        Assert.Equal(["permissions:7", "permissions:8"], cache.Removed);
        Assert.Equal(["permissions", "menus", "permissions"], cache.RemovedTags);
        Assert.Equal(PermissionService.CacheTag, PermissionCache.PermissionTag);
    }

    [Theory]
    [InlineData("Role Master", "roles")]
    [InlineData("Menu Master", "menus")]
    [InlineData("Operations Master", "operations")]
    [InlineData("Assign Permission", "role-permissions")]
    [InlineData("Role Employee Association", "role-employee-association")]
    [InlineData("Employee Role Details", "employee-role-details")]
    public void The_security_menus_open_their_screens(string menu, string route) =>
        Assert.Equal(route, SetupCatalog.RouteForMenu(menu));

    [Fact]
    public async Task Writes_need_a_signed_in_user()
    {
        Assert.Equal(AuthErrors.NotAuthenticated, (await Roles(user: null).CreateAsync(new CreateRoleRequest { RoleName = "X" })).Error);
        Assert.Empty(_db.Writes);
    }

    private static class GenericErrorsCodes
    {
        public const string NotFound = "record.not_found";
        public const string Concurrency = "record.concurrency_conflict";
        public const string RowVersionRequired = "record.row_version_required";
    }

    private sealed class NoEmployeeSearch : IEmployeeSearchQueries
    {
        public Task<IReadOnlyList<EmployeeSearchResult>> SearchByLastNameAsync(string lastNamePrefix, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<EmployeeSearchResult>>([]);

        public Task<IReadOnlyList<EmployeeTypeOption>> GetEmployeeTypesAsync(CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<EmployeeTypeOption>>([]);

        public Task<IReadOnlyList<RegionOption>> GetRegionsAsync(CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<RegionOption>>([]);

        public Task<IReadOnlyList<DispatchZoneOption>> GetDispatchZonesAsync(CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<DispatchZoneOption>>([]);
    }
}
