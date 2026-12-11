using System.Reflection;
using System.Text.RegularExpressions;
using Acuative.InsideEdge.Application.Setup.Catalog;
using Acuative.InsideEdge.Application.Setup.Metadata;
using Acuative.InsideEdge.Infrastructure.Persistence.Metadata;

namespace Acuative.InsideEdge.UnitTests.Infrastructure;

public sealed class SetupSchemaProviderTests
{
    private static SetupTableSchema Schema(string route)
    {
        using var context = TestModel.CreateContext();
        return new SetupSchemaProvider(context).GetSchema(SetupCatalog.FindByRoute(route)!);
    }

    private static SetupFieldSchema Field(SetupTableSchema schema, string name) => schema.Fields.Single(f => f.Name == name);

    [Fact]
    public void Catalog_has_69_unique_tables()
    {
        Assert.Equal(69, SetupCatalog.Tables.Count);
        Assert.Equal(69, SetupCatalog.Tables.Select(t => t.Route).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.Equal(69, SetupCatalog.Tables.Select(t => t.MenuName).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.Equal("automated-reports/code-off", SetupCatalog.FindByMenuName(" code off report ")!.Route);
    }

    [Fact]
    public void Countries_has_keys_flags_computed_and_audit_fields()
    {
        var schema = Schema("countries");

        Assert.Equal(["countryCode"], schema.Keys);
        Assert.True(schema.HasActiveFlag);
        Assert.Equal(SetupDeleteMode.None, schema.DeleteMode);
        Assert.Equal("countryCode", schema.Fields[0].Name);
        Assert.Equal("countryName", schema.Fields[1].Name);

        var code = Field(schema, "countryCode");
        Assert.True(code is { IsKey: true, KeyOrder: 1, Required: true, MaxLength: 3, EditableOnCreate: true, EditableOnUpdate: false, IsGenerated: false });

        var active = Field(schema, "activeInd");
        Assert.Equal(SetupFieldTypes.Flag, active.Type);
        Assert.Equal("Active", active.Label);
        Assert.Equal("Y", active.DefaultValue);
        Assert.True(active.ShowInList);

        Assert.Equal(SetupFieldTypes.Flag, Field(schema, "usTerritoryInd").Type);
        Assert.Equal("N", Field(schema, "stateReqInd").DefaultValue);

        var phoneLen = Field(schema, "phoneLen");
        Assert.True(phoneLen.ReadOnly);
        Assert.False(phoneLen.EditableOnCreate);

        var lastUpdated = Field(schema, "lastUpdateDt");
        Assert.True(lastUpdated is { IsAudit: true, ReadOnly: true, ShowInList: false });
        Assert.Equal(SetupFieldTypes.DateTime, lastUpdated.Type);
        Assert.Equal("Last Updated", lastUpdated.Label);
        Assert.DoesNotContain(schema.Fields, f => f.Name == "rowVersion");
    }

    [Fact]
    public void Holiday_date_key_is_date_only_with_the_smalldatetime_range()
    {
        var schema = Schema("holidays");
        var key = Field(schema, "holidayDt");

        Assert.Equal(SetupFieldTypes.Date, key.Type);
        Assert.Equal("1900-01-01", key.MinDate);
        Assert.Equal("2079-06-06", key.MaxDate);
        Assert.Equal(SetupDeleteMode.None, schema.DeleteMode);
        Assert.False(schema.HasActiveFlag);
    }

    [Fact]
    public void Composite_keys_keep_their_order()
    {
        Assert.Equal(["carrierId", "picCd"], Schema("carrier-pic-codes").Keys);
        Assert.Equal(["rack", "upright", "shelf"], Schema("bins").Keys);

        var upright = Field(Schema("bins"), "upright");
        Assert.Equal(SetupFieldTypes.Integer, upright.Type);
        Assert.Equal(0, upright.Min);
        Assert.Equal(255, upright.Max);
    }

    [Fact]
    public void Generated_keys_are_hidden_on_create_and_reports_delete_rows()
    {
        var schema = Schema("automated-reports/code-off");
        var key = Field(schema, "recordId");

        Assert.True(key is { IsGenerated: true, EditableOnCreate: false, ReadOnly: true });
        Assert.Equal(SetupDeleteMode.Hard, schema.DeleteMode);
        Assert.True(Field(schema, "toEmail").Multiline);
        Assert.False(Field(schema, "toEmail").ShowInList);
    }

    [Fact]
    public void Offices_long_text_is_multiline_and_the_list_shows_at_most_eight_fields()
    {
        var schema = Schema("offices");

        Assert.True(Field(schema, "vendorInstructions").Multiline);
        Assert.InRange(schema.Fields.Count(f => f.ShowInList), 2, SetupSchemaProvider.MaxListFields);
        Assert.Equal("officeDesc", schema.Fields[1].Name);
    }

    [Fact]
    public void Ship_via_has_only_keys()
    {
        var table = SetupCatalog.FindByRoute("ship-via")!;
        var schema = Schema("ship-via");

        Assert.False(table.CanUpdate);
        Assert.All(schema.Fields.Where(f => !f.IsAudit), f => Assert.True(f.IsKey));
    }

    [Fact]
    public void Decimal_fields_carry_precision_and_range()
    {
        var month = Field(Schema("billing-periods"), "periodMo");
        Assert.Equal(SetupFieldTypes.Decimal, month.Type);
        Assert.Equal(2, month.Precision);
        Assert.Equal(0, month.Scale);
        Assert.Equal(99, month.Max);

        var rate = Field(Schema("product-market-value-factors"), "rate");
        Assert.Equal(4, rate.Scale);
        Assert.Equal(9999999.9999m, rate.Max);
    }

    [Fact]
    public void Every_flag_override_names_a_one_character_string()
    {
        foreach (var (route, names) in SetupFieldOverrides.Flags)
        {
            var table = SetupCatalog.FindByRoute(route);
            Assert.True(table is not null, $"Unknown route {route} in SetupFieldOverrides.Flags.");
            foreach (var name in names)
            {
                var property = table!.DtoType.GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
                Assert.True(property?.PropertyType == typeof(string), $"{route}.{name} is not a string property.");
                var field = Field(Schema(route), char.ToLowerInvariant(name[0]) + name[1..]);
                Assert.Equal(SetupFieldTypes.Flag, field.Type);
            }
        }
    }

    [Fact]
    public void Every_table_builds_and_no_label_keeps_an_abbreviation()
    {
        var abbreviations = new Regex(@"\b(" + string.Join('|', SetupLabels.Abbreviations.Keys.Where(k => k != "Long")) + @")\b");
        foreach (var table in SetupCatalog.Tables)
        {
            var schema = Schema(table.Route);
            Assert.NotEmpty(schema.Keys);
            Assert.All(schema.Fields, field =>
                Assert.False(abbreviations.IsMatch(field.Label), $"{table.Route}.{field.Name} has an unexpanded label '{field.Label}'."));
        }
    }

    [Fact]
    public void Every_legacy_override_names_an_existing_table_and_property()
    {
        var keys = SetupFieldOverrides.Defaults.Keys
            .Concat(SetupFieldOverrides.Required)
            .Concat(SetupFieldOverrides.Hidden)
            .Concat(SetupFieldOverrides.Ranges.Keys)
            .Concat(SetupFieldOverrides.MaxLengths.Keys)
            .Concat(SetupFieldOverrides.TextCases.Keys.Where(key => !key.EndsWith(".*", StringComparison.Ordinal)));

        foreach (var key in keys)
        {
            var dot = key.LastIndexOf('.');
            var table = SetupCatalog.FindByRoute(key[..dot]);
            Assert.True(table is not null, $"Unknown route in override {key}.");
            Assert.True(table!.DtoType.GetProperty(key[(dot + 1)..], BindingFlags.Public | BindingFlags.Instance) is not null, $"{key} is not a DTO property.");
        }

        Assert.All(SetupFieldOverrides.UpperCaseRoutes, route => Assert.NotNull(SetupCatalog.FindByRoute(route)));
    }

    [Fact]
    public void Only_report_tables_delete_rows_like_the_legacy_screens()
    {
        Assert.All(SetupCatalog.Tables, table =>
            Assert.Equal(table.Route.StartsWith("automated-reports/", StringComparison.Ordinal) ? SetupDeleteMode.Hard : SetupDeleteMode.None, table.DeleteMode));
    }

    [Theory]
    [InlineData("service-types", "internalTktInd", "Y")]
    [InlineData("service-types", "coordInd", "Y")]
    [InlineData("service-types", "commonInd", "N")]
    [InlineData("service-types", "engineeringInd", "N")]
    [InlineData("employee-types", "zoneReqInd", "N")]
    [InlineData("employee-types", "dispatchZoneReqInd", "N")]
    [InlineData("contract-coverages", "monitoringInd", "Y")]
    [InlineData("countries", "usTerritoryInd", "Y")]
    [InlineData("states", "latLongInd", "Y")]
    [InlineData("states", "taxableProdInd", "N")]
    [InlineData("reason-codes", "commentsReqInd", "N")]
    [InlineData("activity-types", "workTimeInd", "Y")]
    [InlineData("product-types", "clientOwnedInd", "Y")]
    [InlineData("product-types", "maintResponseInd", "Y")]
    [InlineData("country-shipping-requirements", "reqInd", "Y")]
    [InlineData("appointment-types", "dueTime", "00:00:00")]
    [InlineData("shipping-methods", "discountPct", "0.00")]
    [InlineData("product-market-value-factors", "rate", "0.0000")]
    public void New_rows_start_with_the_legacy_grid_values(string route, string field, string value) =>
        Assert.Equal(value, Field(Schema(route), field).DefaultValue);

    [Fact]
    public void Product_indicator_is_a_code_list_not_a_flag()
    {
        var schema = Schema("contract-coverages");

        var product = Field(schema, "prodInd");
        Assert.Equal(SetupFieldTypes.String, product.Type);
        Assert.Equal("business-data/PRODIND", product.Lookup?.Route);
        Assert.Equal("business-data/SPAREIND/display", Field(schema, "spareDesc").Lookup?.Route);
        Assert.Equal("business-data/LABORPROVIDED/display", Field(schema, "laborProvided").Lookup?.Route);
        Assert.Equal(SetupFieldTypes.Flag, Field(schema, "monitoringInd").Type);
    }

    [Fact]
    public void Columns_the_legacy_screen_does_not_show_are_hidden_but_still_sent()
    {
        var schema = Schema("offices");

        var address = Field(schema, "officeAddr1");
        Assert.True(address is { Hidden: true, ShowInList: false, EditableOnUpdate: true });
        Assert.False(Field(schema, "officeDesc").Hidden);
        Assert.True(Field(Schema("countries"), "phoneCode").Hidden);
        Assert.True(Field(Schema("product-classes"), "activeInd") is { Hidden: true, ShowInList: false });
    }

    [Fact]
    public void Required_ranges_and_lengths_come_from_the_legacy_grid()
    {
        Assert.True(Field(Schema("states"), "zone").Required);
        Assert.True(Field(Schema("severity-levels"), "resolveMinutes").Required);

        var location = Field(Schema("offices"), "officeLocation");
        Assert.Equal((0m, 32767m), (location.Min, location.Max));
        var transit = Field(Schema("country-shipping-methods"), "transitDays");
        Assert.Equal((0m, 99m), (transit.Min, transit.Max));
        var price = Field(Schema("packages"), "mfgListPrice");
        Assert.Equal(0m, price.Min);
        Assert.NotNull(price.Max);

        Assert.Equal(25, Field(Schema("shipping-carriers"), "carrierWebAddr").MaxLength);
    }

    [Fact]
    public void Billing_periods_pick_year_and_month_from_the_legacy_lists()
    {
        var schema = Schema("billing-periods");

        Assert.Equal("business-data/YEAR/display", Field(schema, "periodYr").Lookup?.Route);
        Assert.Equal("business-data/MONTH/display", Field(schema, "periodMo").Lookup?.Route);
    }
}
