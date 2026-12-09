using System.Data;
using System.Globalization;
using Acuative.InsideEdge.Application.Common.Exceptions;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Dapper;
using Microsoft.Data.SqlClient;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Repositories.Setup;

/// <summary>
/// Parameterized SQL of the Employee Sales Quota screen over the legacy employee, emp_emp_type, emp_type,
/// emp_quota_setup and emp_quota_percentages tables (shared with the running WinForms application; no schema change).
/// The reads are the legacy STR_GETEMPLOYEEBYID_SQL, STR_GETQUOTAAMT_SQL and STR_GETQUOTAPERCENTAGE_SQL. The writes are
/// the statements of usp_Update_EmpSalesCommissionPayable, usp_UpdateEmpSalesComm and usp_UpdateEmpQuotaAmt, with the
/// curr_timestamp of the row matched on every update and delete. dbo.employee is mapped by EF for the login, so it is
/// written here with Dapper.
/// </summary>
public sealed class EmployeeSalesQuotaQueries(IDapperContext dapper) : IEmployeeSalesQuotaQueries, IEmployeeSalesQuotaStore
{
    public async Task<SalesQuotaEmployeeDto?> FindEmployeeAsync(int employeeId, CancellationToken ct = default) =>
        (await dapper.QueryAsync<SalesQuotaEmployeeDto>(
            "SELECT TOP (1) e.[emp_id] AS EmployeeId, RTRIM(e.[emp_last_name]) AS LastName, RTRIM(e.[emp_first_name]) AS FirstName, " +
            "RTRIM(t.[emp_type_desc]) AS EmployeeTypeDescription, RTRIM(e.[active_ind]) AS ActiveIndicator, " +
            "ISNULL(NULLIF(RTRIM(e.[comm_payable_ind]), ''), 'N') AS CommissionPayableIndicator, " +
            "e.[last_update_userid] AS LastUpdateUserId, " +
            "RTRIM(u.[emp_last_name]) + ', ' + RTRIM(u.[emp_first_name]) AS LastUpdateUserName, " +
            "e.[last_update_dt] AS LastUpdateDate, e.[curr_timestamp] AS RowVersion " +
            "FROM [dbo].[employee] e " +
            "INNER JOIN [dbo].[emp_emp_type] eet ON eet.[emp_id] = e.[emp_id] " +
            "INNER JOIN [dbo].[emp_type] t ON t.[emp_type_cd] = eet.[emp_type_cd] " +
            "LEFT JOIN [dbo].[employee] u ON u.[emp_id] = e.[last_update_userid] " +
            "WHERE e.[emp_id] = @employeeId ORDER BY t.[emp_type_desc];",
            new { employeeId },
            ct: ct)).FirstOrDefault();

    public Task<IReadOnlyList<SalesQuotaRowDto>> GetQuotasAsync(int employeeId, CancellationToken ct = default) =>
        dapper.QueryAsync<SalesQuotaRowDto>(
            "SELECT [effective_dt] AS EffectiveDate, [quota_amt] AS QuotaAmount, [last_update_userid] AS LastUpdateUserId, " +
            "[last_update_dt] AS LastUpdateDate, [curr_timestamp] AS RowVersion " +
            "FROM [dbo].[emp_quota_setup] WHERE [emp_id] = @employeeId ORDER BY [effective_dt];",
            new { employeeId },
            ct: ct);

    public Task<IReadOnlyList<QuotaPercentageRowDto>> GetPercentagesAsync(int employeeId, CancellationToken ct = default) =>
        dapper.QueryAsync<QuotaPercentageRowDto>(
            "SELECT [min_pct_value] AS MinimumPercentage, [max_pct_value] AS MaximumPercentage, " +
            "[dollar_per_percentage_point] AS DollarsPerPercentagePoint, [effective_dt] AS EffectiveDate, " +
            "[last_update_userid] AS LastUpdateUserId, [last_update_dt] AS LastUpdateDate, [curr_timestamp] AS RowVersion " +
            "FROM [dbo].[emp_quota_percentages] WHERE [emp_id] = @employeeId " +
            "ORDER BY [min_pct_value], [max_pct_value], [dollar_per_percentage_point];",
            new { employeeId },
            ct: ct);

    public Task UpdateCommissionPayableAsync(int employeeId, string indicator, byte[] rowVersion, int userId, CancellationToken ct = default) =>
        Translate(async () =>
        {
            // dbo.employee has triggers: the OUTPUT rows count the employee row only.
            var parameters = new DynamicParameters(new { employeeId, userId });
            parameters.Add("indicator", Ansi(indicator, 1));
            parameters.Add("rowVersion", rowVersion, DbType.Binary, size: 8);
            var updated = await dapper.ExecuteScalarAsync<int>(
                "DECLARE @changed TABLE ([emp_id] int); " +
                "UPDATE [dbo].[employee] SET [comm_payable_ind] = @indicator, [last_update_dt] = GETDATE(), [last_update_userid] = @userId " +
                "OUTPUT inserted.[emp_id] INTO @changed " +
                "WHERE [emp_id] = @employeeId AND [curr_timestamp] = @rowVersion; " +
                "SELECT COUNT(*) FROM @changed;",
                parameters,
                ct: ct);
            return updated > 0 ? updated : throw new ConcurrencyConflictException("The employee was changed since it was read.");
        });

    public Task DeleteQuotaAsync(int employeeId, DateTime effectiveDate, byte[] rowVersion, CancellationToken ct = default) =>
        Translate(async () =>
        {
            var parameters = new DynamicParameters(new { employeeId });
            parameters.Add("effectiveDate", effectiveDate, DbType.DateTime);
            parameters.Add("rowVersion", rowVersion, DbType.Binary, size: 8);
            var deleted = await dapper.ExecuteAsync(
                "DELETE FROM [dbo].[emp_quota_setup] WHERE [emp_id] = @employeeId AND [effective_dt] = @effectiveDate AND [curr_timestamp] = @rowVersion;",
                parameters,
                ct: ct);
            return deleted > 0 ? deleted : throw new ConcurrencyConflictException("The quota row was changed or removed since it was read.");
        });

    public Task InsertQuotaAsync(int employeeId, DateTime effectiveDate, decimal quotaAmount, int userId, CancellationToken ct = default) =>
        Translate(() =>
        {
            var parameters = new DynamicParameters(new { employeeId, userId });
            parameters.Add("effectiveDate", effectiveDate, DbType.DateTime);
            parameters.Add("quotaAmount", quotaAmount, DbType.Decimal, precision: 13, scale: 2);
            return dapper.ExecuteAsync(
                "INSERT INTO [dbo].[emp_quota_setup] ([effective_dt], [quota_amt], [last_update_userid], [last_update_dt], [emp_id]) " +
                "VALUES (@effectiveDate, @quotaAmount, @userId, GETDATE(), @employeeId);",
                parameters,
                ct: ct);
        });

    public Task DeletePercentageAsync(int employeeId, QuotaPercentageKey key, byte[] rowVersion, CancellationToken ct = default) =>
        Translate(async () =>
        {
            ArgumentNullException.ThrowIfNull(key);
            var parameters = new DynamicParameters(new { employeeId });
            AddPercentage(parameters, "minimum", key.MinimumPercentage);
            AddPercentage(parameters, "maximum", key.MaximumPercentage);
            AddPercentage(parameters, "dollars", key.DollarsPerPercentagePoint);
            parameters.Add("rowVersion", rowVersion, DbType.Binary, size: 8);
            var deleted = await dapper.ExecuteAsync(
                "DELETE FROM [dbo].[emp_quota_percentages] WHERE [emp_id] = @employeeId AND [min_pct_value] = @minimum " +
                "AND [max_pct_value] = @maximum AND [dollar_per_percentage_point] = @dollars AND [curr_timestamp] = @rowVersion;",
                parameters,
                ct: ct);
            return deleted > 0 ? deleted : throw new ConcurrencyConflictException("The quota percentage row was changed or removed since it was read.");
        });

    public Task InsertPercentageAsync(int employeeId, SalesQuotaPercentageValues values, int userId, CancellationToken ct = default) =>
        Translate(() =>
        {
            ArgumentNullException.ThrowIfNull(values);
            var parameters = new DynamicParameters(new { employeeId, userId });
            AddPercentage(parameters, "minimum", values.MinimumPercentage);
            AddPercentage(parameters, "maximum", values.MaximumPercentage);
            AddPercentage(parameters, "dollars", values.DollarsPerPercentagePoint);
            parameters.Add("effectiveDate", values.EffectiveDate, DbType.DateTime);
            return dapper.ExecuteAsync(
                "INSERT INTO [dbo].[emp_quota_percentages] ([min_pct_value], [max_pct_value], [dollar_per_percentage_point], [effective_dt], " +
                "[last_update_userid], [last_update_dt], [emp_id]) VALUES (@minimum, @maximum, @dollars, @effectiveDate, @userId, GETDATE(), @employeeId);",
                parameters,
                ct: ct);
        });

    private static void AddPercentage(DynamicParameters parameters, string name, decimal value) =>
        parameters.Add(name, value, DbType.Decimal, precision: 10, scale: 2);

    private static DbString Ansi(string? value, int length) => new() { Value = value, IsAnsi = true, Length = length };

    /// <summary>SQL errors as the application's exceptions (duplicate key, foreign key).</summary>
    private static async Task<T> Translate<T>(Func<Task<T>> action)
    {
        try
        {
            return await action();
        }
        catch (SqlException ex) when (Is(ex, 2601, 2627))
        {
            throw new DuplicateKeyException("A row with the same key already exists.", ex);
        }
        catch (SqlException ex) when (Is(ex, 547))
        {
            throw new ReferenceConstraintException("A foreign key rejected the change.", ex);
        }
    }

    private static bool Is(SqlException exception, params int[] numbers) =>
        numbers.Contains(exception.Number)
        || numbers.Any(n => exception.Message.StartsWith(n.ToString(CultureInfo.InvariantCulture) + ":", StringComparison.Ordinal));
}
