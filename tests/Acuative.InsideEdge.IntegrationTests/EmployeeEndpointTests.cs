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

/// <summary>Routes, permissions and validation of /api/employees (legacy Employee form) that need no database.</summary>
[Collection(ApiCollection.Name)]
public sealed class EmployeeEndpointTests(ApiFactory factory)
{
    private sealed record Mapped(string Pattern, IReadOnlyList<string> Methods, IReadOnlyList<(string Menu, string? Operation, PermissionLevel Level)> Permissions);

    private IReadOnlyList<Mapped> Endpoints() =>
        factory.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Select(e => new Mapped(
                "/" + (e.RoutePattern.RawText ?? string.Empty).Trim('/'),
                e.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods.ToList() ?? [],
                e.Metadata.GetOrderedMetadata<AuthorizationPolicy>()
                    .SelectMany(p => p.Requirements)
                    .Where(r => r.GetType().Name == "PermissionRequirement")
                    .Select(r => (
                        (string)r.GetType().GetProperty("MenuName")!.GetValue(r)!,
                        (string?)r.GetType().GetProperty("OperationName")!.GetValue(r),
                        (PermissionLevel)r.GetType().GetProperty("MinimumLevel")!.GetValue(r)!))
                    .ToList()))
            .Where(e => e.Pattern.StartsWith("/api/employees", StringComparison.Ordinal))
            .ToList();

    [Fact]
    public void Every_route_needs_the_employee_menu_view_to_read_and_update_to_write_and_an_employee_has_no_delete()
    {
        var endpoints = Endpoints();

        Assert.NotEmpty(endpoints);
        Assert.DoesNotContain(endpoints, e => e.Pattern == "/api/employees/{employeeId:int}" && e.Methods.Contains("DELETE"));
        foreach (var endpoint in endpoints)
        {
            var permission = Assert.Single(endpoint.Permissions);
            Assert.Equal(LegacyMenus.Employee, permission.Menu);
            Assert.Null(permission.Operation);
            Assert.Equal(endpoint.Methods.Contains("GET") ? PermissionLevel.View : PermissionLevel.Update, permission.Level);
        }
    }

    [Fact]
    public void The_tabs_history_password_and_lookups_have_their_routes()
    {
        var routes = Endpoints().SelectMany(e => e.Methods.Select(m => $"{m} {e.Pattern}")).ToHashSet(StringComparer.Ordinal);

        Assert.Contains("GET /api/employees", routes);
        Assert.Contains("POST /api/employees", routes);
        Assert.Contains("PUT /api/employees/{employeeId:int}", routes);
        Assert.Contains("GET /api/employees/{employeeId:int}/history", routes);
        Assert.Contains("POST /api/employees/{employeeId:int}/reset-password", routes);
        Assert.Contains("GET /api/employees/{employeeId:int}/phones", routes);
        Assert.Contains("DELETE /api/employees/{employeeId:int}/phones/{phoneId:int}", routes);
        Assert.Contains("PUT /api/employees/{employeeId:int}/skills/{skillCode}", routes);
        Assert.Contains("DELETE /api/employees/{employeeId:int}/skills/{skillCode}", routes);
        Assert.Contains("POST /api/employees/{employeeId:int}/credit-cards", routes);
        Assert.Contains("DELETE /api/employees/{employeeId:int}/credit-cards/{typeCode}", routes);
        foreach (var lookup in new[]
                 {
                     "employee-types", "employment-types", "titles", "departments", "offices", "regions", "dispatch-zones", "gps-sources",
                     "reason-codes", "reports-to", "countries", "states", "phone-types", "carriers", "skills", "proficiencies", "credit-card-types"
                 })
        {
            Assert.Contains($"GET /api/employees/lookups/{lookup}", routes);
        }
    }

    [Fact]
    public async Task A_new_employee_without_its_required_fields_returns_camel_case_errors_with_the_legacy_captions()
    {
        factory.Permissions.Level = PermissionLevel.Update;
        var response = await factory.CreateClientFor().PostAsJsonAsync("/api/employees", new { lastName = " ", lanId = "a@b", activeIndicator = "X" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("validation.failed", json.GetProperty("code").GetString());
        var errors = json.GetProperty("errors");
        Assert.Equal("Last Name is required.", errors.GetProperty("lastName")[0].GetString());
        Assert.Equal("First Name is required.", errors.GetProperty("firstName")[0].GetString());
        Assert.Equal("Employee Type is required.", errors.GetProperty("employeeTypeCode")[0].GetString());
        Assert.Equal("Employment Type is required.", errors.GetProperty("employmentTypeCode")[0].GetString());
        Assert.Equal("Office is required.", errors.GetProperty("officeCode")[0].GetString());
        Assert.Equal("Country is required.", errors.GetProperty("country")[0].GetString());
        Assert.Equal("Hire Date is required.", errors.GetProperty("hireDate")[0].GetString());
        Assert.Equal("Use Y or N.", errors.GetProperty("activeIndicator")[0].GetString());
        Assert.StartsWith("The LAN ID can contain", errors.GetProperty("lanId")[0].GetString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task An_update_without_the_row_version_is_rejected_before_any_read()
    {
        factory.Permissions.Level = PermissionLevel.Update;
        var response = await factory.CreateClientFor().PutAsJsonAsync("/api/employees/7", new
        {
            lastName = "DOE",
            firstName = "JOHN",
            employeeTypeCode = "TECH",
            employmentTypeCode = "FT",
            officeCode = "FS",
            country = "US"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("record.row_version_required", json.GetProperty("code").GetString());
    }

    [Fact]
    public async Task The_search_rejects_an_unknown_sort_column_and_an_invalid_employee_id()
    {
        factory.Permissions.Level = PermissionLevel.View;
        var response = await factory.CreateClientFor().GetAsync("/api/employees?sortBy=webPw&employeeId=0");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
        Assert.Equal("Sort by one of the columns of the employee list.", errors.GetProperty("sortBy")[0].GetString());
        Assert.Equal("Enter a valid Employee ID.", errors.GetProperty("employeeId")[0].GetString());
    }

    [Fact]
    public async Task Removing_a_skill_or_a_credit_card_needs_the_row_version_in_if_match()
    {
        factory.Permissions.Level = PermissionLevel.Update;
        var client = factory.CreateClientFor();

        var skill = await client.DeleteAsync("/api/employees/7/skills/ELE");
        var card = await client.DeleteAsync("/api/employees/7/credit-cards/MC");

        Assert.Equal(HttpStatusCode.BadRequest, skill.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, card.StatusCode);
        Assert.Equal("record.row_version_required", (await skill.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());
    }

    [Fact]
    public async Task Writing_needs_update_and_reading_needs_view()
    {
        factory.Permissions.Level = PermissionLevel.View;
        var client = factory.CreateClientFor();
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync("/api/employees", new { lastName = "DOE" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsync("/api/employees/7/reset-password", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.DeleteAsync("/api/employees/7/phones/1")).StatusCode);

        factory.Permissions.Level = PermissionLevel.None;
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/employees?lastName=doe")).StatusCode);
        factory.Permissions.Level = PermissionLevel.Update;
    }
}
