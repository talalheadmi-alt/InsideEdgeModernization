using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Acuative.InsideEdge.Application.Setup.Catalog;
using Acuative.InsideEdge.Domain.Identity;

namespace Acuative.InsideEdge.IntegrationTests;

/// <summary>
/// The Maintain module through HTTP for every setup table of the catalog: permissions, the legacy "no Delete" rule, the
/// schema each screen is built from, the legacy combo lists (read from the business data file) and the legacy grid
/// checks. Everything here is decided before any database call, so no SQL Server is needed.
/// </summary>
[Collection(ApiCollection.Name)]
public sealed class MaintainParityEndpointTests(ApiFactory factory)
{
    public static TheoryData<string> Routes() => [.. SetupCatalog.Tables.Select(t => t.Route)];

    public static TheoryData<string> CodeTableRoutes() =>
        [.. SetupCatalog.Tables.Where(t => t.DeleteMode == SetupDeleteMode.None).Select(t => t.Route)];

    [Theory]
    [MemberData(nameof(Routes))]
    public async Task Every_screen_schema_loads_with_its_fields(string route)
    {
        var json = await GetJsonAsync($"/api/setup/tables/{route}");

        Assert.Equal(route, json.GetProperty("route").GetString());
        Assert.True(json.GetProperty("fields").GetArrayLength() > 0);
        Assert.True(json.GetProperty("keys").GetArrayLength() > 0);
        Assert.True(json.GetProperty("canCreate").GetBoolean());
    }

    [Theory]
    [MemberData(nameof(CodeTableRoutes))]
    public async Task Code_tables_offer_no_delete_like_the_legacy_grid(string route)
    {
        var json = await GetJsonAsync($"/api/setup/tables/{route}");
        Assert.False(json.GetProperty("canDelete").GetBoolean());
        Assert.Equal("None", json.GetProperty("deleteMode").GetString());

        var response = await Client().DeleteAsync($"/api/{route}/X");
        Assert.True(response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.MethodNotAllowed, $"DELETE {route} returned {response.StatusCode}.");
    }

    [Theory]
    [MemberData(nameof(Routes))]
    public async Task Reading_a_screen_needs_view_permission(string route)
    {
        factory.Permissions.Level = PermissionLevel.None;
        try
        {
            Assert.Equal(HttpStatusCode.Forbidden, (await Client().GetAsync($"/api/{route}")).StatusCode);
        }
        finally
        {
            factory.Permissions.Level = PermissionLevel.Update;
        }
    }

    [Theory]
    [MemberData(nameof(Routes))]
    public async Task Creating_needs_update_permission(string route)
    {
        factory.Permissions.Level = PermissionLevel.View;
        try
        {
            Assert.Equal(HttpStatusCode.Forbidden, (await Client().PostAsJsonAsync($"/api/{route}", new { })).StatusCode);

            var schema = await GetJsonAsync($"/api/setup/tables/{route}");
            Assert.False(schema.GetProperty("canCreate").GetBoolean());
            Assert.False(schema.GetProperty("canEdit").GetBoolean());
            Assert.Equal("View", schema.GetProperty("permission").GetString());
        }
        finally
        {
            factory.Permissions.Level = PermissionLevel.Update;
        }
    }

    [Theory]
    [MemberData(nameof(Routes))]
    public async Task An_empty_create_is_refused_with_field_messages(string route)
    {
        var response = await Client().PostAsJsonAsync($"/api/{route}", new { });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("validation.failed", problem.GetProperty("code").GetString());
        Assert.NotEmpty(problem.GetProperty("errors").EnumerateObject());
    }

    [Theory]
    [InlineData("business-data/PRODIND", "C,M,N,T")]
    [InlineData("business-data/PROGRAM", "CP,MS,OE,P,PO")]
    [InlineData("business-data/CDCATGRY", "A,L,P,R,M")]
    [InlineData("business-data/BILLINGIND", "P,M,O")]
    [InlineData("business-data/BILLINGFREQIND", "B,M,O")]
    [InlineData("business-data/CLNINVFREQ", "D,W,E,M")]
    [InlineData("business-data/TKTIND/display", "L,P,R,M")]
    [InlineData("business-data/CLNINVTYPE/display", "RTF,XLS,PDF")]
    [InlineData("business-data/LABORPROVIDED/display", "Acuative,Customer,Manufacturer,None")]
    [InlineData("fixed/order-labor-types", "LAB,REM")]
    public async Task Legacy_combos_list_the_business_data_values(string route, string values)
    {
        var items = await GetJsonAsync($"/api/setup/lookups/{route}?take=100");

        Assert.Equal(values.Split(','), items.EnumerateArray().Select(item => item.GetProperty("value").GetString()));
    }

    [Fact]
    public async Task The_year_combo_runs_from_1995_to_2027_and_months_from_1_to_12()
    {
        var years = (await GetJsonAsync("/api/setup/lookups/business-data/YEAR/display?take=100")).EnumerateArray().Select(i => i.GetProperty("value").GetString()).ToList();
        var months = (await GetJsonAsync("/api/setup/lookups/business-data/MONTH/display?take=100")).EnumerateArray().Select(i => i.GetProperty("value").GetString()).ToList();

        Assert.Equal("1995", years[0]);
        Assert.Equal("2027", years[^1]);
        Assert.Equal(Enumerable.Range(1, 12).Select(m => m.ToString(System.Globalization.CultureInfo.InvariantCulture)), months);
    }

    [Fact]
    public async Task A_contract_coverage_product_indicator_outside_its_list_is_refused()
    {
        var problem = await BadRequestAsync("/api/contract-coverages",
            new { contractCoverCd = "GLD", contractCoverageDesc = "GOLD", prodInd = "Y", activeInd = "Y", monitoringInd = "Y", depotInd = "Y" });

        Assert.Equal(["Select a Product Indicator from the list."], Messages(problem, "prodInd"));
    }

    [Fact]
    public async Task A_state_without_a_zone_is_refused()
    {
        var problem = await BadRequestAsync("/api/states", new
        {
            stateCode = "TX", stateName = "TEXAS", country = "USA", activeInd = "Y", latLongInd = "Y",
            taxableServiceInd = "N", taxableProdInd = "N", taxableMaintInd = "N", taxableFreightInd = "N"
        });

        Assert.Equal(["Zone is required."], Messages(problem, "zone"));
    }

    [Fact]
    public async Task An_invalid_appointment_due_time_is_refused_with_message_5020()
    {
        var problem = await BadRequestAsync("/api/appointment-types",
            new { confirmedApptmtInd = "A", confirmedApptmtDesc = "AM", dueTime = "25:00:00", activeInd = "Y" });

        Assert.Equal(["Please Enter Valid Time."], Messages(problem, "dueTime"));
    }

    [Fact]
    public async Task A_service_type_default_labor_type_other_than_lab_or_rem_is_refused()
    {
        var problem = await BadRequestAsync("/api/service-types", new
        {
            serviceTypeCd = "INS", serviceTypeDesc = "INSTALL", activeInd = "Y", commonInd = "Y", reportableInd = "Y", maintInd = "N",
            tktTypeInd = "L", maintResponseInd = "Y", empOrderInd = "Y", vndrOrderInd = "N", clientOrderInd = "N", defOrderLaborTypeCd = "STA"
        });

        Assert.Equal(["Select a Default Order Labor Type Code from the list."], Messages(problem, "defOrderLaborTypeCd"));
    }

    [Fact]
    public async Task Numbers_beyond_the_legacy_limits_are_refused()
    {
        var problem = await BadRequestAsync("/api/shipping-methods",
            new { shipCd = "GND", shipDesc = "GROUND", businessDays = 200, carrierCd = "UPS", markupPct = 0, discountPct = 0, activeInd = "Y" });

        Assert.Equal(["Enter a number between 0 and 127."], Messages(problem, "businessDays"));
    }

    [Fact]
    public async Task New_rows_get_the_legacy_check_box_defaults()
    {
        var schema = await GetJsonAsync("/api/setup/tables/service-types");
        var defaults = schema.GetProperty("fields").EnumerateArray()
            .ToDictionary(f => f.GetProperty("name").GetString()!, f => f.GetProperty("defaultValue").GetString());

        Assert.Equal("Y", defaults["internalTktInd"]);
        Assert.Equal("Y", defaults["billableInd"]);
        Assert.Equal("N", defaults["commonInd"]);
        Assert.Equal("N", defaults["maintInd"]);
    }

    [Fact]
    public async Task Hidden_columns_are_marked_in_the_schema()
    {
        var schema = await GetJsonAsync("/api/setup/tables/offices");
        var hidden = schema.GetProperty("fields").EnumerateArray()
            .Where(f => f.GetProperty("hidden").GetBoolean())
            .Select(f => f.GetProperty("name").GetString())
            .ToList();

        Assert.Contains("remitName", hidden);
        Assert.DoesNotContain("officeDesc", hidden);
    }

    private HttpClient Client() => factory.CreateClientFor();

    private async Task<JsonElement> GetJsonAsync(string url)
    {
        var response = await Client().GetAsync(url);
        Assert.True(response.IsSuccessStatusCode, $"GET {url} returned {response.StatusCode}.");
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private async Task<JsonElement> BadRequestAsync(string url, object body)
    {
        var response = await Client().PostAsJsonAsync(url, body);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static string[] Messages(JsonElement problem, string field) =>
        problem.GetProperty("errors").TryGetProperty(field, out var messages)
            ? messages.EnumerateArray().Select(m => m.GetString() ?? string.Empty).ToArray()
            : [];
}
