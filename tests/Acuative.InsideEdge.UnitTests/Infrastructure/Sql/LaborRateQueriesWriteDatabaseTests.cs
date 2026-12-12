using Acuative.InsideEdge.Application.Setup.Labor.Contracts;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Labor.Queries;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>
/// The writes of the labor rates (save changes and copy from another contract) against the local copy of the legacy
/// database, each scenario in its own rolled-back transaction: the outcome and the rows as they are afterwards (see
/// <see cref="ResultSnapshot"/>).
/// </summary>
[Collection(LocalDatabaseCollection.Name)]
public sealed class LaborRateQueriesWriteDatabaseTests
{
    private const int UserId = 4242;

    private const string ContractRows =
        "SELECT [day_id], [hour_id], [client_id], [contract_cd], [straight_time_rate], [minimum_billing_hours], [last_update_userid], [last_update_dt], [curr_timestamp] " +
        "FROM [dbo].[cc_labor_rates] WHERE [client_id] = @clientId AND [contract_cd] = @contractCode ORDER BY [hour_id], [day_id];";

    private const string CellRows =
        "SELECT [day_id], [hour_id], [client_id], [contract_cd], [straight_time_rate], [minimum_billing_hours], [last_update_userid], [last_update_dt], [curr_timestamp] " +
        "FROM [dbo].[cc_labor_rates] WHERE [client_id] = @clientId AND [contract_cd] = @contractCode AND [day_id] = @dayId AND [hour_id] = @hourId;";

    private const string ContractSummary =
        "SELECT COUNT(*) AS [rates], SUM([straight_time_rate]) AS [rate_total], SUM([minimum_billing_hours]) AS [hour_total], " +
        "MAX([last_update_dt]) AS [last_update], CHECKSUM_AGG(CHECKSUM([day_id], [hour_id], [straight_time_rate], [minimum_billing_hours], [last_update_userid])) AS [checksum] " +
        "FROM [dbo].[cc_labor_rates] WHERE [client_id] = @clientId AND [contract_cd] = @contractCode;";

    private sealed record Contract(int ClientId, string ContractCode);

    private sealed record Cell(byte DayId, byte HourId);

    /// <summary>The contracts and cells every scenario uses, found by lookups (never by the code under test).</summary>
    private sealed record Inputs(Contract Target, Cell Existing, Cell Neighbour, Cell Missing, Contract Source, Contract Empty, int UnknownClientId);

    [LocalDatabaseFact]
    public async Task Labor_rate_writes_have_the_recorded_outcome_and_rows()
    {
        var snapshot = new ResultSnapshot("LaborRateQueriesWrites");
        Inputs inputs;
        await using (var lookup = await LocalDatabase.OpenAsync())
        {
            inputs = await FindInputsAsync(lookup);
        }

        var target = inputs.Target;
        var existing = inputs.Existing;
        var neighbour = inputs.Neighbour;
        var missing = inputs.Missing;

        // Save changes (usp_ClientContractLaborRates mode SCM).
        await SaveAsync(snapshot, "update with the current rowversion", target, target.ContractCode,
            async db => [new(existing.DayId, existing.HourId, 95.5m, 2m, await VersionAsync(db, target, existing))], existing, neighbour);
        await SaveAsync(snapshot, "update with a stale rowversion", target, target.ContractCode,
            _ => Task.FromResult<LaborRateCellValues[]>([new(existing.DayId, existing.HourId, 95.5m, 2m, [0, 0, 0, 0, 0, 0, 0, 1])]), existing);
        await SaveAsync(snapshot, "update without a rowversion", target, target.ContractCode,
            _ => Task.FromResult<LaborRateCellValues[]>([new(existing.DayId, existing.HourId, 95.5m, 2m, null)]), existing);
        await SaveAsync(snapshot, "update with a one byte rowversion", target, target.ContractCode,
            _ => Task.FromResult<LaborRateCellValues[]>([new(existing.DayId, existing.HourId, 95.5m, 2m, [1])]), existing);
        await SaveAsync(snapshot, "insert a missing cell", target, target.ContractCode,
            _ => Task.FromResult<LaborRateCellValues[]>([new(missing.DayId, missing.HourId, 80m, 1.5m, null)]), missing, neighbour);
        await SaveAsync(snapshot, "insert a missing cell with a rowversion", target, target.ContractCode,
            _ => Task.FromResult<LaborRateCellValues[]>([new(missing.DayId, missing.HourId, 80m, 1.5m, [0, 0, 0, 0, 0, 0, 0, 1])]), missing);
        await SaveAsync(snapshot, "the same missing cell twice", target, target.ContractCode,
            _ => Task.FromResult<LaborRateCellValues[]>([new(missing.DayId, missing.HourId, 80m, 1.5m, null), new(missing.DayId, missing.HourId, 81m, 1m, null)]), missing);
        await SaveAsync(snapshot, "several cells, the last one stale", target, target.ContractCode,
            async db =>
            [
                new(existing.DayId, existing.HourId, 70.25m, 3m, await VersionAsync(db, target, existing)),
                new(missing.DayId, missing.HourId, 71m, 0m, null),
                new(neighbour.DayId, neighbour.HourId, 72m, 4m, [0, 0, 0, 0, 0, 0, 0, 1]),
            ],
            existing, missing, neighbour);
        await SaveAsync(snapshot, "no cells", target, target.ContractCode, _ => Task.FromResult<LaborRateCellValues[]>([]), existing);
        await SaveAsync(snapshot, "update with a lower case code and trailing spaces", target, target.ContractCode.ToLowerInvariant() + "  ",
            async db => [new(existing.DayId, existing.HourId, 95.5m, 2m, await VersionAsync(db, target, existing))], existing);
        await SaveAsync(snapshot, "insert with a lower case code", target, target.ContractCode.ToLowerInvariant(),
            _ => Task.FromResult<LaborRateCellValues[]>([new(missing.DayId, missing.HourId, 80m, 1.5m, null)]), missing);
        await SaveAsync(snapshot, "update with a code longer than the column", target, target.ContractCode.PadRight(18) + "ZZ",
            async db => [new(existing.DayId, existing.HourId, 95.5m, 2m, await VersionAsync(db, target, existing))], existing);
        await SaveAsync(snapshot, "values with more decimals", target, target.ContractCode,
            async db => [new(existing.DayId, existing.HourId, 12.345m, 1.005m, await VersionAsync(db, target, existing))], existing);
        await SaveAsync(snapshot, "values at the maximum", target, target.ContractCode,
            async db => [new(existing.DayId, existing.HourId, 999.99m, 999.99m, await VersionAsync(db, target, existing))], existing);
        await SaveAsync(snapshot, "a rate above the maximum", target, target.ContractCode,
            async db => [new(existing.DayId, existing.HourId, 1000m, 2m, await VersionAsync(db, target, existing))], existing);
        await SaveAsync(snapshot, "negative values", target, target.ContractCode,
            async db => [new(existing.DayId, existing.HourId, -5m, -1m, await VersionAsync(db, target, existing))], existing);
        await SaveAsync(snapshot, "day and hour outside the grid", target, target.ContractCode,
            _ => Task.FromResult<LaborRateCellValues[]>([new(0, 0, 10m, 1m, null), new(255, 255, 10m, 1m, null)]), new Cell(0, 0), new Cell(255, 255));
        var unknown = new Contract(inputs.UnknownClientId, "NOSUCHCODE");
        await SaveAsync(snapshot, "insert into an unknown client contract", unknown, unknown.ContractCode,
            _ => Task.FromResult<LaborRateCellValues[]>([new(1, 9, 50m, 1m, null)]), new Cell(1, 9));

        // Copy from another contract (usp_ClientContractLaborRates mode SFA).
        var source = inputs.Source;
        var empty = inputs.Empty;
        await CopyAsync(snapshot, "from a contract with rates", target, target.ContractCode, source, source.ContractCode, [target], [source]);
        await CopyAsync(snapshot, "from a contract without rates", target, target.ContractCode, empty, empty.ContractCode, [target], [empty]);
        await CopyAsync(snapshot, "from an unknown contract", target, target.ContractCode, unknown, unknown.ContractCode, [target], []);
        await CopyAsync(snapshot, "into itself", target, target.ContractCode, target, target.ContractCode, [target], []);
        await CopyAsync(snapshot, "into itself with a lower case source code", target, target.ContractCode, target, target.ContractCode.ToLowerInvariant(), [target], []);
        await CopyAsync(snapshot, "into a contract without rates", empty, empty.ContractCode, target, target.ContractCode, [empty], [target]);
        await CopyAsync(snapshot, "into an unknown client contract", unknown, unknown.ContractCode, target, target.ContractCode, [unknown], [target]);
        await CopyAsync(snapshot, "with lower case codes and trailing spaces", target, target.ContractCode.ToLowerInvariant() + " ",
            source, source.ContractCode.ToLowerInvariant() + "  ", [target], [source]);
        await CopyAsync(snapshot, "with codes longer than the column", target, target.ContractCode.PadRight(18) + "ZZ",
            source, source.ContractCode.PadRight(18) + "YY", [target], [source]);

        snapshot.Verify();
    }

    private static async Task<Inputs> FindInputsAsync(LocalDatabase db)
    {
        // A contract with some cells missing (the cells to insert) and a full contract to copy from.
        var target = (await db.QueryAsync<Contract>(
            "SELECT TOP (1) [client_id] AS ClientId, RTRIM([contract_cd]) AS ContractCode FROM [dbo].[cc_labor_rates] GROUP BY [client_id], [contract_cd] " +
            "HAVING COUNT(*) < 168 ORDER BY [client_id], [contract_cd];"))[0];
        var cells = await db.QueryAsync<Cell>(
            "SELECT TOP (2) [day_id] AS DayId, [hour_id] AS HourId FROM [dbo].[cc_labor_rates] WHERE [client_id] = @ClientId AND [contract_cd] = @ContractCode ORDER BY [hour_id], [day_id];",
            target);
        var missing = (await db.QueryAsync<Cell>(
            "SELECT TOP (1) CAST(d.[number] AS tinyint) AS DayId, CAST(h.[number] AS tinyint) AS HourId FROM [master].[dbo].[spt_values] d CROSS JOIN [master].[dbo].[spt_values] h " +
            "WHERE d.[type] = 'P' AND d.[number] BETWEEN 1 AND 7 AND h.[type] = 'P' AND h.[number] BETWEEN 1 AND 24 AND " +
            "NOT EXISTS (SELECT 1 FROM [dbo].[cc_labor_rates] r WHERE r.[client_id] = @ClientId AND r.[contract_cd] = @ContractCode AND r.[day_id] = d.[number] AND r.[hour_id] = h.[number]) " +
            "ORDER BY h.[number], d.[number];",
            target))[0];
        var source = (await db.QueryAsync<Contract>(
            "SELECT TOP (1) [client_id] AS ClientId, RTRIM([contract_cd]) AS ContractCode FROM [dbo].[cc_labor_rates] WHERE [client_id] > 0 GROUP BY [client_id], [contract_cd] " +
            "HAVING COUNT(*) = 192 ORDER BY [client_id], [contract_cd];"))[0];
        var empty = (await db.QueryAsync<Contract>(
            "SELECT TOP (1) cc.[client_id] AS ClientId, RTRIM(cc.[contract_cd]) AS ContractCode FROM [dbo].[client_contract] cc " +
            "WHERE NOT EXISTS (SELECT 1 FROM [dbo].[cc_labor_rates] r WHERE r.[client_id] = cc.[client_id] AND r.[contract_cd] = cc.[contract_cd]) ORDER BY cc.[client_id], cc.[contract_cd];"))[0];
        var unknownClientId = (await db.QueryAsync<int>(
            "SELECT MIN(v) FROM (SELECT MIN([client_id]) - 1000 AS v FROM [dbo].[client] UNION ALL SELECT MIN([client_id]) - 1000 FROM [dbo].[cc_labor_rates]) m;"))[0];
        Assert.Empty(await db.QueryAsync<int>(
            "SELECT 1 FROM [dbo].[cc_labor_rates] WHERE [client_id] = @id UNION ALL SELECT 1 FROM [dbo].[client] WHERE [client_id] = @id;", new { id = unknownClientId }));
        return new Inputs(target, cells[0], cells[1], missing, source, empty, unknownClientId);
    }

    private static async Task<byte[]?> VersionAsync(LocalDatabase db, Contract contract, Cell cell) =>
        (await db.QueryAsync<byte[]>(
            "SELECT [curr_timestamp] FROM [dbo].[cc_labor_rates] WHERE [client_id] = @clientId AND [contract_cd] = @contractCode AND [day_id] = @dayId AND [hour_id] = @hourId;",
            new { clientId = contract.ClientId, contractCode = contract.ContractCode, dayId = cell.DayId, hourId = cell.HourId })).SingleOrDefault();

    private static async Task SaveAsync(
        ResultSnapshot snapshot, string scenario, Contract contract, string contractCode, Func<LocalDatabase, Task<LaborRateCellValues[]>> cells, params Cell[] readBack)
    {
        await using var db = await LocalDatabase.OpenAsync();
        var values = await cells(db);
        await snapshot.AddOutcomeAsync($"save: {scenario}", () => new LaborRateQueries(db.Dapper, db.Context).SaveRatesAsync(contract.ClientId, contractCode, values, UserId));
        foreach (var cell in readBack)
        {
            snapshot.Add($"save: {scenario}: cell {cell.DayId} {cell.HourId}", await db.ReadRowsAsync(
                CellRows, new { clientId = contract.ClientId, contractCode = contract.ContractCode, dayId = cell.DayId, hourId = cell.HourId }));
        }

        snapshot.Add($"save: {scenario}: contract", await db.ReadRowsAsync(ContractSummary, new { clientId = contract.ClientId, contractCode = contract.ContractCode }));
    }

    private static async Task CopyAsync(
        ResultSnapshot snapshot, string scenario, Contract contract, string contractCode, Contract from, string fromContractCode, Contract[] changed, Contract[] unchanged)
    {
        await using var db = await LocalDatabase.OpenAsync();
        await snapshot.AddOutcomeAsync($"copy: {scenario}", () => new LaborRateQueries(db.Dapper, db.Context).CopyRatesAsync(contract.ClientId, contractCode, from.ClientId, fromContractCode, UserId));
        foreach (var rows in changed)
        {
            snapshot.Add($"copy: {scenario}: rows of {rows.ContractCode}", await db.ReadRowsAsync(
                ContractRows,
                new { clientId = rows.ClientId, contractCode = rows.ContractCode }));
        }

        foreach (var rows in unchanged)
        {
            snapshot.Add($"copy: {scenario}: summary of {rows.ContractCode}", await db.ReadRowsAsync(ContractSummary, new { clientId = rows.ClientId, contractCode = rows.ContractCode }));
        }
    }
}
