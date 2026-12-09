using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Acuative.InsideEdge.IntegrationTests;

/// <summary>
/// Routes, permissions and validation (before any database read) of the Maintain > System > Security screens: Role
/// Master, Menu Master, Operations Master, Role Permissions, Role Employee Association and Employee Role Details.
/// </summary>
[Collection(ApiCollection.Name)]
public sealed class SecurityScreenEndpointTests(ApiFactory factory)
{
    private IReadOnlyList<(string Pattern, IReadOnlyList<string> Methods, IReadOnlyList<string> Menus)> Endpoints(string prefix) =>
        factory.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Select(e => (
                Pattern: "/" + (e.RoutePattern.RawText ?? string.Empty).Trim('/'),
                Methods: (IReadOnlyList<string>)(e.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods.ToList() ?? []),
                Menus: (IReadOnlyList<string>)e.Metadata.GetOrderedMetadata<AuthorizationPolicy>()
                    .SelectMany(p => p.Requirements)
                    .Where(r => r.GetType().Name == "PermissionRequirement")
                    .Select(r => (string)r.GetType().GetProperty("MenuName")!.GetValue(r)!)
                    .ToList()))
            .Where(e => e.Pattern == prefix || e.Pattern.StartsWith(prefix + "/", StringComparison.Ordinal))
            .ToList();

    [Theory]
    [InlineData("/api/roles", LegacyMenus.RoleMaster, true)]
    [InlineData("/api/menus", LegacyMenus.MenuMaster, true)]
    [InlineData("/api/operations", LegacyMenus.OperationsMaster, true)]
    [InlineData("/api/role-permissions", LegacyMenus.AssignPermission, false)]
    [InlineData("/api/role-employee-association", LegacyMenus.RoleEmployeeAssociation, false)]
    [InlineData("/api/employee-role-details", LegacyMenus.EmployeeRoleDetails, false)]
    public void Every_route_needs_the_exact_legacy_menu_and_only_the_masters_delete(string prefix, string menu, bool deletes)
    {
        var endpoints = Endpoints(prefix);

        Assert.NotEmpty(endpoints);
        Assert.All(endpoints, e => Assert.Equal([menu], e.Menus));
        Assert.Equal(deletes, endpoints.Any(e => e.Methods.Contains("DELETE")));
    }

    [Fact]
    public void The_routes_of_each_screen_are_mapped()
    {
        var patterns = new[] { "/api/roles", "/api/menus", "/api/operations", "/api/role-permissions", "/api/role-employee-association", "/api/employee-role-details" }
            .SelectMany(Endpoints)
            .Select(e => e.Pattern)
            .ToHashSet(StringComparer.Ordinal);

        foreach (var route in new[]
        {
            "/api/roles/{roleId:int}",
            "/api/menus/{menuId:int}",
            "/api/menus/lookups/parents",
            "/api/operations/{operId:int}",
            "/api/operations/lookups/menus",
            "/api/role-permissions/roles",
            "/api/role-permissions/{roleId:int}",
            "/api/role-employee-association/roles",
            "/api/role-employee-association/{roleId:int}/employees",
            "/api/role-employee-association/lookups/employee-types",
            "/api/role-employee-association/lookups/employee-titles",
            "/api/employee-role-details/employees/search",
            "/api/employee-role-details/employees/{employeeId:int}",
            "/api/employee-role-details/roles/{roleId:int}/menus",
            "/api/employee-role-details/copy",
        })
        {
            Assert.Contains(route, patterns);
        }
    }

    [Fact]
    public async Task Invalid_masters_return_camel_case_field_errors_before_any_database_read()
    {
        var client = factory.CreateClientFor();

        var role = await client.PostAsJsonAsync("/api/roles", new { roleName = " ", roleDesc = new string('d', 101) });
        Assert.Equal(HttpStatusCode.BadRequest, role.StatusCode);
        var roleErrors = (await role.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
        Assert.Equal("Role Name is required.", roleErrors.GetProperty("roleName")[0].GetString());
        Assert.Equal("Use at most 100 characters.", roleErrors.GetProperty("roleDesc")[0].GetString());

        var menu = await client.PostAsJsonAsync("/api/menus", new { activeInd = "Q" });
        Assert.Equal(HttpStatusCode.BadRequest, menu.StatusCode);
        var menuErrors = (await menu.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
        Assert.Equal("Menu Name is required.", menuErrors.GetProperty("menuName")[0].GetString());
        Assert.Equal("Display Name is required.", menuErrors.GetProperty("displayMenuName")[0].GetString());
        Assert.Equal("Use Y or N.", menuErrors.GetProperty("activeInd")[0].GetString());

        var operation = await client.PostAsJsonAsync("/api/operations", new { });
        Assert.Equal(HttpStatusCode.BadRequest, operation.StatusCode);
        var operationErrors = (await operation.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
        Assert.Equal("Menu Name is required.", operationErrors.GetProperty("menuId")[0].GetString());
        Assert.Equal("Operation Name is required.", operationErrors.GetProperty("operName")[0].GetString());
    }

    [Fact]
    public async Task Bad_permission_and_assignment_saves_are_rejected_before_any_database_read()
    {
        var client = factory.CreateClientFor();

        var empty = await client.PutAsJsonAsync("/api/role-permissions/1", new { changes = Array.Empty<object>() });
        Assert.Equal(HttpStatusCode.BadRequest, empty.StatusCode);

        var bad = await client.PutAsJsonAsync("/api/role-permissions/1", new { changes = new[] { new { operId = 5, permission = "X", rowVersion = "AQ==" } } });
        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);
        Assert.Contains("Use U (update), V (view) or N (none).", await bad.Content.ReadAsStringAsync(), StringComparison.Ordinal);

        var members = await client.PutAsJsonAsync("/api/role-employee-association/1/employees", new { add = new[] { 8 }, remove = new[] { 8 } });
        Assert.Equal(HttpStatusCode.BadRequest, members.StatusCode);

        var filter = await client.GetAsync("/api/role-employee-association/1/employees?filterBy=zone&code=1");
        Assert.Equal(HttpStatusCode.BadRequest, filter.StatusCode);

        var copy = await client.PostAsJsonAsync("/api/employee-role-details/copy", new { fromEmployeeId = 7, toEmployeeId = 7 });
        Assert.Equal(HttpStatusCode.BadRequest, copy.StatusCode);
        Assert.Contains("Choose a different employee to copy the roles to.", await copy.Content.ReadAsStringAsync(), StringComparison.Ordinal);

        var employee = await client.GetAsync("/api/employee-role-details/employees/0");
        Assert.Equal(HttpStatusCode.BadRequest, employee.StatusCode);
    }

    [Theory]
    [InlineData("POST", "/api/roles")]
    [InlineData("PUT", "/api/roles/5")]
    [InlineData("DELETE", "/api/roles/5")]
    [InlineData("POST", "/api/menus")]
    [InlineData("PUT", "/api/menus/5")]
    [InlineData("DELETE", "/api/menus/5")]
    [InlineData("POST", "/api/operations")]
    [InlineData("PUT", "/api/operations/5")]
    [InlineData("DELETE", "/api/operations/5")]
    [InlineData("PUT", "/api/role-permissions/5")]
    [InlineData("PUT", "/api/role-employee-association/5/employees")]
    [InlineData("POST", "/api/employee-role-details/copy")]
    public async Task Writes_need_update_permission(string method, string url)
    {
        factory.Permissions.Level = PermissionLevel.View;
        try
        {
            using var request = new HttpRequestMessage(new HttpMethod(method), url);
            if (method is "POST" or "PUT")
            {
                request.Content = JsonContent.Create(new { });
            }

            var response = await factory.CreateClientFor().SendAsync(request);

            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }
        finally
        {
            factory.Permissions.Level = PermissionLevel.Update;
        }
    }

    [Theory]
    [InlineData("/api/roles")]
    [InlineData("/api/menus")]
    [InlineData("/api/operations")]
    [InlineData("/api/role-permissions/roles")]
    [InlineData("/api/role-employee-association/roles")]
    [InlineData("/api/employee-role-details/employees/search?lastName=do")]
    public async Task Reads_need_a_sign_in_and_a_permission(string url)
    {
        var anonymous = await factory.CreateClient().GetAsync(url);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);

        factory.Permissions.Level = PermissionLevel.None;
        try
        {
            var denied = await factory.CreateClientFor().GetAsync(url);
            Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        }
        finally
        {
            factory.Permissions.Level = PermissionLevel.Update;
        }
    }
}
