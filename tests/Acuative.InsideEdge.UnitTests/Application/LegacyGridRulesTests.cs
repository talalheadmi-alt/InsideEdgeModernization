using Acuative.InsideEdge.Application.Setup.Clients.Contracts;
using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using Acuative.InsideEdge.Application.Setup.Geography.Contracts;
using Acuative.InsideEdge.Application.Setup.Lookups;
using Acuative.InsideEdge.Application.Setup.Metadata;
using Acuative.InsideEdge.Application.Setup.Products.Contracts;
using Acuative.InsideEdge.Application.Setup.Shipping.Contracts;
using Acuative.InsideEdge.Application.Setup.Vendors.Contracts;
using Acuative.InsideEdge.Domain.Setup.Administration;
using Acuative.InsideEdge.Domain.Setup.AutomatedReports;
using Acuative.InsideEdge.Domain.Setup.Clients;
using Acuative.InsideEdge.Domain.Setup.Employees;
using Acuative.InsideEdge.Domain.Setup.Geography;
using Acuative.InsideEdge.Domain.Setup.Inventory;
using Acuative.InsideEdge.Domain.Setup.Shipping;
using Acuative.InsideEdge.Domain.Setup.Telecom;
using Acuative.InsideEdge.Domain.Setup.Vendors;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.UnitTests.Application;

/// <summary>The legacy generic grid rules (GenericMaintanceForm) that LegacyGridRules applies to the setup tables.</summary>
public sealed class LegacyGridRulesTests
{
    private readonly LegacyBusinessDataFake _store = new();

    [Fact]
    public void Route_of_an_entity_comes_from_the_catalog()
    {
        Assert.Equal("employee-types", LegacyGridRules.RouteOf(typeof(EmpType)));
        Assert.Null(LegacyGridRules.RouteOf(typeof(string)));
    }

    [Fact]
    public void A_column_the_legacy_screen_requires_cannot_be_empty()
    {
        var error = LegacyGridRules.CheckColumns("states", new CreateStateRequest { StateCode = "TX", StateName = "TEXAS", Country = "USA" });

        Assert.Equal(["Zone is required."], Messages(error, nameof(CreateStateRequest.Zone)));
        Assert.Null(LegacyGridRules.CheckColumns("states", new CreateStateRequest { Zone = 3 }));
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData("", true)]
    [InlineData("LAB", true)]
    [InlineData("rem", true)]
    [InlineData("STA", false)]
    public void Service_type_default_labor_type_must_be_blank_lab_or_rem(string? value, bool allowed)
    {
        var error = LegacyGridRules.CheckColumns("service-types", new CreateServiceTypeRequest { DefOrderLaborTypeCd = value });

        if (allowed)
        {
            Assert.Null(error);
        }
        else
        {
            Assert.Equal(["Select a Default Order Labor Type Code from the list."], Messages(error, nameof(CreateServiceTypeRequest.DefOrderLaborTypeCd)));
        }
    }

    [Fact]
    public void Blank_text_counts_as_empty_for_a_required_column()
    {
        var error = LegacyGridRules.CheckColumns("shipping-methods", new CreateShipMethodRequest { CarrierCd = "  ", MarkupPct = 1 });

        Assert.Equal(["Carrier Code is required."], Messages(error, nameof(CreateShipMethodRequest.CarrierCd)));
    }

    [Theory]
    [InlineData("offices", nameof(CreateOfficeRequest.OfficeLocation), (short)-1, "Enter a number between 0 and 32767.")]
    [InlineData("shipping-methods", nameof(CreateShipMethodRequest.BusinessDays), (byte)128, "Enter a number between 0 and 127.")]
    [InlineData("country-shipping-methods", nameof(CreateCountryShipMethodRequest.TransitDays), (byte)100, "Enter a number between 0 and 99.")]
    public void Numbers_outside_the_legacy_limits_are_refused(string route, string property, object value, string message)
    {
        var request = Activator.CreateInstance(Requests[route])!;
        request.GetType().GetProperty(property)!.SetValue(request, value);

        var error = LegacyGridRules.CheckColumns(route, request);

        Assert.Contains(message, Messages(error, property));
    }

    [Fact]
    public void Prices_cannot_be_negative_and_zero_is_allowed()
    {
        var error = LegacyGridRules.CheckColumns("packages", new CreatePackageRequest { MfgListPrice = -0.01m, SalePrice = 0 });

        Assert.Equal(["Enter a number of 0 or more."], Messages(error, nameof(CreatePackageRequest.MfgListPrice)));
        Assert.Empty(Messages(error, nameof(CreatePackageRequest.SalePrice)));
    }

    [Fact]
    public void Limits_at_the_edges_are_accepted()
    {
        Assert.Null(LegacyGridRules.CheckColumns("offices", new CreateOfficeRequest { OfficeLocation = 32767, ParentWhseId = 0 }));
        Assert.Null(LegacyGridRules.CheckColumns("shipping-methods", new CreateShipMethodRequest { BusinessDays = 127, CarrierCd = "UPS", MarkupPct = 0 }));
    }

    [Fact]
    public void Text_longer_than_the_legacy_limit_is_refused()
    {
        var error = LegacyGridRules.CheckColumns("shipping-carriers", new CreateShipCarrierRequest { CarrierWebAddr = new string('a', 26) });

        Assert.Equal(["Use at most 25 characters."], Messages(error, nameof(CreateShipCarrierRequest.CarrierWebAddr)));
        Assert.Null(LegacyGridRules.CheckColumns("shipping-carriers", new CreateShipCarrierRequest { CarrierWebAddr = new string('a', 25) }));
    }

    [Fact]
    public void Tables_without_legacy_overrides_pass()
    {
        Assert.Null(LegacyGridRules.CheckColumns("vendor-types", new CreateVndrTypeRequest()));
    }

    [Fact]
    public async Task A_combo_value_must_be_in_its_list_compared_without_case()
    {
        Assert.Null(await LegacyGridRules.CheckListsAsync(_store, "contract-coverages", new CreateContractCoverageRequest { ProdInd = "t" }, default));
        Assert.Null(await LegacyGridRules.CheckListsAsync(_store, "contract-coverages", new CreateContractCoverageRequest { ProdInd = null }, default));

        var error = await LegacyGridRules.CheckListsAsync(_store, "contract-coverages", new CreateContractCoverageRequest { ProdInd = "Y" }, default);

        Assert.Equal(["Select a Product Indicator from the list."], Messages(error, nameof(CreateContractCoverageRequest.ProdInd)));
    }

    [Fact]
    public async Task A_display_list_stores_the_shown_text()
    {
        Assert.Null(await LegacyGridRules.CheckListsAsync(_store, "contract-coverages", new CreateContractCoverageRequest { SpareDesc = "Customer Spares" }, default));

        var error = await LegacyGridRules.CheckListsAsync(_store, "contract-coverages", new CreateContractCoverageRequest { SpareDesc = "second" }, default);

        Assert.NotNull(error);
    }

    [Fact]
    public async Task A_numeric_column_is_compared_with_its_list_text()
    {
        Assert.Null(await LegacyGridRules.CheckListsAsync(_store, "product-market-value-factors", new CreateProdMktValFactorRequest { TermYear = 20 }, default));
        Assert.NotNull(await LegacyGridRules.CheckListsAsync(_store, "product-market-value-factors", new CreateProdMktValFactorRequest { TermYear = 21 }, default));
    }

    [Fact]
    public async Task A_list_missing_from_the_store_does_not_block_the_save()
    {
        _store.Roots.RemoveAll(root => root.Name == "PRODIND");

        Assert.Null(await LegacyGridRules.CheckListsAsync(_store, "contract-coverages", new CreateContractCoverageRequest { ProdInd = "Q" }, default));
    }

    [Fact]
    public void New_text_is_upper_cased_on_a_legacy_grid()
    {
        var entity = new EmpType { EmpTypeCd = "tech", EmpTypeDesc = "Field tech", ActiveInd = "y" };

        LegacyGridRules.Normalize("employee-types", entity, before: null);

        Assert.Equal("TECH", entity.EmpTypeCd);
        Assert.Equal("FIELD TECH", entity.EmpTypeDesc);
        Assert.Equal("Y", entity.ActiveInd);
    }

    [Fact]
    public void An_update_converts_only_the_changed_text()
    {
        var entity = new EmpType { EmpTypeCd = "TECH", EmpTypeDesc = "Old mixed Case", ActiveInd = "Y" };
        var before = LegacyGridRules.Snapshot(entity);

        entity.EmpTypeDesc = "New mixed Case";
        LegacyGridRules.Normalize("employee-types", entity, before);
        Assert.Equal("NEW MIXED CASE", entity.EmpTypeDesc);

        entity.EmpTypeDesc = "Kept as stored";
        var untouched = LegacyGridRules.Snapshot(entity);
        LegacyGridRules.Normalize("employee-types", entity, untouched);
        Assert.Equal("Kept as stored", entity.EmpTypeDesc);
    }

    [Fact]
    public void Empty_check_boxes_store_N()
    {
        var entity = new EmpType { EmpTypeCd = "TECH", EmpTypeDesc = "TECH", ActiveInd = "Y", ZoneReqInd = string.Empty, DispatchZoneReqInd = null };

        LegacyGridRules.Normalize("employee-types", entity, before: null);

        Assert.Equal("N", entity.ZoneReqInd);
        Assert.Equal("N", entity.DispatchZoneReqInd);
    }

    [Fact]
    public void Hidden_check_boxes_keep_their_value()
    {
        var entity = new ContractCoverage { ContractCoverCd = "x", ContractCoverageDesc = "d", ActiveInd = "Y", FieldServiceInd = null };

        LegacyGridRules.Normalize("contract-coverages", entity, before: null);

        Assert.Null(entity.FieldServiceInd);
        Assert.Equal("X", entity.ContractCoverCd);
    }

    [Fact]
    public void Display_text_combos_keep_their_case()
    {
        var entity = new ContractCoverage { ContractCoverCd = "c1", ContractCoverageDesc = "desc", SpareDesc = "Customer Spares", LaborProvided = "Acuative" };

        LegacyGridRules.Normalize("contract-coverages", entity, before: null);

        Assert.Equal("Customer Spares", entity.SpareDesc);
        Assert.Equal("Acuative", entity.LaborProvided);
        Assert.Equal("DESC", entity.ContractCoverageDesc);
    }

    [Fact]
    public void Ship_via_and_report_recipients_are_lower_cased()
    {
        var shipVia = new ShipVia { ContractCd = "ABC", CarrierCd = "UPS" };
        var report = new CcRptCodeOff { ToEmail = "Ops@Acuative.COM", Comments = "weekly run" };

        LegacyGridRules.Normalize("ship-via", shipVia, before: null);
        LegacyGridRules.Normalize("automated-reports/code-off", report, before: null);

        Assert.Equal("abc", shipVia.ContractCd);
        Assert.Equal("ups", shipVia.CarrierCd);
        Assert.Equal("ops@acuative.com", report.ToEmail);
        Assert.Equal("WEEKLY RUN", report.Comments);
    }

    [Fact]
    public void Bin_comments_and_resource_values_keep_their_case()
    {
        var bin = new Bin { Rack = "a", Shelf = "b", Comments = "Top shelf" };
        var resource = new AppResource { VarcharValue = "Mixed", TextValue = "Text" };

        LegacyGridRules.Normalize("bins", bin, before: null);
        LegacyGridRules.Normalize("app-resources", resource, before: null);

        Assert.Equal(("A", "B", "Top shelf"), (bin.Rack, bin.Shelf, bin.Comments));
        Assert.Equal(("Mixed", "Text"), (resource.VarcharValue, resource.TextValue));
    }

    [Fact]
    public void Tables_with_a_dedicated_legacy_form_are_not_changed()
    {
        var vendor = new Vendor { VndrName = "acme", VndrEmail = "Sales@Acme.com" };

        LegacyGridRules.Normalize("vendors", vendor, before: null);

        Assert.Equal(("acme", "Sales@Acme.com"), (vendor.VndrName, vendor.VndrEmail));
    }

    [Fact]
    public async Task Lists_are_read_in_seq_num_order_without_blank_rows()
    {
        var items = await BusinessDataLists.ReadAsync(_store, new BusinessDataList("CLNINVFREQ", false));

        Assert.Equal(["D", "W", "E", "M"], items!.Select(item => (string)item.Value));
        Assert.Equal("Daily(Tuesday - Saturday)", items![0].Label);
        Assert.Null(await BusinessDataLists.ReadAsync(_store, new BusinessDataList("NOPE", false)));
    }

    [Theory]
    [InlineData("business-data/PRODIND", "PRODIND", false)]
    [InlineData("/business-data/SPAREIND/display/", "SPAREIND", true)]
    public void A_list_route_round_trips(string route, string root, bool display)
    {
        var list = BusinessDataList.FromRoute(route);

        Assert.Equal(new BusinessDataList(root, display), list);
        Assert.Equal(list, BusinessDataList.FromRoute(list!.Route));
    }

    [Theory]
    [InlineData("countries")]
    [InlineData("business-data")]
    [InlineData("business-data/")]
    [InlineData("business-data/PRODIND/other")]
    public void Other_routes_are_not_lists(string route) => Assert.Null(BusinessDataList.FromRoute(route));

    private static readonly Dictionary<string, Type> Requests = new()
    {
        ["offices"] = typeof(CreateOfficeRequest),
        ["shipping-methods"] = typeof(CreateShipMethodRequest),
        ["country-shipping-methods"] = typeof(CreateCountryShipMethodRequest)
    };

    private static string[] Messages(Error? error, string field) =>
        error?.ValidationErrors is { } details && details.TryGetValue(field, out var messages) ? messages : [];
}
