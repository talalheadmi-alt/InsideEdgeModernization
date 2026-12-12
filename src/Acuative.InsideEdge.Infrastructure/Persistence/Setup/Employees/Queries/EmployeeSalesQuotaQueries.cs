using System.Data;
using System.Globalization;
using System.Runtime.ExceptionServices;
using Acuative.InsideEdge.Application.Common.Exceptions;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using Acuative.InsideEdge.Application.Setup.Employees.Persistence;
using Acuative.InsideEdge.Domain.Setup.Employees;
using Acuative.InsideEdge.Domain.Setup.Geography;
using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Employees.Queries;

/// <summary>
/// Queries of the Employee Sales Quota screen over the legacy employee, emp_emp_type, emp_type, emp_quota_setup and
/// emp_quota_percentages tables (shared with the running WinForms application; no schema change). The reads are the
/// legacy STR_GETEMPLOYEEBYID_SQL, STR_GETQUOTAAMT_SQL and STR_GETQUOTAPERCENTAGE_SQL. The writes are the statements of
/// usp_Update_EmpSalesCommissionPayable, usp_UpdateEmpSalesComm and usp_UpdateEmpQuotaAmt, with the curr_timestamp of
/// the row matched on every update and delete. They are LINQ on the tables EF maps; the effective dates are mapped as
/// datetime so they are sent as datetime parameters like the legacy statements (the server rounds them to the minute).
/// </summary>
public sealed class EmployeeSalesQuotaQueries(IDapperContext dapper, AppDbContext context) : IEmployeeSalesQuotaQueries, IEmployeeSalesQuotaStore
{
    public Task<SalesQuotaEmployeeDto?> FindEmployeeAsync(int employeeId, CancellationToken ct = default) =>
        (from e in context.Set<Employee>()
         join employeeType in context.Set<EmployeeEmployeeType>() on e.EmployeeId equals employeeType.EmployeeId
         join type in context.Set<EmpType>() on employeeType.EmployeeTypeCode equals type.EmpTypeCd
         join user in context.Set<Employee>() on e.LastUpdateUserId equals user.EmployeeId into users
         from user in users.DefaultIfEmpty()
         where e.EmployeeId == employeeId
         orderby type.EmpTypeDesc
         select new SalesQuotaEmployeeDto(
             e.EmployeeId,
             e.LastName.TrimEnd(),
             e.FirstName.TrimEnd(),
             type.EmpTypeDesc.TrimEnd(),
             e.ActiveInd.TrimEnd(),
             e.CommissionPayableIndicator.TrimEnd() == "" ? "N" : e.CommissionPayableIndicator.TrimEnd(),
             e.LastUpdateUserId,
             user == null ? null : user.LastName.TrimEnd() + ", " + user.FirstName.TrimEnd(),
             e.LastUpdateDateTime,
             e.RowVersion))
        .FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<SalesQuotaRowDto>> GetQuotasAsync(int employeeId, CancellationToken ct = default) =>
        await context.Set<EmployeeQuotaSetup>()
            .Where(q => q.EmployeeId == employeeId)
            .OrderBy(q => q.EffectiveDate)
            .Select(q => new SalesQuotaRowDto(q.EffectiveDate, q.QuotaAmount, q.LastUpdateUserId, q.LastUpdateDateTime, q.RowVersion))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<QuotaPercentageRowDto>> GetPercentagesAsync(int employeeId, CancellationToken ct = default) =>
        await context.Set<EmployeeQuotaPercentage>()
            .Where(p => p.EmployeeId == employeeId)
            .OrderBy(p => p.MinimumPercentValue)
            .ThenBy(p => p.MaximumPercentValue)
            .ThenBy(p => p.DollarPerPercentagePoint)
            .Select(p => new QuotaPercentageRowDto(
                p.MinimumPercentValue, p.MaximumPercentValue, p.DollarPerPercentagePoint, p.EffectiveDate, p.LastUpdateUserId, p.LastUpdateDateTime, p.RowVersion))
            .ToListAsync(ct);

    /// <summary>
    /// Raw SQL kept: dbo.employee has triggers (trc_employee, trc_employee_v2), and ExecuteUpdate's row count would include
    /// the rows they touch; OUTPUT INTO counts the employee row only, which decides the concurrency conflict.
    /// </summary>
    public Task UpdateCommissionPayableAsync(int employeeId, string indicator, byte[] rowVersion, int userId, CancellationToken ct = default) =>
        Translate(async () =>
        {
            var parameters = new DynamicParameters(new { employeeId, userId });
            parameters.Add("indicator", new DbString { Value = indicator, IsAnsi = true, Length = 1 });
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
            var deleted = await context.Set<EmployeeQuotaSetup>()
                .Where(q => q.EmployeeId == employeeId && q.EffectiveDate == effectiveDate && q.RowVersion == rowVersion)
                .ExecuteDeleteAsync(ct);
            return deleted > 0 ? deleted : throw new ConcurrencyConflictException("The quota row was changed or removed since it was read.");
        });

    public Task InsertQuotaAsync(int employeeId, DateTime effectiveDate, decimal quotaAmount, int userId, CancellationToken ct = default) =>
        InsertAsync(now => new EmployeeQuotaSetup
        {
            EffectiveDate = effectiveDate,
            QuotaAmount = quotaAmount,
            LastUpdateUserId = userId,
            LastUpdateDateTime = now,
            EmployeeId = employeeId,
        }, ct);

    public Task DeletePercentageAsync(int employeeId, QuotaPercentageKey key, byte[] rowVersion, CancellationToken ct = default) =>
        Translate(async () =>
        {
            ArgumentNullException.ThrowIfNull(key);
            var deleted = await context.Set<EmployeeQuotaPercentage>()
                .Where(p => p.EmployeeId == employeeId
                    && p.MinimumPercentValue == key.MinimumPercentage
                    && p.MaximumPercentValue == key.MaximumPercentage
                    && p.DollarPerPercentagePoint == key.DollarsPerPercentagePoint
                    && p.RowVersion == rowVersion)
                .ExecuteDeleteAsync(ct);
            return deleted > 0 ? deleted : throw new ConcurrencyConflictException("The quota percentage row was changed or removed since it was read.");
        });

    public Task InsertPercentageAsync(int employeeId, SalesQuotaPercentageValues values, int userId, CancellationToken ct = default) =>
        values is null
            ? Task.FromException(new ArgumentNullException(nameof(values)))
            : InsertAsync(now => new EmployeeQuotaPercentage
            {
                MinimumPercentValue = values.MinimumPercentage,
                MaximumPercentValue = values.MaximumPercentage,
                DollarPerPercentagePoint = values.DollarsPerPercentagePoint,
                EffectiveDate = values.EffectiveDate,
                LastUpdateUserId = userId,
                LastUpdateDateTime = now,
                EmployeeId = employeeId,
            }, ct);

    /// <summary>
    /// Inserts one row stamped with the database time (GETDATE(), as the legacy statements did) and stops tracking it, also
    /// on failure, so the request's shared context never keeps or retries it.
    /// </summary>
    private Task InsertAsync<TEntity>(Func<DateTime, TEntity> create, CancellationToken ct)
        where TEntity : class =>
        Translate(async () =>
        {
            var now = await context.Set<Employee>().Select(_ => (DateTime?)DateTime.Now).FirstOrDefaultAsync(ct) ?? DateTime.Now;
            var entry = context.Add(create(now));
            try
            {
                return await context.SaveChangesAsync(ct);
            }
            finally
            {
                entry.State = EntityState.Detached;
            }
        });

    /// <summary>
    /// SQL errors as the application's exceptions (duplicate key, foreign key). Any other failure of SaveChanges surfaces as
    /// the exception it wraps (SqlException, the out-of-range ArgumentException, SqlTypeException), as the statements did.
    /// </summary>
    private static async Task<T> Translate<T>(Func<Task<T>> action)
    {
        try
        {
            return await action();
        }
        catch (Exception ex) when (Unwrap(ex) is SqlException sql && Is(sql, 2601, 2627))
        {
            throw new DuplicateKeyException("A row with the same key already exists.", sql);
        }
        catch (Exception ex) when (Unwrap(ex) is SqlException sql && Is(sql, 547))
        {
            throw new ReferenceConstraintException("A foreign key rejected the change.", sql);
        }
        catch (DbUpdateException ex) when (ex.InnerException is not null)
        {
            ExceptionDispatchInfo.Throw(ex.InnerException);
            throw;
        }
    }

    private static Exception Unwrap(Exception exception) =>
        exception is DbUpdateException { InnerException: { } inner } ? inner : exception;

    private static bool Is(SqlException exception, params int[] numbers) =>
        numbers.Contains(exception.Number)
        || numbers.Any(n => exception.Message.StartsWith(n.ToString(CultureInfo.InvariantCulture) + ":", StringComparison.Ordinal));
}
