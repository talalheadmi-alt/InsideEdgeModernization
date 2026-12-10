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
/// Routes, permissions and validation (before any database read) of /api/shift-templates, the legacy Shift Template
/// screen (menu "EmpShiftTemplate"). Nothing here touches SQL Server.
/// </summary>
[Collection(ApiCollection.Name)]
public sealed class ShiftTemplateEndpointTests(ApiFactory factory)
{
    private const string Base = "/api/shift-templates";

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
            .Where(e => e.Pattern.StartsWith(Base, StringComparison.Ordinal))
            .ToList();

    private static object ValidRow(string startDate, string endDate) => new
    {
        startDate,
        endDate,
        recurrence = "MON",
        startTime = "08:00",
        endTime = "17:00",
        travelToHours = 1.5,
        travelFromHours = 1.5,
        travelMaxHours = 3,
        snapTimeHours = 2,
        costPerKm = 0.25,
        costPerHour = 25,
        costOvertime = 37.5,
        alternateTravelToHours = 1,
        overtimeHours = 2,
    };

    private static async Task<JsonElement> ErrorsOf(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
    }

    [Fact]
    public void The_routes_are_mapped_with_the_legacy_menu_and_no_delete()
    {
        var endpoints = Endpoints();
        var routes = endpoints.SelectMany(e => e.Methods.Select(m => $"{m} {e.Pattern}")).ToHashSet(StringComparer.Ordinal);

        foreach (var route in new[]
        {
            $"GET {Base}/technicians",
            $"GET {Base}/technicians/search",
            $"GET {Base}/technicians/{{employeeId:int}}",
            $"POST {Base}/technicians/{{employeeId:int}}/parameter",
            $"PUT {Base}/technicians/{{employeeId:int}}/parameter",
            $"POST {Base}/technicians/{{employeeId:int}}/templates",
            $"PUT {Base}/technicians/{{employeeId:int}}/templates/{{templateId:int}}",
            $"POST {Base}/technicians/{{employeeId:int}}/add-template",
            $"GET {Base}/lookups/recurrences",
        })
        {
            Assert.Contains(route, routes);
        }

        Assert.DoesNotContain(endpoints, e => e.Methods.Contains("DELETE"));
        Assert.All(endpoints, e =>
        {
            var permission = Assert.Single(e.Permissions);
            Assert.Equal((LegacyMenus.EmployeeShiftTemplate, (string?)null), (permission.Menu, permission.Operation));
            Assert.Equal(e.Methods.Contains("GET") ? PermissionLevel.View : PermissionLevel.Update, permission.Level);
        });
    }

    [Fact]
    public async Task The_technician_list_checks_its_filters_before_any_database_read()
    {
        var client = factory.CreateClientFor();

        var badId = await ErrorsOf(await client.GetAsync($"{Base}/technicians?employeeId=0"));
        Assert.Equal("Please enter a valid Employee Id.", badId.GetProperty("employeeId")[0].GetString());

        var badSort = await client.GetAsync($"{Base}/technicians?sortBy=password");
        Assert.Equal(HttpStatusCode.BadRequest, badSort.StatusCode);
        Assert.Equal("query.invalid_sort", (await badSort.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());

        var blank = await client.GetFromJsonAsync<JsonElement>($"{Base}/technicians/search?lastName=%20");
        Assert.Equal(0, blank.GetArrayLength());
    }

    [Fact]
    public async Task A_shift_parameter_with_bad_values_returns_the_legacy_messages_as_camel_case_field_errors()
    {
        var response = await factory.CreateClientFor().PostAsJsonAsync($"{Base}/technicians/7/parameter", new
        {
            travelFromHours = 0,
            travelToHours = -1,
            travelMaxHours = 25,
            alternateTravelToHours = 0,
            startTime = "17:00",
            endTime = "08:00",
            snapTimeHours = 0,
            overtimeHours = 0,
            costPerKm = 0,
            costPerHour = 0,
            costOvertime = 0,
            arsValidIndicator = "N",
        });

        var errors = await ErrorsOf(response);
        Assert.Equal("Travel To Hrs should be greater or equal to 0", errors.GetProperty("travelToHours")[0].GetString());
        Assert.Equal("Travel Max Hrs should be 24 or less.", errors.GetProperty("travelMaxHours")[0].GetString());
        Assert.Equal("End Time should be greater than Start Time", errors.GetProperty("endTime")[0].GetString());
    }

    [Fact]
    public async Task Changing_the_shift_parameter_needs_the_row_version()
    {
        var response = await factory.CreateClientFor().PutAsJsonAsync($"{Base}/technicians/7/parameter", new
        {
            travelFromHours = 0,
            travelToHours = 0,
            travelMaxHours = 0,
            alternateTravelToHours = 0,
            startTime = "08:00",
            endTime = "17:00",
            snapTimeHours = 0,
            overtimeHours = 0,
            costPerKm = 0,
            costPerHour = 0,
            costOvertime = 0,
            arsValidIndicator = "Y",
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("record.row_version_required", (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());
    }

    [Fact]
    public async Task A_new_template_row_cannot_start_before_today_and_a_change_needs_the_row_version()
    {
        var client = factory.CreateClientFor();

        var past = await ErrorsOf(await client.PostAsJsonAsync($"{Base}/technicians/7/templates", ValidRow("2020-01-06", "2020-01-31")));
        Assert.Equal("Scheduled Start Date cannot be less than today", past.GetProperty("startDate")[0].GetString());

        var noVersion = await client.PutAsJsonAsync($"{Base}/technicians/7/templates/3257", ValidRow("2020-01-06", "2020-01-31"));
        Assert.Equal(HttpStatusCode.BadRequest, noVersion.StatusCode);
        Assert.Equal("record.row_version_required", (await noVersion.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());
    }

    [Fact]
    public async Task Add_template_checks_the_dates_of_the_legacy_popup()
    {
        var client = factory.CreateClientFor();

        var missing = await ErrorsOf(await client.PostAsJsonAsync($"{Base}/technicians/7/add-template", new { }));
        Assert.Equal("Please enter Start Date", missing.GetProperty("startDate")[0].GetString());
        Assert.Equal("Please enter End Date", missing.GetProperty("endDate")[0].GetString());

        var backwards = await ErrorsOf(await client.PostAsJsonAsync($"{Base}/technicians/7/add-template", new { startDate = "2030-05-01", endDate = "2030-04-01" }));
        Assert.Equal("Please enter End Date > Start Date", backwards.GetProperty("endDate")[0].GetString());
    }

    [Theory]
    [InlineData("POST", "/api/shift-templates/technicians/7/parameter")]
    [InlineData("PUT", "/api/shift-templates/technicians/7/parameter")]
    [InlineData("POST", "/api/shift-templates/technicians/7/templates")]
    [InlineData("PUT", "/api/shift-templates/technicians/7/templates/11")]
    [InlineData("POST", "/api/shift-templates/technicians/7/add-template")]
    public async Task Writes_need_update_permission(string method, string url)
    {
        factory.Permissions.Level = PermissionLevel.View;
        try
        {
            using var request = new HttpRequestMessage(new HttpMethod(method), url) { Content = JsonContent.Create(new { }) };

            var response = await factory.CreateClientFor().SendAsync(request);

            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }
        finally
        {
            factory.Permissions.Level = PermissionLevel.Update;
        }
    }

    [Theory]
    [InlineData("/api/shift-templates/technicians")]
    [InlineData("/api/shift-templates/technicians/7")]
    [InlineData("/api/shift-templates/lookups/recurrences")]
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
