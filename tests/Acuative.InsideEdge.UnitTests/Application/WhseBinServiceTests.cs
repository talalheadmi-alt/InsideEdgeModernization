using Acuative.InsideEdge.Application;
using Acuative.InsideEdge.Application.Setup.Inventory.Contracts;
using Acuative.InsideEdge.Application.Setup.Inventory.Persistence;
using Acuative.InsideEdge.Application.Setup.Inventory.Services;
using Acuative.InsideEdge.Application.Setup.Inventory.Validators;
using Acuative.InsideEdge.Domain.Setup.Inventory;

namespace Acuative.InsideEdge.UnitTests.Application;

/// <summary>A new warehouse bin needs an active parent warehouse and an existing bin location (field errors, not a FK failure).</summary>
public sealed class WhseBinServiceTests
{
    private readonly FakeWarehouseQueries _queries = new();
    private readonly StubRepository<WhseBin> _repository = new() { KeyGenerated = false };
    private readonly WhseBinService _service;

    public WhseBinServiceTests()
    {
        DependencyInjection.ConfigureValidation();
        _service = new WhseBinService(
            new StubUnitOfWork<WhseBin>(_repository), new StubReadRepository<WhseBin>(),
            new CreateWhseBinRequestValidator(), new UpdateWhseBinRequestValidator(), _queries);

        _queries.Warehouses[1] = new WarehouseFacts(1, "Y", null, null);
        _queries.Bins.Add(("A", 3, "B"));
    }

    private static CreateWhseBinRequest Request(int whseId = 1, string rack = "A", byte upright = 3, string shelf = "B") =>
        new() { WhseId = whseId, Rack = rack, Upright = upright, Shelf = shelf };

    [Fact]
    public async Task A_valid_bin_is_saved_with_upper_case_rack_and_shelf_and_active_by_default()
    {
        var result = await _service.CreateAsync(Request(rack: "a", shelf: " b "));

        Assert.True(result.IsSuccess, result.IsFailure ? result.Error.Message : null);
        Assert.Equal(("A", (byte)3, "B"), Assert.Single(_queries.BinChecks));
        var saved = Assert.Single(_repository.Added);
        Assert.Equal("A", saved.Rack);
        Assert.Equal("B", saved.Shelf);
        Assert.Equal("Y", saved.ActiveInd);
    }

    [Fact]
    public async Task An_unknown_warehouse_is_a_field_error()
    {
        var result = await _service.CreateAsync(Request(whseId: 404));

        Assert.Equal("validation.failed", result.Error.Code);
        Assert.Equal(["The warehouse does not exist, is not active, or is not a parent warehouse."], result.Error.ValidationErrors!["WhseId"]);
        Assert.Empty(_repository.Added);
    }

    [Theory]
    [InlineData("N", null, null)]
    [InlineData("Y", 5, null)]
    [InlineData("Y", null, 1)]
    public async Task The_warehouse_must_be_an_active_parent_warehouse(string active, int? empId, int? parent)
    {
        _queries.Warehouses[2] = new WarehouseFacts(2, active, empId, parent);

        var result = await _service.CreateAsync(Request(whseId: 2));

        Assert.True(result.Error.ValidationErrors!.ContainsKey("WhseId"));
    }

    [Fact]
    public async Task A_rack_upright_shelf_that_is_not_a_bin_is_a_field_error()
    {
        var result = await _service.CreateAsync(Request(upright: 4));

        Assert.Equal(["This rack, upright and shelf is not a bin location."], result.Error.ValidationErrors!["Rack"]);
        Assert.False(result.Error.ValidationErrors.ContainsKey("WhseId"));
        Assert.Empty(_repository.Added);
    }
}
