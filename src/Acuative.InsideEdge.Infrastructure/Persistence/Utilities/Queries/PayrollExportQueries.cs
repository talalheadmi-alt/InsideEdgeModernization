using System.Data;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Utilities.Contracts;
using Acuative.InsideEdge.Application.Utilities.Persistence;
using Acuative.InsideEdge.Domain.Setup.Payroll;
using Acuative.InsideEdge.Infrastructure.Persistence.Repositories.Rows;
using Dapper;
using Microsoft.EntityFrameworkCore;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Utilities.Queries;

/// <summary>
/// Payroll Export: the periods are LINQ on payroll_schedule (legacy SQL_GET_PERIODS: "#1 = '0' OR w2_year = #1" ordered by
/// pay date descending); the payroll rows are the legacy procedures usp_vs_payroll_export (locked) and
/// usp_vs_payroll_export_not_locked.
/// </summary>
public sealed class PayrollExportQueries(AppDbContext context, IDapperContext dapper) : IPayrollExportQueries
{
    public async Task<IReadOnlyList<PayrollPeriodDto>> GetPeriodsAsync(int? year, CancellationToken ct = default)
    {
        var query = context.Set<PayrollSchedule>().AsQueryable();
        if (year is { } w2Year)
        {
            query = query.Where(p => p.W2Year == w2Year);
        }

        return (await query.OrderByDescending(p => p.PayDt).ToListAsync(ct))
            .Select(p => new PayrollPeriodDto(p.PayDt, p.StartDt, p.EndDt, p.PayrollNum, p.W2Year, p.ClosedInd?.TrimEnd()))
            .ToList();
    }

    public Task<IReadOnlyList<PayrollRowDto>> GetLockedAsync(DateTime payrollDate, CancellationToken ct = default) =>
        ReadAsync("dbo.usp_vs_payroll_export", payrollDate, ct);

    public Task<IReadOnlyList<PayrollRowDto>> GetNotLockedAsync(DateTime payrollDate, CancellationToken ct = default) =>
        ReadAsync("dbo.usp_vs_payroll_export_not_locked", payrollDate, ct);

    private async Task<IReadOnlyList<PayrollRowDto>> ReadAsync(string procedure, DateTime payrollDate, CancellationToken ct)
    {
        var parameters = new DynamicParameters();
        parameters.Add("@payroll_dt", payrollDate, DbType.DateTime);
        var rows = await dapper.QueryAsync<dynamic>(procedure, parameters, CommandType.StoredProcedure, ct);
        return rows.Select(item =>
            {
                var row = LegacyRow.Of((object)item);
                return new PayrollRowDto(
                    LegacyRow.IntOrNull(row, "zone"),
                    LegacyRow.Int(row, "employee_id_num"),
                    LegacyRow.Text(row, "employee_name") ?? string.Empty,
                    LegacyRow.Text(row, "payroll_num"),
                    LegacyRow.Decimal(row, "hrs_st"),
                    LegacyRow.Decimal(row, "hrs_travel"),
                    LegacyRow.Decimal(row, "hrs_ot"),
                    LegacyRow.Decimal(row, "hrs_double_time"),
                    LegacyRow.Decimal(row, "hrs_idle"),
                    LegacyRow.Decimal(row, "hrs_callout"),
                    LegacyRow.Decimal(row, "hrs_on_call"),
                    LegacyRow.Decimal(row, "hrs_holiday"),
                    LegacyRow.Decimal(row, "hrs_pto"),
                    LegacyRow.Decimal(row, "hrs_bereavement"),
                    LegacyRow.Decimal(row, "hrs_jury_duty"),
                    LegacyRow.Decimal(row, "car_allowance_amt"),
                    LegacyRow.Decimal(row, "overnight_amt"),
                    LegacyRow.Decimal(row, "expenses_approved_amt"));
            })
            .ToList();
    }
}
