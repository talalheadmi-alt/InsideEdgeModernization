using System.Reflection;
using Acuative.InsideEdge.Application.Setup.Catalog;
using Acuative.InsideEdge.Application.Setup.Lookups;
using Acuative.InsideEdge.Infrastructure.Persistence.Metadata;
using Acuative.InsideEdge.SharedKernel.Results;
using Acuative.InsideEdge.UnitTests.Infrastructure;

namespace Acuative.InsideEdge.UnitTests.Application;

public sealed class SetupLookupTests
{
    private sealed class FakeReader : ILookupReader
    {
        public (string Route, string? Search, string? Value, int Take)? Last { get; private set; }

        public Task<IReadOnlyList<LookupItem>> ReadAsync(SetupTableDefinition table, LookupTarget target, string? search, string? value, int take, CancellationToken ct = default)
        {
            Last = (table.Route, search, value, take);
            return Task.FromResult<IReadOnlyList<LookupItem>>([new LookupItem("USA", "United States")]);
        }
    }

    [Fact]
    public void Every_configured_field_and_target_exists()
    {
        Assert.Equal(12, SetupLookups.Fields.Count);
        Assert.Equal(7, SetupLookups.Targets.Count);

        foreach (var (field, targetRoute) in SetupLookups.Fields)
        {
            var separator = field.LastIndexOf('.');
            var table = SetupCatalog.FindByRoute(field[..separator]);
            Assert.True(table is not null, $"Unknown table in {field}.");
            Assert.True(table!.DtoType.GetProperty(field[(separator + 1)..], BindingFlags.Public | BindingFlags.Instance) is not null, $"{field} does not exist.");
            Assert.NotNull(SetupLookups.FindTarget(targetRoute));
        }

        foreach (var target in SetupLookups.Targets.Values)
        {
            var table = SetupCatalog.FindByRoute(target.Route);
            Assert.NotNull(table);
            Assert.NotNull(table!.DtoType.GetProperty(target.ValueProperty));
            Assert.NotNull(table.DtoType.GetProperty(target.LabelProperty));
            Assert.Contains(target.ValueProperty, table.EntityType.GetProperties().Select(p => p.Name));
        }
    }

    [Fact]
    public void Schema_marks_lookup_fields()
    {
        using var context = TestModel.CreateContext();
        var schema = new SetupSchemaProvider(context).GetSchema(SetupCatalog.FindByRoute("states")!);

        Assert.Equal("countries", schema.Fields.Single(f => f.Name == "country").Lookup?.Route);
        Assert.Equal("zones", schema.Fields.Single(f => f.Name == "zone").Lookup?.Route);
        Assert.Null(schema.Fields.Single(f => f.Name == "stateName").Lookup);
    }

    [Fact]
    public async Task Only_lookup_tables_are_served()
    {
        var service = new SetupLookupService(new FakeReader(), new LegacyBusinessDataFake());
        var result = await service.GetAsync("offices", null, null, null);
        Assert.Equal(ErrorType.NotFound, result.Error.Type);
    }

    [Fact]
    public async Task Take_is_capped_and_inputs_are_trimmed()
    {
        var reader = new FakeReader();
        var service = new SetupLookupService(reader, new LegacyBusinessDataFake());

        var result = await service.GetAsync("countries", "  uni ", " ", 5000);

        Assert.True(result.IsSuccess);
        Assert.Equal(("countries", "uni", null, SetupLookups.MaxTake), reader.Last);
    }

    [Fact]
    public async Task A_single_value_is_passed_through()
    {
        var reader = new FakeReader();
        await new SetupLookupService(reader, new LegacyBusinessDataFake()).GetAsync("countries", null, "USA", null);
        Assert.Equal(("countries", null, "USA", SetupLookups.DefaultTake), reader.Last);
    }

    [Fact]
    public async Task A_code_list_serves_the_value_member_in_seq_num_order()
    {
        var reader = new FakeReader();
        var result = await new SetupLookupService(reader, new LegacyBusinessDataFake()).GetAsync("business-data/CLNINVFREQ", null, null, null);

        Assert.True(result.IsSuccess);
        Assert.Equal(["D", "W", "E", "M"], result.Value.Select(item => (string)item.Value));
        Assert.Equal("Weekly", result.Value[1].Label);
        Assert.Null(reader.Last);
    }

    [Fact]
    public async Task A_display_list_serves_the_display_member_as_value()
    {
        var result = await new SetupLookupService(new FakeReader(), new LegacyBusinessDataFake()).GetAsync("business-data/SPAREIND/display", null, null, null);

        Assert.Equal([("Telsource Spares", "Telsource Spares"), ("Customer Spares", "Customer Spares")], result.Value.Select(item => ((string)item.Value, item.Label)));
    }

    [Fact]
    public async Task A_list_is_searched_by_label_or_value_and_resolves_one_value()
    {
        var service = new SetupLookupService(new FakeReader(), new LegacyBusinessDataFake());

        var search = await service.GetAsync("business-data/PRODIND", " spares ", null, null);
        var one = await service.GetAsync("business-data/PRODIND", null, "m", 1);
        var limited = await service.GetAsync("business-data/PRODIND", null, null, 2);

        Assert.Equal(["C", "M", "T"], search.Value.Select(item => (string)item.Value));
        Assert.Equal("M(Client Spares Managed by Telsource)", Assert.Single(one.Value).Label);
        Assert.Equal(2, limited.Value.Count);
    }

    [Fact]
    public async Task An_unknown_list_is_not_found()
    {
        var result = await new SetupLookupService(new FakeReader(), new LegacyBusinessDataFake()).GetAsync("business-data/NOPE", null, null, null);
        Assert.Equal(ErrorType.NotFound, result.Error.Type);
    }

    [Fact]
    public void Every_list_field_exists_and_its_schema_points_to_the_list()
    {
        foreach (var (key, list) in SetupLookups.ListFields)
        {
            var (route, property) = (key[..key.LastIndexOf('.')], key[(key.LastIndexOf('.') + 1)..]);
            var table = SetupCatalog.FindByRoute(route);
            Assert.True(table is not null, $"Unknown route in {key}.");
            Assert.True(table!.CreateRequestType.GetProperty(property) is not null, $"{key} is not a create request property.");
            Assert.Equal(list.Route, SetupLookups.RouteFor(route, property));
        }
    }

    [Fact]
    public void Every_fixed_list_field_exists_and_its_schema_points_to_the_list()
    {
        foreach (var (key, list) in SetupLookups.FixedFields)
        {
            var (route, property) = (key[..key.LastIndexOf('.')], key[(key.LastIndexOf('.') + 1)..]);
            Assert.True(SetupCatalog.FindByRoute(route)?.CreateRequestType.GetProperty(property) is not null, $"{key} is not a create request property.");
            Assert.Equal(list.Route, SetupLookups.RouteFor(route, property));
            Assert.Same(list, SetupLookups.FindFixed(list.Route));
        }
    }

    [Fact]
    public async Task Service_type_default_labor_type_offers_only_lab_and_rem_like_the_legacy_combo()
    {
        var reader = new FakeReader();
        var service = new SetupLookupService(reader, new LegacyBusinessDataFake());

        var all = await service.GetAsync("fixed/order-labor-types", null, null, null);
        var one = await service.GetAsync("fixed/order-labor-types", null, "rem", null);

        Assert.Equal(["LAB", "REM"], all.Value.Select(item => item.Value.ToString()));
        Assert.Equal(["REM"], one.Value.Select(item => item.Label));
        Assert.Null(reader.Last);
        Assert.Equal("fixed/order-labor-types", SetupLookups.RouteFor("service-types", "DefOrderLaborTypeCd"));
        Assert.Equal(ErrorType.NotFound, (await service.GetAsync("fixed/nope", null, null, null)).Error.Type);
    }
}
