using Acuative.InsideEdge.Application.ScrollingReports.Contracts;

namespace Acuative.InsideEdge.Application.ScrollingReports.Persistence;

/// <summary>A row of usp_ViewProducts (screen 'PendingCabinetAssemblies') as the procedure returns it.</summary>
public sealed record CabinetProductRow(string ProductId, string? ManufacturerName, string? ClientOwnedIndicator, string? ProductTypeDescription, int QuantityOrdered, string? Comments);

/// <summary>Reads of the Pending Cabinet Assemblies screen.</summary>
public interface IPendingCabinetAssemblyQueries
{
    /// <summary>
    /// LINQ port of the legacy SR_PendingCabinetAssemblies.sql: open cabinet (CAB) product tickets of the warehouse whose
    /// T-EFI-INSTALL labor ticket is on hold, optionally of one client (clientId 0 = all) and contract ("" = all),
    /// ordered by start date and last received date.
    /// </summary>
    Task<IReadOnlyList<PendingCabinetAssemblyDto>> SearchAsync(int warehouseId, int clientId, string contractCode, CancellationToken ct = default);

    /// <summary>Legacy usp_BillingAssurance_GetClientContractDetails ('NONE', client): the contracts of an active client.</summary>
    Task<IReadOnlyList<CabinetContractOption>> GetContractsAsync(int clientId, CancellationToken ct = default);

    /// <summary>usp_ViewProducts @iTicketNum, 'PendingCabinetAssemblies': the products of the product ticket and their serials.</summary>
    Task<IReadOnlyList<CabinetProductRow>> GetProductsAsync(int ticketNumber, CancellationToken ct = default);
}
