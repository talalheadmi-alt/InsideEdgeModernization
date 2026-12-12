using Acuative.InsideEdge.Application.ScrollingReports.Contracts;
using Acuative.InsideEdge.Application.ScrollingReports.Persistence;

namespace Acuative.InsideEdge.UnitTests.Application.ScrollingReports;

/// <summary>In-memory stand-ins for the Scrolling Reports queries and store, with the arguments of their calls.</summary>
internal sealed class FakeCriticalShipmentQueries : ICriticalShipmentQueries
{
    public List<CriticalShipmentRow> Today { get; } = [];

    public List<CriticalShipmentRow> Late { get; } = [];

    public List<int> Warehouses { get; } = [];

    public Task<IReadOnlyList<CriticalShipmentRow>> GetTodayAsync(int warehouseId, CancellationToken ct = default)
    {
        Warehouses.Add(warehouseId);
        return Task.FromResult<IReadOnlyList<CriticalShipmentRow>>(Today);
    }

    public Task<IReadOnlyList<CriticalShipmentRow>> GetLateAsync(int warehouseId, CancellationToken ct = default)
    {
        Warehouses.Add(warehouseId);
        return Task.FromResult<IReadOnlyList<CriticalShipmentRow>>(Late);
    }
}

internal sealed class FakeOpenStagingTicketQueries : IOpenStagingTicketQueries
{
    public List<OpenStagingTicketRow> Rows { get; } = [];

    public List<int> Warehouses { get; } = [];

    public Task<IReadOnlyList<OpenStagingTicketRow>> GetTicketsAsync(int warehouseId, CancellationToken ct = default)
    {
        Warehouses.Add(warehouseId);
        return Task.FromResult<IReadOnlyList<OpenStagingTicketRow>>(Rows);
    }
}

internal sealed class FakePendingCabinetAssemblyQueries : IPendingCabinetAssemblyQueries
{
    public List<PendingCabinetAssemblyDto> Rows { get; } = [];

    public List<CabinetContractOption> Contracts { get; } = [];

    public List<CabinetProductRow> Products { get; } = [];

    public List<(int Warehouse, int Client, string Contract)> Searches { get; } = [];

    public List<int> ContractClients { get; } = [];

    public List<int> ProductTickets { get; } = [];

    public Task<IReadOnlyList<PendingCabinetAssemblyDto>> SearchAsync(int warehouseId, int clientId, string contractCode, CancellationToken ct = default)
    {
        Searches.Add((warehouseId, clientId, contractCode));
        return Task.FromResult<IReadOnlyList<PendingCabinetAssemblyDto>>(Rows);
    }

    public Task<IReadOnlyList<CabinetContractOption>> GetContractsAsync(int clientId, CancellationToken ct = default)
    {
        ContractClients.Add(clientId);
        return Task.FromResult<IReadOnlyList<CabinetContractOption>>(Contracts);
    }

    public Task<IReadOnlyList<CabinetProductRow>> GetProductsAsync(int ticketNumber, CancellationToken ct = default)
    {
        ProductTickets.Add(ticketNumber);
        return Task.FromResult<IReadOnlyList<CabinetProductRow>>(Products);
    }
}

internal sealed class FakeReleasedProductTicketDb : IReleasedProductTicketQueries, IReleasedProductTicketStore
{
    public List<ReleasedProductTicketRow> Tickets { get; } = [];

    public List<PickingTicketRow> PickingTickets { get; } = [];

    public List<PickingProductRow> Products { get; } = [];

    public List<PickingCommentRow> Comments { get; } = [];

    public List<PickingSerialRow> Serials { get; } = [];

    public List<BinLocationRow> Bins { get; } = [];

    public List<After5PmTicketRow> After5PmTickets { get; } = [];

    public List<After5PmProductRow> After5PmProducts { get; } = [];

    /// <summary>False makes the pick fail as if a ticket was changed meanwhile (legacy error 50010).</summary>
    public bool PickSucceeds { get; set; } = true;

    public List<string> Calls { get; } = [];

    public List<(IReadOnlyList<int> Tickets, int UserId)> Picks { get; } = [];

    public Task<IReadOnlyList<ReleasedProductTicketRow>> GetTicketsAsync(int warehouseId, CancellationToken ct = default)
    {
        Calls.Add($"tickets {warehouseId}");
        return Task.FromResult<IReadOnlyList<ReleasedProductTicketRow>>(Tickets);
    }

    public Task<IReadOnlyList<PickingTicketRow>> GetPickingTicketsAsync(int warehouseId, int ticketNumber, string mode, CancellationToken ct = default)
    {
        Calls.Add($"picking {warehouseId} {ticketNumber} {mode}");
        return Task.FromResult<IReadOnlyList<PickingTicketRow>>(PickingTickets);
    }

    public Task<PickingProducts> GetPickingProductsAsync(int warehouseId, IReadOnlyList<int> ticketNumbers, string mode, CancellationToken ct = default)
    {
        Calls.Add($"products {warehouseId} {string.Join(',', ticketNumbers)} {mode}");
        return Task.FromResult(new PickingProducts(Products, Comments, Serials));
    }

    public Task<IReadOnlyList<BinLocationRow>> GetBinLocationsAsync(int warehouseId, IReadOnlyList<string> productIds, CancellationToken ct = default)
    {
        Calls.Add($"bins {warehouseId} {string.Join(',', productIds)}");
        return Task.FromResult<IReadOnlyList<BinLocationRow>>(Bins);
    }

    public Task<IReadOnlyList<After5PmTicketRow>> GetAfter5PmTicketsAsync(int warehouseId, CancellationToken ct = default)
    {
        Calls.Add($"after5pm {warehouseId}");
        return Task.FromResult<IReadOnlyList<After5PmTicketRow>>(After5PmTickets);
    }

    public Task<IReadOnlyList<After5PmProductRow>> GetAfter5PmProductsAsync(IReadOnlyList<int> ticketNumbers, CancellationToken ct = default)
    {
        Calls.Add($"after5pm products {string.Join(',', ticketNumbers)}");
        return Task.FromResult<IReadOnlyList<After5PmProductRow>>(After5PmProducts);
    }

    public Task<bool> MarkPickedAsync(IReadOnlyList<int> ticketNumbers, int userId, CancellationToken ct = default)
    {
        Calls.Add($"pick {string.Join(',', ticketNumbers)}");
        Picks.Add((ticketNumbers, userId));
        return Task.FromResult(PickSucceeds);
    }
}
