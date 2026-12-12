using System.Text.Json;
using Acuative.InsideEdge.Application.Setup.Inventory.Contracts;
using Acuative.InsideEdge.Application.Setup.Vendors.Contracts;

namespace Acuative.InsideEdge.UnitTests.Application;

/// <summary>
/// Baseline of the JSON contract (camelCase property names, as ASP.NET Core minimal APIs serialize with
/// JsonSerializerDefaults.Web) of sampled DTOs and request models. The portal depends on these names.
/// </summary>
public sealed class JsonContractBaselineTests
{
    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);

    private static string[] Keys(object value) =>
        JsonDocument.Parse(JsonSerializer.Serialize(value, value.GetType(), Web))
            .RootElement.EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal).ToArray();

    private static string[] Sorted(params string[] names) => names.Order(StringComparer.Ordinal).ToArray();

    [Fact]
    public void VndrTypeDto_serializes_camelCase_names() =>
        Assert.Equal(
            Sorted("vndrTypeCd", "vndrTypeDesc", "activeInd", "lastUpdateUserId", "lastUpdateDt", "rowVersion"),
            Keys(new VndrTypeDto()));

    [Fact]
    public void WhseBinDto_serializes_camelCase_names() =>
        Assert.Equal(
            Sorted("whseId", "rack", "upright", "shelf", "comments", "lastUpdateUserId", "lastUpdateDt", "rowVersion",
                "activeInd", "lastUpdateUserName"),
            Keys(new WhseBinDto()));

    [Fact]
    public void WarehouseDto_serializes_camelCase_names() =>
        Assert.Equal(
            Sorted("whseId", "whseLocation", "whseDesc", "whseAddr1", "whseAddr2", "whseCity", "whseState", "whseZip",
                "whsePhoneNum", "whseCountry", "activeInd", "parentWhseId", "testroomInd", "empId", "depotInd",
                "comments", "lastUpdateUserId", "lastUpdateDt", "rowVersion", "employeeName", "parentWhseDesc",
                "lastUpdateUserName"),
            Keys(new WarehouseDto()));

    [Fact]
    public void Vendor_type_and_bin_request_models_serialize_camelCase_names()
    {
        Assert.Equal(Sorted("vndrTypeCd", "vndrTypeDesc", "activeInd"), Keys(new CreateVndrTypeRequest()));
        Assert.Equal(Sorted("vndrTypeDesc", "activeInd", "rowVersion"), Keys(new UpdateVndrTypeRequest()));
        Assert.Equal(Sorted("whseId", "rack", "upright", "shelf", "comments", "activeInd"), Keys(new CreateWhseBinRequest()));
        Assert.Equal(Sorted("comments", "activeInd", "rowVersion"), Keys(new UpdateWhseBinRequest()));
    }

    [Fact]
    public void Warehouse_request_models_serialize_camelCase_names()
    {
        var create = Sorted("whseLocation", "whseDesc", "whseAddr1", "whseAddr2", "whseCity", "whseState", "whseZip",
            "whsePhoneNum", "whseCountry", "activeInd", "parentWhseId", "testroomInd", "empId", "depotInd", "comments");
        Assert.Equal(create, Keys(new CreateWarehouseRequest()));
        Assert.Equal(Sorted([.. create, "rowVersion"]), Keys(new UpdateWarehouseRequest()));
    }

    [Fact]
    public void Dto_json_round_trips_with_camelCase_values()
    {
        var json = JsonSerializer.Serialize(
            new VndrTypeDto { VndrTypeCd = "AB", VndrTypeDesc = "Desc", ActiveInd = "Y", RowVersion = [1, 2] }, Web);
        using var doc = JsonDocument.Parse(json);
        Assert.Equal("AB", doc.RootElement.GetProperty("vndrTypeCd").GetString());
        Assert.Equal("Y", doc.RootElement.GetProperty("activeInd").GetString());

        var request = JsonSerializer.Deserialize<UpdateVndrTypeRequest>(
            """{"vndrTypeDesc":"X","activeInd":"N","rowVersion":"AQI="}""", Web);
        Assert.Equal("X", request!.VndrTypeDesc);
        Assert.Equal("N", request.ActiveInd);
        Assert.Equal(new byte[] { 1, 2 }, request.RowVersion);
    }
}
