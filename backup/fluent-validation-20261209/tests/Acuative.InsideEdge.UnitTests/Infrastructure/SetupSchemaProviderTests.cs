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
    public void Catalog_has_63_unique_tables()
    {
        Assert.Equal(63, SetupCatalog.Tables.Count);
        Assert.Equal(63, SetupCatalog.Tables.Select(t => t.Route).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.Equal(63, SetupCatalog.Tables.Select(t => t.MenuName).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.Equal("automated-reports/code-off", SetupCatalog.FindByMenuName(" code off report ")!.Route);
    }

    [Fact]
    public void Countries_has_keys_flags_computed_and_audit_fields()
    {
        var schema = Schema("countries");

        Assert.Equal(["countryCode"], schema.Keys);
        Assert.True(schema.HasActiveFlag);
        Assert.Equal(SetupDeleteMode.Soft, schema.DeleteMode);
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
}
