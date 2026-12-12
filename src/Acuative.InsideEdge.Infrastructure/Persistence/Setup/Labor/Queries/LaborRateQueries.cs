using System.Data;
using System.Globalization;
using Acuative.InsideEdge.Application.Common.Exceptions;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Labor.Contracts;
using Acuative.InsideEdge.Application.Setup.Labor.Persistence;
using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Labor.Queries;

/// <summary>
/// Labor rates over the legacy cc_labor_rates, client and client_contract tables (shared with the running WinForms
/// application; no schema change). Every statement filters one client contract (at most 192 rows, index
/// ndx_CCLaborRates_ClientId_ContractCd); the 1.3 million rates are never read together. The reads are LINQ queries;
/// the writes are the statements of usp_ClientContractLaborRates modes SCM (save changes) and SFA (copy from another
/// contract), kept as SQL because EF has no lock hints and no set-based INSERT ... SELECT.
/// </summary>
public sealed class LaborRateQueries(IDapperContext dapper, AppDbContext context) : ILaborRateQueries, ILaborRateStore
{
    /// <summary>
    /// usp_ClientContractLaborRates mode SCM for one cell: updates it when its curr_timestamp still matches and returns 1
    /// (0 when it was changed since it was read), or inserts it when it is missing and returns 2. Raw SQL: EF cannot take
    /// the UPDLOCK, HOLDLOCK range lock that keeps the check and the write atomic.
    /// </summary>
    private const string SaveRateSql = """
        IF EXISTS (SELECT 1 FROM [dbo].[cc_labor_rates] WITH (UPDLOCK, HOLDLOCK) WHERE [day_id] = @dayId AND [hour_id] = @hourId AND [client_id] = @clientId AND [contract_cd] = @contractCd)
        BEGIN
            UPDATE [dbo].[cc_labor_rates]
            SET [straight_time_rate] = @rate, [minimum_billing_hours] = @hours, [last_update_userid] = @userId, [last_update_dt] = GETDATE()
            WHERE [day_id] = @dayId AND [hour_id] = @hourId AND [client_id] = @clientId AND [contract_cd] = @contractCd AND [curr_timestamp] = @rowVersion;
            SELECT CASE WHEN @@ROWCOUNT > 0 THEN 1 ELSE 0 END;
        END
        ELSE
        BEGIN
            INSERT INTO [dbo].[cc_labor_rates] ([day_id], [hour_id], [client_id], [contract_cd], [straight_time_rate], [minimum_billing_hours], [last_update_userid], [last_update_dt])
            VALUES (@dayId, @hourId, @clientId, @contractCd, @rate, @hours, @userId, GETDATE());
            SELECT 2;
        END
        """;

    /// <summary>
    /// usp_ClientContractLaborRates mode SFA: when the other contract has rates, replaces the contract's rates with a copy
    /// of them and returns how many it has. Raw SQL: EF has no set-based INSERT ... SELECT; reading the rows and adding
    /// them again would add round trips that other sessions could interleave with.
    /// </summary>
    private const string CopyRatesSql = """
        DECLARE @count int = (SELECT COUNT(*) FROM [dbo].[cc_labor_rates] WHERE [client_id] = @fromClientId AND [contract_cd] = @fromContractCd);
        IF @count > 0
        BEGIN
            DELETE FROM [dbo].[cc_labor_rates] WHERE [client_id] = @clientId AND [contract_cd] = @contractCd;
            INSERT INTO [dbo].[cc_labor_rates] ([day_id], [hour_id], [client_id], [contract_cd], [straight_time_rate], [minimum_billing_hours], [last_update_userid], [last_update_dt])
            SELECT [day_id], [hour_id], @clientId, @contractCd, [straight_time_rate], [minimum_billing_hours], @userId, GETDATE()
            FROM [dbo].[cc_labor_rates]
            WHERE [client_id] = @fromClientId AND [contract_cd] = @fromContractCd;
        END
        SELECT @count;
        """;

    /// <summary>The longest client name prefix pattern the search sends (the size of its varchar parameter).</summary>
    private const int NamePatternMaxLength = 100;

    public Task<LaborRateContractFacts?> FindContractAsync(int clientId, string contractCd, CancellationToken ct = default)
    {
        var code = Truncate(contractCd, LaborRateText.ContractCdMaxLength);
        return (from contract in context.Set<ClientContract>()
                join client in context.Set<Client>() on contract.ClientId equals client.ClientId
                where contract.ClientId == clientId && contract.ContractCode == code
                select new LaborRateContractFacts(
                    contract.ClientId,
                    client.ClientName.TrimEnd(),
                    contract.ContractCode.TrimEnd(),
                    contract.ContractName,
                    contract.FinalizedIndicator == "Y"))
            .FirstOrDefaultAsync(ct);
    }

    /// <summary>The rate cells of a client contract, by hour and day.</summary>
    public async Task<IReadOnlyList<LaborRateDto>> GetRatesAsync(int clientId, string contractCd, CancellationToken ct = default)
    {
        var code = Truncate(contractCd, LaborRateText.ContractCdMaxLength);
        return await context.Set<ClientContractLaborRate>()
            .Where(rate => rate.ClientId == clientId && rate.ContractCode == code)
            .OrderBy(rate => rate.HourId)
            .ThenBy(rate => rate.DayId)
            .Select(rate => new LaborRateDto
            {
                DayId = rate.DayId,
                HourId = rate.HourId,
                StraightTimeRate = rate.StraightTimeRate,
                MinimumBillingHours = rate.MinimumBillingHours,
                LastUpdateUserId = rate.LastUpdateUserId,
                LastUpdateDt = rate.LastUpdateDateTime,
                RowVersion = rate.RowVersion,
            })
            .ToListAsync(ct);
    }

    /// <summary>
    /// At most <paramref name="take"/> clients with a contract, found by id or by a name prefix (LIKE, wildcards escaped
    /// with \), the client of the id first.
    /// </summary>
    public async Task<IReadOnlyList<LaborRateClientOption>> SearchClientsAsync(int? clientId, string? namePrefix, int take, CancellationToken ct = default)
    {
        var pattern = namePrefix is null ? null : Truncate(EscapeLike(namePrefix) + "%", NamePatternMaxLength);
        return await context.Set<Client>()
            .Where(client => context.Set<ClientContract>().Any(contract => contract.ClientId == client.ClientId)
                && ((clientId != null && client.ClientId == clientId)
                    || (pattern != null && EF.Functions.Like(client.ClientName, pattern, "\\"))))
            .OrderBy(client => client.ClientId == clientId ? 0 : 1)
            .ThenBy(client => client.ClientName)
            .ThenBy(client => client.ClientId)
            .Take(take)
            .Select(client => new LaborRateClientOption(client.ClientId, client.ClientName.TrimEnd(), client.ActiveIndicator.TrimEnd()))
            .ToListAsync(ct);
    }

    /// <summary>The contracts of a client with their number of rate cells.</summary>
    public async Task<IReadOnlyList<LaborRateContractOption>> GetContractsAsync(int clientId, CancellationToken ct = default) =>
        await context.Set<ClientContract>()
            .Where(contract => contract.ClientId == clientId)
            .OrderBy(contract => contract.ContractCode)
            .Select(contract => new LaborRateContractOption(
                contract.ContractCode.TrimEnd(),
                contract.ContractName,
                (contract.FinalizedIndicator ?? "N").TrimEnd(),
                contract.EndDate,
                context.Set<ClientContractLaborRate>().Count(rate => rate.ClientId == contract.ClientId && rate.ContractCode == contract.ContractCode)))
            .ToListAsync(ct);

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
                var status = await dapper.ExecuteScalarAsync<int>(SaveRateSql, parameters, ct: ct);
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
            CopyRatesSql,
            new { clientId, contractCd = Contract(contractCd), fromClientId, fromContractCd = Contract(fromContractCd), userId },
            ct: ct));

    private static DbString Contract(string value) => new() { Value = value, IsAnsi = true, Length = LaborRateText.ContractCdMaxLength };

    /// <summary>The value cut to the size of the varchar parameter the original statement sent it in.</summary>
    private static string Truncate(string value, int length) => value.Length > length ? value[..length] : value;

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
