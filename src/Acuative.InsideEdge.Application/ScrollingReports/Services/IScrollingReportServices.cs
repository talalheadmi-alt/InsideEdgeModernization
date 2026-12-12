using Acuative.InsideEdge.Application.ScrollingReports.Contracts;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.Application.ScrollingReports.Services;

/// <summary>Critical Shipments (legacy menu "CriticalShipments").</summary>
public interface ICriticalShipmentService
{
    Task<ScrollingReportOptionsDto> GetOptionsAsync(CancellationToken ct = default);

    /// <summary>The legacy Retrieve: today's and late shipments of the warehouse.</summary>
    Task<Result<CriticalShipmentsDto>> GetAsync(int? warehouseId, CancellationToken ct = default);
}

/// <summary>Open Staging Tickets (legacy menu "Staging Tickets").</summary>
public interface IOpenStagingTicketService
{
    Task<ScrollingReportOptionsDto> GetOptionsAsync(CancellationToken ct = default);

    Task<Result<ScrollingReportRows<OpenStagingTicketDto>>> GetAsync(int? warehouseId, CancellationToken ct = default);
}

/// <summary>Pending Cabinet Assemblies (legacy menu "PendingCabinetAssemblies").</summary>
public interface IPendingCabinetAssemblyService
{
    Task<ScrollingReportOptionsDto> GetOptionsAsync(CancellationToken ct = default);

    /// <summary>The contracts of the entered client (empty for no client or a client without contracts).</summary>
    Task<IReadOnlyList<CabinetContractOption>> GetContractsAsync(int? clientId, CancellationToken ct = default);

    Task<Result<ScrollingReportRows<PendingCabinetAssemblyDto>>> SearchAsync(PendingCabinetAssemblySearch search, CancellationToken ct = default);

    /// <summary>The legacy View Products dialog of a product ticket.</summary>
    Task<IReadOnlyList<CabinetProductDto>> GetProductsAsync(int ticketNumber, CancellationToken ct = default);
}

/// <summary>Released Product Tickets (legacy menu "Released Product Tickets").</summary>
public interface IReleasedProductTicketService
{
    Task<ScrollingReportOptionsDto> GetOptionsAsync(CancellationToken ct = default);

    Task<Result<ScrollingReportRows<ReleasedProductTicketDto>>> GetAsync(int? warehouseId, CancellationToken ct = default);

    /// <summary>
    /// Print Picking Tickets: sets every released ticket of the warehouse to Picked and returns their picking tickets
    /// (empty when none is released). Conflict when a ticket was changed by someone else meanwhile.
    /// </summary>
    Task<Result<IReadOnlyList<PickingTicketDto>>> PrintPickingTicketsAsync(PrintPickingTicketsRequest request, CancellationToken ct = default);

    /// <summary>Reprint: the picking ticket of one ticket with its current status (empty when the ticket is not found).</summary>
    Task<Result<IReadOnlyList<PickingTicketDto>>> ReprintAsync(int? warehouseId, int ticketNumber, CancellationToken ct = default);

    /// <summary>Print 5 PM Report: the released and picked tickets not on hold with their products.</summary>
    Task<Result<IReadOnlyList<After5PmTicketDto>>> GetAfter5PmReportAsync(int? warehouseId, CancellationToken ct = default);
}
