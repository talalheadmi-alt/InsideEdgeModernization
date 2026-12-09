using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Acuative.InsideEdge.Domain.Identity;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Acuative.InsideEdge.IntegrationTests;

/// <summary>
/// Routes, permissions (legacy menu "EmpSalesCommission") and the checks made before any database read of the Employee
/// Sales Quota screen. Nothing here touches SQL Server.
/// </summary>
[Collection(ApiCollection.Name)]
public sealed class EmployeeSalesQuotaEndpointTests(ApiFactory factory)
{
    private const string Url = "/api/employee-sales-quota";

    [Fact]
    public void The_routes_of_the_screen_are_mapped()
    {
        var patterns = factory.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Select(e => "/" + (e.RoutePattern.RawText ?? string.Empty).Trim('/'))
            .Where(pattern => pattern.StartsWith(Url + "/", StringComparison.Ordinal))
            .ToHashSet(StringComparer.Ordinal);

        Assert.Contains(Url + "/employees/search", patterns);
        Assert.Contains(Url + "/employees/{employeeId:int}", patterns);
        Assert.Contains(Url + "/lookups/default-percentages", patterns);
    }

    [Fact]
    public async Task An_invalid_employee_id_is_legacy_message_230()
    {
        var response = await factory.CreateClientFor().GetAsync(Url + "/employees/0");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
        Assert.Equal("Please enter a valid Employee ID.", errors.GetProperty("employeeId")[0].GetString());
    }

    [Fact]
    public async Task A_blank_last_name_search_returns_nothing()
    {
        var matches = await factory.CreateClientFor().GetFromJsonAsync<JsonElement>(Url + "/employees/search?lastName=%20");

        Assert.Equal(0, matches.GetArrayLength());
    }

    [Fact]
    public async Task A_save_with_bad_cells_returns_the_legacy_messages_by_row_before_any_database_read()
    {
        var response = await factory.CreateClientFor().PutAsJsonAsync(
            Url + "/employees/7",
            new
            {
                commissionPayableIndicator = "Z",
                quotas = new object[]
                {
                    new { effectiveDate = "2026-12-15T00:00:00", quotaAmount = 1000 },
                    new { effectiveDate = (string?)null, quotaAmount = 123456789012.5m },
                },
                percentages = new object[] { new { minimumPercentage = 0, maximumPercentage = 50, dollarsPerPercentagePoint = (decimal?)null, effectiveDate = "2080-01-01T00:00:00" } },
            });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
        Assert.Equal("Select Comm on Account or Comm not Paid.", errors.GetProperty("commissionPayableIndicator")[0].GetString());
        Assert.Equal("Row 1: the Effective Date must be the first day of a month.", errors.GetProperty("quotas[0].EffectiveDate")[0].GetString());
        Assert.Equal("Row 2: Effective Date is required.", errors.GetProperty("quotas[1].EffectiveDate")[0].GetString());
        Assert.Equal(
            "Row 2: Quota Amount must be a number with at most 11 digits before and 2 digits after the decimal point.",
            errors.GetProperty("quotas[1].QuotaAmount")[0].GetString());
        Assert.Equal("Row 1: $ Per % Point is required.", errors.GetProperty("percentages[0].DollarsPerPercentagePoint")[0].GetString());
        Assert.Equal("Row 1: enter a valid Effective Date from 01/01/1900 to 06/06/2079.", errors.GetProperty("percentages[0].EffectiveDate")[0].GetString());
    }

    [Fact]
    public async Task A_saved_row_without_its_row_version_is_rejected_before_any_database_read()
    {
        var response = await factory.CreateClientFor().PutAsJsonAsync(
            Url + "/employees/7",
            new
            {
                commissionPayableIndicator = "A",
                quotas = new[] { new { originalEffectiveDate = "2026-01-01T00:00:00", effectiveDate = "2026-02-01T00:00:00", quotaAmount = 10 } },
            });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("record.row_version_required", (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());
    }

    [Fact]
    public async Task Saving_needs_update_permission()
    {
        factory.Permissions.Level = PermissionLevel.View;
        try
        {
            var response = await factory.CreateClientFor().PutAsJsonAsync(Url + "/employees/7", new { commissionPayableIndicator = "A" });

            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }
        finally
        {
            factory.Permissions.Level = PermissionLevel.Update;
        }
    }

    [Theory]
    [InlineData(Url + "/employees/7")]
    [InlineData(Url + "/employees/search?lastName=do")]
    [InlineData(Url + "/lookups/default-percentages")]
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
