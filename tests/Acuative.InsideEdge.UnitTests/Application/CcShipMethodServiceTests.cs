using Acuative.InsideEdge.Application;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Catalog;
using Acuative.InsideEdge.Application.Setup.Shipping.Contracts;
using Acuative.InsideEdge.Application.Setup.Shipping.Persistence;
using Acuative.InsideEdge.Application.Setup.Shipping.Services;
using Acuative.InsideEdge.Application.Setup.Shipping.Validators;
using Acuative.InsideEdge.Domain.Setup.Shipping;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.UnitTests.Application;

/// <summary>Client Shipping Markup (cc_ship_method): logical key, duplicate check, read-only keys, concurrency.</summary>
public sealed class CcShipMethodServiceTests
{
    private static readonly byte[] Version = [0, 0, 0, 0, 0, 0, 0, 9];
    private static readonly DateTimeOffset Now = new(2026, 5, 1, 10, 30, 0, TimeSpan.Zero);
    private readonly FakeShipMethodQueries _queries = new();
    private readonly CcShipMethodService _service;

    public CcShipMethodServiceTests()
    {
        DependencyInjection.ConfigureValidation();
        _service = new CcShipMethodService(
            new StubUnitOfWork<CcShipMethod>(new StubRepository<CcShipMethod>()),
            new KeyReader(_queries),
            new CreateCcShipMethodRequestValidator(),
            new UpdateCcShipMethodRequestValidator(),
            _queries,
            new FakeCurrentUser(42),
            new FixedTimeProvider(Now));
    }

    private static CreateCcShipMethodRequest Valid() => new() { ClientId = 19, ContractCd = " ATTS001 ", ShipCd = "ups", MarkupPct = 12.5m };

    private static string[] Errors<T>(Result<T> result, string field)
    {
        Assert.True(result.IsFailure, "Expected a validation failure.");
        Assert.Equal("validation.failed", result.Error.Code);
        return result.Error.ValidationErrors!.GetValueOrDefault(field) ?? [];
    }

    [Fact]
    public async Task Client_shipping_code_and_markup_are_required_and_the_contract_is_optional()
    {
        var result = await _service.CreateAsync(new CreateCcShipMethodRequest());

        Assert.Equal(["Client ID is required."], Errors(result, "ClientId"));
        Assert.Equal(["Shipping Code is required."], Errors(result, "ShipCd"));
        Assert.Equal(["Markup Percentage is required."], Errors(result, "MarkupPct"));
        Assert.False(result.Error.ValidationErrors!.ContainsKey("ContractCd"));
    }

    [Fact]
    public async Task The_markup_fits_decimal_5_2()
    {
        var request = Valid();
        request.MarkupPct = 1000m;

        Assert.Single(Errors(await _service.CreateAsync(request), "MarkupPct"));
    }

    [Fact]
    public async Task Create_inserts_with_the_audit_values_and_an_empty_contract_key_for_every_contract()
    {
        var request = Valid();
        request.ContractCd = "  ";

        var result = await _service.CreateAsync(request);

        Assert.True(result.IsSuccess);
        var row = Assert.Single(_queries.Rows);
        Assert.Equal(new CcShipMethodKey(19, string.Empty, "UPS"), row.Key);
        Assert.Equal(12.5m, row.Markup);
        Assert.Equal(42, row.UserId);
        Assert.Equal(new DateTime(2026, 5, 1, 10, 30, 0), row.UpdatedAt);
        Assert.Null(result.Value.ContractCd);
    }

    [Fact]
    public async Task The_same_client_contract_and_shipping_code_is_a_duplicate()
    {
        Assert.True((await _service.CreateAsync(Valid())).IsSuccess);

        var again = await _service.CreateAsync(Valid());

        Assert.Equal("record.duplicate", again.Error.Code);
        Assert.Single(_queries.Rows);
    }

    [Fact]
    public async Task Unknown_client_contract_and_shipping_method_are_rejected()
    {
        var badClient = Valid();
        badClient.ClientId = 5;
        Assert.Equal(["The client does not exist."], Errors(await _service.CreateAsync(badClient), "ClientId"));

        var badContract = Valid();
        badContract.ContractCd = "OTHER";
        Assert.Equal(["The contract does not belong to the client."], Errors(await _service.CreateAsync(badContract), "ContractCd"));

        var badShip = Valid();
        badShip.ShipCd = "ZZZ";
        Assert.Equal(["The shipping method does not exist."], Errors(await _service.CreateAsync(badShip), "ShipCd"));
        Assert.Empty(_queries.Rows);
    }

    [Fact]
    public async Task Update_changes_only_the_markup_and_reports_conflicts_and_missing_rows()
    {
        await _service.CreateAsync(Valid());

        var updated = await _service.UpdateAsync([19, "ATTS001", "ups"], new UpdateCcShipMethodRequest { MarkupPct = 3m, RowVersion = Version });
        Assert.True(updated.IsSuccess);
        Assert.Equal(3m, _queries.Rows[0].Markup);

        _queries.RejectUpdates = true;
        var conflict = await _service.UpdateAsync([19, "ATTS001", "UPS"], new UpdateCcShipMethodRequest { MarkupPct = 4m, RowVersion = Version });
        Assert.Equal("record.concurrency_conflict", conflict.Error.Code);

        var missing = await _service.UpdateAsync([19, "", "UPS"], new UpdateCcShipMethodRequest { MarkupPct = 4m, RowVersion = Version });
        Assert.Equal("record.not_found", missing.Error.Code);
    }

    [Fact]
    public void The_catalog_routes_the_menu_without_delete()
    {
        var table = SetupCatalog.FindByMenuName("Client Shipping Methods")!;
        Assert.Equal("client-shipping-markup", table.Route);
        Assert.Equal("Client Shipping Markup", table.Title);
        Assert.Equal(SetupDeleteMode.None, table.DeleteMode);
        Assert.True(table.CanUpdate);
    }

    private sealed record StoredRow(CcShipMethodKey Key, decimal Markup, int UserId, DateTime UpdatedAt);

    private sealed class FakeShipMethodQueries : ICcShipMethodQueries
    {
        public List<StoredRow> Rows { get; } = [];

        public bool RejectUpdates { get; set; }

        public Task<bool> ExistsAsync(CcShipMethodKey key, CancellationToken ct = default) => Task.FromResult(Rows.Any(r => r.Key == key));

        public Task<int> InsertAsync(CcShipMethodKey key, decimal markupPct, int lastUpdateUserId, DateTime lastUpdateDt, CancellationToken ct = default)
        {
            Rows.Add(new StoredRow(key, markupPct, lastUpdateUserId, lastUpdateDt));
            return Task.FromResult(1);
        }

        public Task<int> UpdateMarkupAsync(CcShipMethodKey key, decimal markupPct, byte[] rowVersion, int lastUpdateUserId, DateTime lastUpdateDt, CancellationToken ct = default)
        {
            var index = Rows.FindIndex(r => r.Key == key);
            if (index < 0 || RejectUpdates)
            {
                return Task.FromResult(0);
            }

            Rows[index] = Rows[index] with { Markup = markupPct, UserId = lastUpdateUserId, UpdatedAt = lastUpdateDt };
            return Task.FromResult(1);
        }

        public Task<bool> ClientExistsAsync(int clientId, CancellationToken ct = default) => Task.FromResult(clientId == 19);

        public Task<bool> ContractExistsAsync(int clientId, string contractCd, CancellationToken ct = default) =>
            Task.FromResult(clientId == 19 && contractCd == "ATTS001");

        public Task<bool> ShipMethodExistsAsync(string shipCd, CancellationToken ct = default) => Task.FromResult(shipCd == "UPS");

        public Task<IReadOnlyList<ShipMarkupClientOption>> GetClientsAsync(CancellationToken ct = default) => throw new NotSupportedException();

        public Task<IReadOnlyList<ShipMarkupContractOption>> GetContractsAsync(int? clientId, CancellationToken ct = default) => throw new NotSupportedException();

        public Task<IReadOnlyList<ShipMarkupMethodOption>> GetShipMethodsAsync(CancellationToken ct = default) => throw new NotSupportedException();
    }

    /// <summary>Reads a stored row back by its key values the way CcShipMethodReadRepository does.</summary>
    private sealed class KeyReader(FakeShipMethodQueries queries) : IReadRepository<CcShipMethod>
    {
        public Task<Result<PagedResult<TDto>>> GetPageAsync<TDto>(PageRequest request, CancellationToken ct = default) where TDto : class =>
            throw new NotSupportedException();

        public Task<TDto?> GetByKeyAsync<TDto>(object[] keyValues, CancellationToken ct = default) where TDto : class
        {
            var key = new CcShipMethodKey((int)keyValues[0], (string)keyValues[1], (string)keyValues[2]);
            var row = queries.Rows.FirstOrDefault(r => r.Key == key);
            object? dto = row is null
                ? null
                : new CcShipMethodDto
                {
                    ClientId = key.ClientId,
                    ContractCd = key.ContractCd.Length == 0 ? null : key.ContractCd,
                    ShipCd = key.ShipCd,
                    MarkupPct = row.Markup
                };
            return Task.FromResult((TDto?)dto);
        }
    }
}
