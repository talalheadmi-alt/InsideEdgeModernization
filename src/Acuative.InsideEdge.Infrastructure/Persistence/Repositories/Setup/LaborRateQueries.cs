using System.Data;
using System.Globalization;
using Acuative.InsideEdge.Application.Common.Exceptions;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Dapper;
using Microsoft.Data.SqlClient;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Repositories.Setup;

/// <summary>
/// Parameterized SQL of the labor rates over the legacy cc_labor_rates, client and client_contract tables (shared with
/// the running WinForms application; no schema change). Every statement filters one client contract (at most 192 rows,
/// index ndx_CCLaborRates_ClientId_ContractCd); the 1.3 million rates are never read together. The writes are the
/// statements of usp_ClientContractLaborRates modes SCM (save changes) and SFA (copy from another contract).
/// </summary>
public sealed class LaborRateQueries(IDapperContext dapper) : ILaborRateQueries, ILaborRateStore
{
    private const string Cell =
        "[day_id] = @dayId AND [hour_id] = @hourId AND [client_id] = @clientId AND [contract_cd] = @contractCd";

    public async Task<LaborRateContractFacts?> FindContractAsync(int clientId, string contractCd, CancellationToken ct = default) =>
        (await dapper.QueryAsync<LaborRateContractFacts>(
            "SELECT cc.[client_id] AS ClientId, RTRIM(c.[client_name]) AS ClientName, RTRIM(cc.[contract_cd]) AS ContractCd, cc.[contract_name] AS ContractName, " +
            "CAST(CASE WHEN cc.[finalized_ind] = 'Y' THEN 1 ELSE 0 END AS bit) AS IsFinalized " +
            "FROM [dbo].[client_contract] cc INNER JOIN [dbo].[client] c ON c.[client_id] = cc.[client_id] " +
            "WHERE cc.[client_id] = @clientId AND cc.[contract_cd] = @contractCd;",
            new { clientId, contractCd = Contract(contractCd) },
            ct: ct)).FirstOrDefault();

    public Task<IReadOnlyList<LaborRateDto>> GetRatesAsync(int clientId, string contractCd, CancellationToken ct = default) =>
        dapper.QueryAsync<LaborRateDto>(
            "SELECT CONVERT(int, [day_id]) AS DayId, CONVERT(int, [hour_id]) AS HourId, [straight_time_rate] AS StraightTimeRate, " +
            "[minimum_billing_hours] AS MinimumBillingHours, [last_update_userid] AS LastUpdateUserId, [last_update_dt] AS LastUpdateDt, " +
            "[curr_timestamp] AS RowVersion " +
            "FROM [dbo].[cc_labor_rates] WHERE [client_id] = @clientId AND [contract_cd] = @contractCd ORDER BY [hour_id], [day_id];",
            new { clientId, contractCd = Contract(contractCd) },
            ct: ct);

    public Task<IReadOnlyList<LaborRateClientOption>> SearchClientsAsync(int? clientId, string? namePrefix, int take, CancellationToken ct = default)
    {
        var parameters = new DynamicParameters();
        parameters.Add("take", take);
        parameters.Add("clientId", clientId, DbType.Int32);
        parameters.Add("name", namePrefix is null ? null : Ansi(EscapeLike(namePrefix) + "%", 100));
        return dapper.QueryAsync<LaborRateClientOption>(
            "SELECT TOP (@take) c.[client_id] AS ClientId, RTRIM(ISNULL(c.[client_name], '')) AS ClientName, RTRIM(ISNULL(c.[active_ind], 'N')) AS ActiveInd " +
            "FROM [dbo].[client] c " +
            "WHERE EXISTS (SELECT 1 FROM [dbo].[client_contract] cc WHERE cc.[client_id] = c.[client_id]) " +
            "AND ((@clientId IS NOT NULL AND c.[client_id] = @clientId) OR (@name IS NOT NULL AND c.[client_name] LIKE @name ESCAPE '\\')) " +
            "ORDER BY CASE WHEN c.[client_id] = @clientId THEN 0 ELSE 1 END, c.[client_name], c.[client_id];",
            parameters,
            ct: ct);
    }

    public Task<IReadOnlyList<LaborRateContractOption>> GetContractsAsync(int clientId, CancellationToken ct = default) =>
        dapper.QueryAsync<LaborRateContractOption>(
            "SELECT RTRIM(cc.[contract_cd]) AS ContractCd, cc.[contract_name] AS ContractName, RTRIM(ISNULL(cc.[finalized_ind], 'N')) AS FinalizedInd, " +
            "cc.[end_dt] AS EndDt, COUNT(r.[day_id]) AS RateCount " +
            "FROM [dbo].[client_contract] cc " +
            "LEFT JOIN [dbo].[cc_labor_rates] r ON r.[client_id] = cc.[client_id] AND r.[contract_cd] = cc.[contract_cd] " +
            "WHERE cc.[client_id] = @clientId " +
            "GROUP BY cc.[contract_cd], cc.[contract_name], cc.[finalized_ind], cc.[end_dt] ORDER BY cc.[contract_cd];",
            new { clientId },
            ct: ct);

    public Task SaveRatesAsync(int clientId, string contractCd, IReadOnlyList<LaborRateCellValues> cells, int userId, CancellationToken ct = default) =>
        Translate(async () =>
        {
            foreach (var cell in cells)
            {
                var parameters = new DynamicParameters();
                parameters.Add("dayId", cell.DayId, DbType.Byte);
                parameters.Add("hourId", cell.HourId, DbType.Byte);
                parameters.Add("clientId", clientId);
                parameters.Add("contractCd", Contract(contractCd));
                parameters.Add("rate", cell.StraightTimeRate, DbType.Decimal, precision: 5, scale: 2);
                parameters.Add("hours", cell.MinimumBillingHours, DbType.Decimal, precision: 5, scale: 2);
                parameters.Add("userId", userId);
                parameters.Add("rowVersion", cell.RowVersion, DbType.Binary, size: 8);

                // usp_ClientContractLaborRates mode SCM: update the cell when its timestamp still matches, insert it when missing.
                var status = await dapper.ExecuteScalarAsync<int>(
                    $"IF EXISTS (SELECT 1 FROM [dbo].[cc_labor_rates] WITH (UPDLOCK, HOLDLOCK) WHERE {Cell}) " +
                    "BEGIN " +
                    "UPDATE [dbo].[cc_labor_rates] SET [straight_time_rate] = @rate, [minimum_billing_hours] = @hours, " +
                    "[last_update_userid] = @userId, [last_update_dt] = GETDATE() " +
                    $"WHERE {Cell} AND [curr_timestamp] = @rowVersion; " +
                    "SELECT CASE WHEN @@ROWCOUNT > 0 THEN 1 ELSE 0 END; " +
                    "END " +
                    "ELSE " +
                    "BEGIN " +
                    "INSERT INTO [dbo].[cc_labor_rates] ([day_id], [hour_id], [client_id], [contract_cd], [straight_time_rate], [minimum_billing_hours], [last_update_userid], [last_update_dt]) " +
                    "VALUES (@dayId, @hourId, @clientId, @contractCd, @rate, @hours, @userId, GETDATE()); " +
                    "SELECT 2; " +
                    "END",
                    parameters,
                    ct: ct);
                if (status == 0)
                {
                    throw new ConcurrencyConflictException(string.Create(
                        CultureInfo.InvariantCulture, $"The labor rate of day {cell.DayId}, hour {cell.HourId} was changed by another user since it was read."));
                }
            }

            return cells.Count;
        });

    public Task<int> CopyRatesAsync(int clientId, string contractCd, int fromClientId, string fromContractCd, int userId, CancellationToken ct = default) =>
        Translate(() => dapper.ExecuteScalarAsync<int>(
            "DECLARE @count int = (SELECT COUNT(*) FROM [dbo].[cc_labor_rates] WHERE [client_id] = @fromClientId AND [contract_cd] = @fromContractCd); " +
            "IF @count > 0 " +
            "BEGIN " +
            "DELETE FROM [dbo].[cc_labor_rates] WHERE [client_id] = @clientId AND [contract_cd] = @contractCd; " +
            "INSERT INTO [dbo].[cc_labor_rates] ([day_id], [hour_id], [client_id], [contract_cd], [straight_time_rate], [minimum_billing_hours], [last_update_userid], [last_update_dt]) " +
            "SELECT [day_id], [hour_id], @clientId, @contractCd, [straight_time_rate], [minimum_billing_hours], @userId, GETDATE() " +
            "FROM [dbo].[cc_labor_rates] WHERE [client_id] = @fromClientId AND [contract_cd] = @fromContractCd; " +
            "END " +
            "SELECT @count;",
            new { clientId, contractCd = Contract(contractCd), fromClientId, fromContractCd = Contract(fromContractCd), userId },
            ct: ct));

    private static DbString Contract(string value) => Ansi(value, LaborRateText.ContractCdMaxLength);

    private static DbString Ansi(string value, int length) => new() { Value = value, IsAnsi = true, Length = length };

    private static string EscapeLike(string value) =>
        value.Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal)
            .Replace("[", "\\[", StringComparison.Ordinal);

    /// <summary>SQL errors as the application's exceptions (duplicate key, legacy concurrency error 50010).</summary>
    private static async Task<T> Translate<T>(Func<Task<T>> action)
    {
        try
        {
            return await action();
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            throw new DuplicateKeyException("A labor rate with the same day and hour already exists.", ex);
        }
        catch (SqlException ex) when (ex.Number == 547)
        {
            throw new ReferenceConstraintException("A foreign key rejected the change.", ex);
        }
        catch (SqlException ex) when (ex.Message.Contains("50010", StringComparison.Ordinal))
        {
            throw new ConcurrencyConflictException("The labor rates were changed since they were read.", ex);
        }
    }
}
