using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Dapper;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Repositories.Setup;

/// <summary>Parameterized read-only SQL over the legacy warehouse, employee, country, state and bin tables.</summary>
public sealed class WarehouseQueries(IDapperContext dapper) : IWarehouseQueries
{
    public async Task<bool> IsActiveCountryAsync(string country, CancellationToken ct = default) =>
        await dapper.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM [dbo].[country] WHERE [country] = @country AND [active_ind] = 'Y';",
            new { country = Ansi(country) }, ct: ct) > 0;

    public async Task<EmployeeFacts?> FindEmployeeAsync(int empId, CancellationToken ct = default)
    {
        var exists = await dapper.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM [dbo].[employee] WHERE [emp_id] = @empId;", new { empId }, ct: ct) > 0;
        if (!exists)
        {
            return null;
        }

        var types = await dapper.QueryAsync<string>(
            "SELECT RTRIM([emp_type_cd]) FROM [dbo].[emp_emp_type] WHERE [emp_id] = @empId;", new { empId }, ct: ct);
        return new EmployeeFacts(empId, types);
    }

    public Task<int?> FindOtherNonDepotWarehouseAsync(int empId, int? excludeWhseId, CancellationToken ct = default) =>
        dapper.QuerySingleOrDefaultAsync<int?>(
            "SELECT TOP (1) [whse_id] FROM [dbo].[warehouse] " +
            "WHERE [emp_id] = @empId AND [depot_ind] = 'N' AND (@excludeWhseId IS NULL OR [whse_id] <> @excludeWhseId) " +
            "ORDER BY [whse_id];",
            new { empId, excludeWhseId }, ct: ct);

    public async Task<int> CountTestRoomsAsync(int parentWhseId, int? excludeWhseId, CancellationToken ct = default) =>
        await dapper.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM [dbo].[warehouse] " +
            "WHERE [parent_whse_id] = @parentWhseId AND [testroom_ind] = 'Y' AND (@excludeWhseId IS NULL OR [whse_id] <> @excludeWhseId);",
            new { parentWhseId, excludeWhseId }, ct: ct);

    public Task<WarehouseFacts?> FindWarehouseAsync(int whseId, CancellationToken ct = default) =>
        dapper.QuerySingleOrDefaultAsync<WarehouseFacts>(
            "SELECT [whse_id] AS WhseId, RTRIM([active_ind]) AS ActiveInd, [emp_id] AS EmpId, [parent_whse_id] AS ParentWhseId " +
            "FROM [dbo].[warehouse] WHERE [whse_id] = @whseId;",
            new { whseId }, ct: ct);

    public async Task<bool> BinExistsAsync(string rack, byte upright, string shelf, CancellationToken ct = default) =>
        await dapper.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM [dbo].[bin] WHERE [rack] = @rack AND [upright] = @upright AND [shelf] = @shelf;",
            new { rack = Ansi(rack), upright, shelf = Ansi(shelf) }, ct: ct) > 0;

    public Task<IReadOnlyList<SubWarehouseDto>> GetSubWarehousesAsync(int parentWhseId, CancellationToken ct = default) =>
        dapper.QueryAsync<SubWarehouseDto>(
            "SELECT [whse_id] AS WhseId, [whse_desc] AS WhseDesc, ISNULL(NULLIF(RTRIM([testroom_ind]), ''), 'N') AS TestroomInd, " +
            "RTRIM([whse_phone_num]) AS WhsePhoneNum " +
            "FROM [dbo].[warehouse] WHERE [emp_id] IS NULL AND [parent_whse_id] = @parentWhseId ORDER BY [whse_id];",
            new { parentWhseId }, ct: ct);

    public Task<IReadOnlyList<ParentWarehouseOption>> GetParentWarehousesAsync(CancellationToken ct = default) =>
        dapper.QueryAsync<ParentWarehouseOption>(
            "SELECT [whse_id] AS WhseId, [whse_desc] AS WhseDesc, [whse_addr_1] AS WhseAddr1, [whse_city] AS WhseCity, " +
            "RTRIM([whse_state]) AS WhseState, RTRIM([whse_zip]) AS WhseZip " +
            "FROM [dbo].[warehouse] WHERE [active_ind] = 'Y' AND [emp_id] IS NULL AND [parent_whse_id] IS NULL ORDER BY [whse_id];",
            ct: ct);

    public Task<IReadOnlyList<WarehouseEmployeeOption>> GetEmployeesAsync(CancellationToken ct = default) =>
        dapper.QueryAsync<WarehouseEmployeeOption>(
            "SELECT e.[emp_id] AS EmpId, RTRIM(e.[emp_last_name]) + ', ' + RTRIM(ISNULL(e.[emp_first_name], '')) AS EmpName, " +
            "RTRIM(t.[emp_type_cd]) AS EmpTypeCd, RTRIM(e.[active_ind]) AS ActiveInd " +
            "FROM [dbo].[employee] e JOIN [dbo].[emp_emp_type] t ON t.[emp_id] = e.[emp_id] " +
            "WHERE e.[emp_last_name] <> '' ORDER BY e.[emp_id], t.[emp_type_cd];",
            ct: ct);

    public Task<IReadOnlyList<WarehouseCountryOption>> GetCountriesAsync(CancellationToken ct = default) =>
        dapper.QueryAsync<WarehouseCountryOption>(
            "SELECT RTRIM([country]) AS CountryCode, [country_name] AS CountryName, [zip_mask] AS ZipMask, [phone_mask] AS PhoneMask, " +
            "ISNULL(RTRIM([state_req_ind]), 'N') AS StateReqInd " +
            "FROM [dbo].[country] WHERE [active_ind] = 'Y' ORDER BY [country_name], [country];",
            ct: ct);

    public Task<IReadOnlyList<WarehouseStateOption>> GetStatesAsync(string? country, CancellationToken ct = default) =>
        dapper.QueryAsync<WarehouseStateOption>(
            "SELECT RTRIM([state]) AS StateCode, [state_name] AS StateName, ISNULL(RTRIM([country]), '') AS Country " +
            "FROM [dbo].[state] WHERE [active_ind] = 'Y' AND (@country IS NULL OR [country] = @country) ORDER BY [state_name], [state];",
            new { country = Ansi(country) }, ct: ct);

    public Task<IReadOnlyList<string>> GetBinRacksAsync(CancellationToken ct = default) =>
        dapper.QueryAsync<string>("SELECT DISTINCT RTRIM([rack]) AS [rack] FROM [dbo].[bin] ORDER BY [rack];", ct: ct);

    public Task<IReadOnlyList<byte>> GetBinUprightsAsync(CancellationToken ct = default) =>
        dapper.QueryAsync<byte>("SELECT DISTINCT [upright] FROM [dbo].[bin] ORDER BY [upright];", ct: ct);

    public Task<IReadOnlyList<string>> GetBinShelvesAsync(CancellationToken ct = default) =>
        dapper.QueryAsync<string>("SELECT DISTINCT RTRIM([shelf]) AS [shelf] FROM [dbo].[bin] ORDER BY [shelf];", ct: ct);

    public Task<IReadOnlyList<BinLocationOption>> GetBinLocationsAsync(string? rack, byte? upright, CancellationToken ct = default) =>
        dapper.QueryAsync<BinLocationOption>(
            "SELECT RTRIM([rack]) AS Rack, [upright] AS Upright, RTRIM([shelf]) AS Shelf FROM [dbo].[bin] " +
            "WHERE (@rack IS NULL OR [rack] = @rack) AND (@upright IS NULL OR [upright] = @upright) " +
            "ORDER BY [rack], [upright], [shelf];",
            new { rack = Ansi(rack), upright }, ct: ct);

    private static DbString? Ansi(string? value) => value is null ? null : new DbString { Value = value, IsAnsi = true };
}
