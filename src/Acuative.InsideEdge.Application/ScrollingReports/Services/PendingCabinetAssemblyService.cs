using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Interfaces.Identity;
using Acuative.InsideEdge.Application.ScrollingReports.Contracts;
using Acuative.InsideEdge.Application.ScrollingReports.Persistence;
using Acuative.InsideEdge.Application.Setup.Inventory.Persistence;
using Acuative.InsideEdge.SharedKernel.Results;
using Microsoft.Extensions.Options;

namespace Acuative.InsideEdge.Application.ScrollingReports.Services;

/// <summary>
/// Pending Cabinet Assemblies (legacy ScrollingReport\PendingCabinetAssemblies with PendingCabinetAssembliesSrch).
/// Retrieve lists the open cabinet product tickets of a warehouse waiting for their EFI install, optionally of one
/// client and contract. A client without contracts is refused by the search panel (legacy "No Records found.").
/// View Products shows the products of a ticket; the owner is TLS for an Acuative product and Client otherwise.
/// </summary>
public sealed class PendingCabinetAssemblyService(
    IPendingCabinetAssemblyQueries queries,
    IWarehouseQueries warehouses,
    IPermissionService permissions,
    ICurrentUser currentUser,
    IOptions<ScrollingReportOptions> options,
    TimeProvider timeProvider) : IPendingCabinetAssemblyService
{
    public Task<ScrollingReportOptionsDto> GetOptionsAsync(CancellationToken ct = default) =>
        ScrollingReportRules.OptionsAsync(
            warehouses,
            permissions,
            currentUser,
            LegacyMenus.PendingCabinetAssemblies,
            LegacyMenus.PendingCabinetAssembliesRefreshOperation,
            ScrollingReportRules.CabinetRefreshSeconds(options.Value.PendingCabinetAssembliesRefreshSeconds),
            ct);

    public async Task<IReadOnlyList<CabinetContractOption>> GetContractsAsync(int? clientId, CancellationToken ct = default) =>
        clientId is > 0 ? await queries.GetContractsAsync(clientId.Value, ct) : [];

    public async Task<Result<ScrollingReportRows<PendingCabinetAssemblyDto>>> SearchAsync(PendingCabinetAssemblySearch search, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(search);
        var errors = new FieldErrors();
        var warehouse = ScrollingReportRules.Warehouse(search.WarehouseId, errors);
        if (errors.ToError() is { } invalid)
        {
            return invalid;
        }

        // Legacy search panel: client 0 means every client, and a contract only counts with a client.
        var clientId = search.ClientId is > 0 ? search.ClientId.Value : 0;
        var contractCode = clientId > 0 ? search.ContractCode?.Trim() ?? string.Empty : string.Empty;
        var rows = await queries.SearchAsync(warehouse!.Value, clientId, contractCode, ct);
        return new ScrollingReportRows<PendingCabinetAssemblyDto>(timeProvider.GetLocalNow().DateTime, rows);
    }

    public async Task<IReadOnlyList<CabinetProductDto>> GetProductsAsync(int ticketNumber, CancellationToken ct = default)
    {
        var rows = await queries.GetProductsAsync(ticketNumber, ct);
        return [.. rows.Select(ToDto)];
    }

    internal static CabinetProductDto ToDto(CabinetProductRow row) =>
        new(
            row.ProductId,
            row.ManufacturerName,
            ScrollingReportRules.Is(row.ClientOwnedIndicator, "N") ? "TLS" : "Client",
            row.ProductTypeDescription,
            row.QuantityOrdered,
            row.Comments);
}
