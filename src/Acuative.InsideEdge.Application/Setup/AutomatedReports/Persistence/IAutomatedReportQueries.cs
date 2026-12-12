using Acuative.InsideEdge.Application.Setup.AutomatedReports.Contracts;

namespace Acuative.InsideEdge.Application.Setup.AutomatedReports.Persistence;

/// <summary>Read-only queries of the Client Inventory and Client Receiving report screens: lookups and save checks.</summary>
public interface IAutomatedReportQueries
{
    /// <summary>Every client (legacy GetClientList has no filter), ordered by name.</summary>
    Task<IReadOnlyList<ReportClientOption>> GetClientsAsync(CancellationToken ct = default);

    Task<bool> ClientExistsAsync(int clientId, CancellationToken ct = default);

    /// <summary>Contracts of the client with end_dt in the future (the legacy picker), ordered by code.</summary>
    Task<IReadOnlyList<ReportContractOption>> GetActiveContractsAsync(int clientId, CancellationToken ct = default);

    /// <summary>Every contract code of the client (save check: a code must belong to the client).</summary>
    Task<IReadOnlyList<string>> GetContractCodesAsync(int clientId, CancellationToken ct = default);

    /// <summary>Active sub-clients of the client, ordered by id (the legacy picker).</summary>
    Task<IReadOnlyList<ReportSubclientOption>> GetActiveSubclientsAsync(int clientId, CancellationToken ct = default);

    /// <summary>Every sub-client id of the client (save check).</summary>
    Task<IReadOnlyList<int>> GetSubclientIdsAsync(int clientId, CancellationToken ct = default);

    /// <summary>Active serial attributes of active prod_ser_attribute templates, in template and attribute order.</summary>
    Task<IReadOnlyList<SerialAttributeOption>> GetSerialAttributesAsync(CancellationToken ct = default);

    /// <summary>app_lookup rows of one group ordered by seq_num (legacy AppLookupComponent.GetList).</summary>
    Task<IReadOnlyList<AppLookupOption>> GetAppLookupAsync(string groupName, CancellationToken ct = default);
}
