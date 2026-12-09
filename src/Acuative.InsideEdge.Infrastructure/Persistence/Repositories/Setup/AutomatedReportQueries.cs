using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Dapper;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Repositories.Setup;

/// <summary>Parameterized read-only SQL of the Client Inventory / Client Receiving report screens (legacy component queries).</summary>
public sealed class AutomatedReportQueries(IDapperContext dapper) : IAutomatedReportQueries
{
    public Task<IReadOnlyList<ReportClientOption>> GetClientsAsync(CancellationToken ct = default) =>
        dapper.QueryAsync<ReportClientOption>(
            "SELECT [client_id] AS ClientId, RTRIM(ISNULL([client_name], '')) AS ClientName, ISNULL(RTRIM([active_ind]), 'N') AS ActiveInd " +
            "FROM [dbo].[client] ORDER BY [client_name], [client_id];",
            ct: ct);

    public async Task<bool> ClientExistsAsync(int clientId, CancellationToken ct = default) =>
        await dapper.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM [dbo].[client] WHERE [client_id] = @clientId;", new { clientId }, ct: ct) > 0;

    public Task<IReadOnlyList<ReportContractOption>> GetActiveContractsAsync(int clientId, CancellationToken ct = default) =>
        dapper.QueryAsync<ReportContractOption>(
            "SELECT [client_id] AS ClientId, RTRIM([contract_cd]) AS ContractCd, [contract_name] AS ContractName, CAST([end_dt] AS datetime) AS EndDt " +
            "FROM [dbo].[client_contract] WHERE [client_id] = @clientId AND [end_dt] > GETDATE() ORDER BY [contract_cd];",
            new { clientId },
            ct: ct);

    public Task<IReadOnlyList<string>> GetContractCodesAsync(int clientId, CancellationToken ct = default) =>
        dapper.QueryAsync<string>(
            "SELECT RTRIM([contract_cd]) FROM [dbo].[client_contract] WHERE [client_id] = @clientId;", new { clientId }, ct: ct);

    public Task<IReadOnlyList<ReportSubclientOption>> GetActiveSubclientsAsync(int clientId, CancellationToken ct = default) =>
        dapper.QueryAsync<ReportSubclientOption>(
            "SELECT [subclient_id] AS SubclientId, RTRIM(ISNULL([subclient_name], '')) AS SubclientName " +
            "FROM [dbo].[subclient] WHERE [client_id] = @clientId AND [active_ind] = 'Y' ORDER BY [subclient_id];",
            new { clientId },
            ct: ct);

    public Task<IReadOnlyList<int>> GetSubclientIdsAsync(int clientId, CancellationToken ct = default) =>
        dapper.QueryAsync<int>("SELECT [subclient_id] FROM [dbo].[subclient] WHERE [client_id] = @clientId;", new { clientId }, ct: ct);

    public Task<IReadOnlyList<SerialAttributeOption>> GetSerialAttributesAsync(CancellationToken ct = default) =>
        dapper.QueryAsync<SerialAttributeOption>(
            "SELECT CONCAT(a.[template_id], '-', a.[attribute_id]) AS Id, CONCAT(RTRIM(t.[template_name]), ' - ', RTRIM(a.[attribute_name])) AS Label " +
            "FROM [dbo].[app_attribute] a INNER JOIN [dbo].[app_attribute_template] t ON a.[template_id] = t.[template_id] " +
            "WHERE t.[table_name] = 'prod_ser_attribute' AND a.[active_ind] = 'Y' AND t.[active_ind] = 'Y' " +
            "ORDER BY t.[seq_num], a.[seq_num];",
            ct: ct);

    public Task<IReadOnlyList<AppLookupOption>> GetAppLookupAsync(string groupName, CancellationToken ct = default) =>
        dapper.QueryAsync<AppLookupOption>(
            "SELECT TRY_CAST([lookup_val] AS int) AS Value, RTRIM(ISNULL([lookup_desc], '')) AS Label FROM [dbo].[app_lookup] " +
            "WHERE [group_name] = @groupName AND TRY_CAST([lookup_val] AS int) IS NOT NULL ORDER BY [seq_num];",
            new { groupName = new DbString { Value = groupName, IsAnsi = true } },
            ct: ct);
}
