using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Acuative.InsideEdge.Domain.Identity;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Acuative.InsideEdge.IntegrationTests;

/// <summary>
/// Routes, permissions and validation (before any database read) of the Employee Phone Numbers, Employee Skill
/// Assignment and Employee Login Activity screens. Nothing here touches SQL Server.
/// </summary>
[Collection(ApiCollection.Name)]
public sealed class EmployeeScreenEndpointTests(ApiFactory factory)
{
    private HashSet<string> Patterns(params string[] prefixes) =>
        factory.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Select(e => "/" + (e.RoutePattern.RawText ?? string.Empty).Trim('/'))
            .Where(pattern => prefixes.Any(prefix => pattern == prefix || pattern.StartsWith(prefix + "/", StringComparison.Ordinal)))
            .ToHashSet(StringComparer.Ordinal);

    [Fact]
    public void The_routes_of_each_screen_are_mapped()
    {
        var patterns = Patterns("/api/employee-phone-numbers", "/api/employee-skill-assignment", "/api/employee-login-activity");

        foreach (var route in new[]
        {
            "/api/employee-phone-numbers",
            "/api/employee-phone-numbers/employees/search",
            "/api/employee-phone-numbers/{employeeId:int}/phones",
            "/api/employee-phone-numbers/{employeeId:int}/phones/{phoneId:int}",
            "/api/employee-phone-numbers/lookups/employee-types",
            "/api/employee-phone-numbers/lookups/regions",
            "/api/employee-phone-numbers/lookups/phone-types",
            "/api/employee-phone-numbers/lookups/carriers",
            "/api/employee-skill-assignment/assignments",
            "/api/employee-skill-assignment/candidates",
            "/api/employee-skill-assignment/employees/search",
            "/api/employee-skill-assignment/employees/{employeeId:int}",
            "/api/employee-skill-assignment/lookups/skills",
            "/api/employee-skill-assignment/lookups/proficiencies",
            "/api/employee-skill-assignment/lookups/employee-types",
            "/api/employee-skill-assignment/lookups/regions",
            "/api/employee-skill-assignment/lookups/dispatch-zones",
            "/api/employee-login-activity",
            "/api/employee-login-activity/employees/search",
            "/api/employee-login-activity/employees/{employeeId:int}",
            "/api/employee-login-activity/employees/{employeeId:int}/reset-password",
            "/api/employee-login-activity/lookups/activity-types",
        })
        {
            Assert.Contains(route, patterns);
        }
    }

    [Fact]
    public async Task The_proficiencies_and_activity_types_are_the_legacy_lists()
    {
        var client = factory.CreateClientFor();

        var proficiencies = await client.GetFromJsonAsync<JsonElement>("/api/employee-skill-assignment/lookups/proficiencies");
        Assert.Equal(["0.5", "1.0", "1.5", "2.0", "2.5", "3.0"], proficiencies.EnumerateArray().Select(e => e.GetProperty("label").GetString()));

        var types = await client.GetFromJsonAsync<JsonElement>("/api/employee-login-activity/lookups/activity-types");
        Assert.Equal(["ALL", "CP", "FP", "SL", "FL", "RP"], types.EnumerateArray().Select(e => e.GetProperty("code").GetString()));
        Assert.Equal("Reset Password by Admin", types[5].GetProperty("description").GetString());
    }

    [Fact]
    public async Task An_empty_save_of_skills_is_rejected_before_any_database_read()
    {
        var response = await factory.CreateClientFor().PutAsJsonAsync("/api/employee-skill-assignment/assignments", new { changes = Array.Empty<object>() });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
        Assert.Equal("There are no changes to save.", errors.GetProperty("changes")[0].GetString());
    }

    [Fact]
    public async Task A_skill_change_with_bad_values_returns_camel_case_field_errors()
    {
        var response = await factory.CreateClientFor().PutAsJsonAsync(
            "/api/employee-skill-assignment/assignments",
            new { changes = new[] { new { mode = "A", employeeId = 7, skillCode = "W1", proficiency = 9.5, startDate = "2026-05-02", endDate = "2026-05-01" } } });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
        Assert.Equal("Select a proficiency of 0.5, 1.0, 1.5, 2.0, 2.5 or 3.0.", errors.GetProperty("changes[0].Proficiency")[0].GetString());
        Assert.Equal("End Date should be greater than Start Date.", errors.GetProperty("changes[0].EndDate")[0].GetString());
    }

    [Fact]
    public async Task The_candidates_need_a_skill()
    {
        var response = await factory.CreateClientFor().GetAsync("/api/employee-skill-assignment/candidates");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
        Assert.Equal("Employee Skill is required.", errors.GetProperty("skillCode")[0].GetString());
    }

    [Fact]
    public async Task The_login_activity_search_checks_its_filters_before_any_database_read()
    {
        var client = factory.CreateClientFor();

        var bad = await client.GetAsync("/api/employee-login-activity?employeeId=0&activityType=XX");
        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);
        var badErrors = (await bad.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
        Assert.Equal("Please enter a valid Employee Id.", badErrors.GetProperty("employeeId")[0].GetString());
        Assert.Equal("Select a value from the list.", badErrors.GetProperty("activityType")[0].GetString());

        var half = await client.GetAsync("/api/employee-login-activity?startDate=2026-01-01");
        Assert.Equal(HttpStatusCode.BadRequest, half.StatusCode);
        var halfErrors = (await half.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
        Assert.Equal("Invalid End Date", halfErrors.GetProperty("endDate")[0].GetString());

        var wide = await client.GetAsync("/api/employee-login-activity?startDate=2020-01-01&endDate=2026-01-01");
        Assert.Equal(HttpStatusCode.BadRequest, wide.StatusCode);
    }

    [Fact]
    public async Task Resetting_the_password_of_an_unknown_employee_is_rejected_before_any_database_read()
    {
        var response = await factory.CreateClientFor().PostAsync("/api/employee-login-activity/employees/0/reset-password", null);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("Employee Id is not valid", body, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("POST", "/api/employee-phone-numbers/7/phones")]
    [InlineData("PUT", "/api/employee-phone-numbers/7/phones/11")]
    [InlineData("DELETE", "/api/employee-phone-numbers/7/phones/11")]
    [InlineData("PUT", "/api/employee-skill-assignment/assignments")]
    [InlineData("POST", "/api/employee-login-activity/employees/7/reset-password")]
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

    [Fact]
    public async Task Business_data_writes_need_update_and_reads_a_sign_in_and_a_permission()
    {
        var anonymous = await factory.CreateClient().GetAsync("/api/business-data");
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);

        factory.Permissions.Level = PermissionLevel.View;
        try
        {
            var save = await factory.CreateClientFor().PutAsJsonAsync("/api/business-data/CLNINVFREQ", new { rows = Array.Empty<object>() });
            Assert.Equal(HttpStatusCode.Forbidden, save.StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await factory.CreateClientFor().GetAsync("/api/business-data")).StatusCode);
            var delete = await factory.CreateClientFor().DeleteAsync("/api/business-data/CLNINVFREQ");
            Assert.True(delete.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.MethodNotAllowed, delete.StatusCode.ToString());
        }
        finally
        {
            factory.Permissions.Level = PermissionLevel.Update;
        }
    }

    [Theory]
    [InlineData("/api/employee-phone-numbers")]
    [InlineData("/api/employee-skill-assignment/assignments")]
    [InlineData("/api/employee-login-activity")]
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
