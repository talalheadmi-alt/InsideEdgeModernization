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
/// Routes, permissions and validation (before any database read) of /api/utilities, the legacy Utilities menu:
/// Export Invoices, Mass Update Labor Comments, Payroll Export, Calculate Sales Commission, Shipment Tracking and
/// Site Utility. Nothing here touches SQL Server or a carrier.
/// </summary>
[Collection(ApiCollection.Name)]
public sealed class UtilitiesEndpointTests
{
    private const string Base = "/api/utilities";

    private readonly ApiFactory factory;

    /// <summary>Other test classes leave the shared fake permission level changed; every test here starts with Update.</summary>
    public UtilitiesEndpointTests(ApiFactory factory)
    {
        this.factory = factory;
        factory.Permissions.Level = PermissionLevel.Update;
    }

    private sealed record Mapped(string Pattern, IReadOnlyList<string> Methods, IReadOnlyList<(string Menu, PermissionLevel Level)> Permissions);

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
                        (PermissionLevel)r.GetType().GetProperty("MinimumLevel")!.GetValue(r)!))
                    .ToList()))
            .Where(e => e.Pattern.StartsWith(Base, StringComparison.Ordinal))
            .ToList();

    private static async Task<JsonElement> ErrorsOf(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
    }

    public static TheoryData<string, string, string, PermissionLevel> Routes => new()
    {
        { "POST", $"{Base}/export-invoices", LegacyMenus.UtilityExportInvoices, PermissionLevel.Update },
        { "GET", $"{Base}/labor-comments/statuses", LegacyMenus.UtilityLaborComments, PermissionLevel.View },
        { "GET", $"{Base}/labor-comments/comment-types", LegacyMenus.UtilityLaborComments, PermissionLevel.View },
        { "GET", $"{Base}/labor-comments/service-types", LegacyMenus.UtilityLaborComments, PermissionLevel.View },
        { "GET", $"{Base}/labor-comments/tickets", LegacyMenus.UtilityLaborComments, PermissionLevel.View },
        { "POST", $"{Base}/labor-comments/update", LegacyMenus.UtilityLaborComments, PermissionLevel.Update },
        { "GET", $"{Base}/payroll-export/years", LegacyMenus.UtilityPayrollExport, PermissionLevel.View },
        { "GET", $"{Base}/payroll-export/periods", LegacyMenus.UtilityPayrollExport, PermissionLevel.View },
        { "GET", $"{Base}/payroll-export/data", LegacyMenus.UtilityPayrollExport, PermissionLevel.View },
        { "GET", $"{Base}/payroll-export/file", LegacyMenus.UtilityPayrollExport, PermissionLevel.View },
        { "GET", $"{Base}/sales-commission/employees/search", LegacyMenus.UtilitySalesCommission, PermissionLevel.View },
        { "GET", $"{Base}/sales-commission/employees/{{employeeId:int}}", LegacyMenus.UtilitySalesCommission, PermissionLevel.View },
        { "GET", $"{Base}/sales-commission/range", LegacyMenus.UtilitySalesCommission, PermissionLevel.View },
        { "POST", $"{Base}/sales-commission/run", LegacyMenus.UtilitySalesCommission, PermissionLevel.View },
        { "GET", $"{Base}/shipment-tracking", LegacyMenus.UtilityShipmentTracking, PermissionLevel.View },
        { "POST", $"{Base}/shipment-tracking/update", LegacyMenus.UtilityShipmentTracking, PermissionLevel.View },
        { "GET", $"{Base}/site-utility/lookups", LegacyMenus.UtilitySiteUtility, PermissionLevel.View },
        { "GET", $"{Base}/site-utility/sites/{{siteId:int}}", LegacyMenus.UtilitySiteUtility, PermissionLevel.Update },
        { "GET", $"{Base}/site-utility/{{clientId:int}}/{{clientUid}}", LegacyMenus.UtilitySiteUtility, PermissionLevel.View },
        { "PUT", $"{Base}/site-utility/{{clientId:int}}/{{clientUid}}", LegacyMenus.UtilitySiteUtility, PermissionLevel.Update },
    };

    [Theory]
    [MemberData(nameof(Routes))]
    public void Each_route_is_mapped_with_its_legacy_menu_and_level(string method, string pattern, string menu, PermissionLevel level)
    {
        var endpoint = Assert.Single(Endpoints(), e => e.Pattern == pattern && e.Methods.Contains(method));

        Assert.Equal((menu, level), Assert.Single(endpoint.Permissions));
    }

    [Fact]
    public void The_menu_has_no_other_route_and_nothing_deletes()
    {
        var endpoints = Endpoints();

        Assert.Equal(Routes.Count, endpoints.Sum(e => e.Methods.Count));
        Assert.DoesNotContain(endpoints, e => e.Methods.Contains("DELETE"));
    }

    [Fact]
    public async Task Labor_comment_types_are_the_two_of_the_legacy_combo()
    {
        var types = await factory.CreateClientFor().GetFromJsonAsync<JsonElement>($"{Base}/labor-comments/comment-types");

        Assert.Equal(
            ["LAB-PROB:Problem", "LAB-DIS:Dispatch"],
            types.EnumerateArray().Select(t => $"{t.GetProperty("code").GetString()}:{t.GetProperty("description").GetString()}"));
    }

    [Fact]
    public async Task Labor_ticket_search_needs_a_client_contract_and_comment_type()
    {
        var client = factory.CreateClientFor();

        var errors = await ErrorsOf(await client.GetAsync($"{Base}/labor-comments/tickets?commentTypeCode=OTHER"));
        Assert.Equal("Please Enter Client Id.", errors.GetProperty("clientId")[0].GetString());
        Assert.Equal("Please Enter Contract Cd.", errors.GetProperty("contractCode")[0].GetString());
        Assert.Equal("Select a valid Comment Type.", errors.GetProperty("commentTypeCode")[0].GetString());

        var serviceTypes = await ErrorsOf(await client.GetAsync($"{Base}/labor-comments/service-types?clientId=0&contractCode=%20"));
        Assert.Equal("Please Enter Client Id.", serviceTypes.GetProperty("clientId")[0].GetString());
        Assert.Equal("Please Enter Contract Cd.", serviceTypes.GetProperty("contractCode")[0].GetString());
    }

    [Fact]
    public async Task Labor_comment_update_needs_a_comment_and_tickets()
    {
        var client = factory.CreateClientFor();

        var empty = await ErrorsOf(await client.PostAsJsonAsync($"{Base}/labor-comments/update", new { commentTypeCode = "LAB-PROB", comment = " ", tickets = Array.Empty<object>() }));
        Assert.Equal("Please Enter Problem Comments.", empty.GetProperty("comment")[0].GetString());
        Assert.Equal("Please Select Ticket(s) to Update Problem Comment.", empty.GetProperty("tickets")[0].GetString());

        var tooLong = await ErrorsOf(await client.PostAsJsonAsync($"{Base}/labor-comments/update", new
        {
            commentTypeCode = "LAB-DIS",
            comment = new string('x', 3001),
            tickets = new[] { new { ticketNumber = 7001 } },
        }));
        Assert.Equal("Comment cannot be longer than 3000 characters.", tooLong.GetProperty("comment")[0].GetString());
        Assert.False(tooLong.TryGetProperty("tickets", out _));
    }

    [Fact]
    public async Task Payroll_data_needs_a_payroll_date()
    {
        var response = await factory.CreateClientFor().GetAsync($"{Base}/payroll-export/data");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Sales_commission_checks_the_employee_and_period_before_any_database_read()
    {
        var client = factory.CreateClientFor();

        var employee = await ErrorsOf(await client.GetAsync($"{Base}/sales-commission/employees/0"));
        Assert.Equal("Please enter a Valid Employee.", employee.GetProperty("employeeId")[0].GetString());

        var noPeriod = await ErrorsOf(await client.GetAsync($"{Base}/sales-commission/range?year=2026&month=13"));
        Assert.Equal("Please select the Period Year/Month.", noPeriod.GetProperty("period")[0].GetString());

        var tooOld = await ErrorsOf(await client.GetAsync($"{Base}/sales-commission/range?year=2012&month=12"));
        Assert.Equal("Sales Commission cannot be recalculated for Period Years less than 2013", tooOld.GetProperty("period")[0].GetString());

        var run = await ErrorsOf(await client.PostAsJsonAsync($"{Base}/sales-commission/run", new { employeeId = (int?)null, year = 2012, month = 1 }));
        Assert.Equal("Sales Commission cannot be recalculated for Period Years less than 2013", run.GetProperty("period")[0].GetString());
    }

    [Fact]
    public async Task Shipment_search_needs_a_from_date_not_after_the_to_date()
    {
        var client = factory.CreateClientFor();

        var missing = await ErrorsOf(await client.GetAsync($"{Base}/shipment-tracking?carrier=FED"));
        Assert.Equal("Select from date.", missing.GetProperty("fromDate")[0].GetString());

        var backwards = await ErrorsOf(await client.GetAsync($"{Base}/shipment-tracking?carrier=UPS&fromDate=2026-05-31&toDate=2026-05-01"));
        Assert.Equal("To date should be greater than from date.", backwards.GetProperty("toDate")[0].GetString());
    }

    [Fact]
    public async Task Update_tracking_needs_selected_tracking_numbers()
    {
        var response = await factory.CreateClientFor().PostAsJsonAsync($"{Base}/shipment-tracking/update", new
        {
            search = new { carrier = "FED" },
            selected = new[] { new { ticketNumber = 0, trackingNumber = "794600000001" }, new { ticketNumber = 7001, trackingNumber = " " } },
        });

        var errors = await ErrorsOf(response);
        Assert.Equal("Select from date.", errors.GetProperty("fromDate")[0].GetString());
        Assert.Equal(
            "Please Select Tracking Numbers. Delivered and Error Status will not be tracked.",
            errors.GetProperty("selected")[0].GetString());
    }

    [Theory]
    [InlineData("POST", "/api/utilities/export-invoices")]
    [InlineData("POST", "/api/utilities/labor-comments/update")]
    [InlineData("GET", "/api/utilities/site-utility/sites/501")]
    [InlineData("PUT", "/api/utilities/site-utility/15/C-15")]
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
    [InlineData("/api/utilities/labor-comments/comment-types")]
    [InlineData("/api/utilities/payroll-export/years")]
    [InlineData("/api/utilities/sales-commission/range?year=2026&month=1")]
    [InlineData("/api/utilities/shipment-tracking?fromDate=2026-05-01")]
    [InlineData("/api/utilities/site-utility/lookups")]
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
