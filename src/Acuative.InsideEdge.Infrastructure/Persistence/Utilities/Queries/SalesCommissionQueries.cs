using System.Data;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Utilities.Contracts;
using Acuative.InsideEdge.Application.Utilities.Persistence;
using Acuative.InsideEdge.Domain.Setup.Clients;
using Acuative.InsideEdge.Infrastructure.Persistence.Repositories.Rows;
using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Dapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Options;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Utilities.Queries;

/// <summary>
/// Calculate Sales Commission (legacy SalesCommissionComponent). The reads are LINQ over employee, emp_emp_type, period,
/// emp_quota_setup, emp_quota_percentages, emp_quota_comp and quota_prod_margin_pct; the month summaries, credits, save
/// and commission report are the legacy stored procedures.
/// </summary>
public sealed class SalesCommissionQueries(AppDbContext context, IDapperContext dapper, IOptions<DatabaseOptions> options) : ISalesCommissionQueries, ISalesCommissionStore
{
    public async Task<CommissionEmployeeDto?> FindEmployeeAsync(int employeeId, CancellationToken ct = default)
    {
        var row = await (
                from e in context.Set<Employee>()
                join type in context.Set<EmployeeEmployeeType>() on e.EmployeeId equals type.EmployeeId
                where e.EmployeeId == employeeId
                select new { e.EmployeeId, e.LastName, e.FirstName, type.EmployeeTypeCode, e.CommissionPayableIndicator })
            .FirstOrDefaultAsync(ct);
        return row is null
            ? null
            : new CommissionEmployeeDto(
                row.EmployeeId,
                $"{row.LastName.TrimEnd()}, {row.FirstName.TrimEnd()}",
                row.EmployeeTypeCode?.TrimEnd(),
                row.CommissionPayableIndicator?.TrimEnd());
    }

    public async Task<CommissionPeriodDto?> GetFirstOpenPeriodAsync(CancellationToken ct = default)
    {
        var period = await context.Set<Period>()
            .Where(p => p.ClosedInd == "N")
            .OrderBy(p => p.PeriodYr)
            .ThenBy(p => p.PeriodMo)
            .Select(p => new { p.PeriodYr, p.PeriodMo })
            .FirstOrDefaultAsync(ct);
        return period is null ? null : new CommissionPeriodDto((int)period.PeriodYr, (int)period.PeriodMo);
    }

    public async Task<(IReadOnlyList<CommissionSummary> Summaries, IReadOnlyList<int> EmployeeIds)> GetSummariesAsync(
        int employeeId, int year, int month, CancellationToken ct = default)
    {
        var parameters = new DynamicParameters();
        parameters.Add("@emp_id", (decimal)employeeId, DbType.Decimal);
        parameters.Add("@year", year, DbType.Int32);
        parameters.Add("@from_month", month, DbType.Int32);
        parameters.Add("@to_month", month, DbType.Int32);
        parameters.Add("@parm", "S", DbType.AnsiStringFixedLength, size: 1);
        var command = new CommandDefinition(
            "dbo.usp_sales_commission_2013",
            parameters,
            context.Database.CurrentTransaction?.GetDbTransaction(),
            options.Value.CommandTimeoutSeconds,
            CommandType.StoredProcedure,
            cancellationToken: ct);
        await using var reader = await context.Database.GetDbConnection().QueryMultipleAsync(command);
        var summaries = (await reader.ReadAsync()).Select(item =>
            {
                var row = LegacyRow.Of((object)item);
                return new CommissionSummary(
                    LegacyRow.Int(row, "emp_id"),
                    LegacyRow.Decimal(row, "product_invoicing"),
                    LegacyRow.Decimal(row, "unit_cost"),
                    LegacyRow.Decimal(row, "smartnet_invoicing"),
                    LegacyRow.Decimal(row, "smartnet_cost"),
                    LegacyRow.Decimal(row, "labor_invoicing"),
                    LegacyRow.Decimal(row, "mt_cont_invoicing"),
                    LegacyRow.Decimal(row, "rental_invoicing"));
            })
            .ToList();
        var employees = reader.IsConsumed
            ? []
            : (await reader.ReadAsync()).Select(item => LegacyRow.Int(LegacyRow.Of((object)item), "emp_id")).ToList();
        return (summaries, employees);
    }

    public async Task<decimal> GetQuotaAmountAsync(int employeeId, DateTime effectiveDate, CancellationToken ct = default)
    {
        // Legacy GetQuotaAmt 'SD' (v_emp_quota_setup is SELECT * FROM emp_quota_setup).
        var amount = await context.Set<EmployeeQuotaSetup>()
            .AsNoTracking()
            .Where(q => q.EmployeeId == employeeId && q.EffectiveDate <= effectiveDate)
            .OrderByDescending(q => q.EffectiveDate)
            .Select(q => (decimal?)q.QuotaAmount)
            .FirstOrDefaultAsync(ct);
        return Math.Round(amount ?? 0m, 2);
    }

    public async Task<(decimal Commission, decimal QuotaAttained)> GetEarnedBeforeAsync(int employeeId, int year, int month, CancellationToken ct = default)
    {
        // Legacy ProcessEmpCommission: the year's months before this one.
        var earlier = context.Set<EmployeeQuotaCompensation>()
            .AsNoTracking()
            .Where(c => c.EmployeeId == employeeId && c.PeriodYear == year && c.PeriodMonth < month);
        var commission = await earlier.SumAsync(c => (decimal?)c.CommissionEarned, ct) ?? 0m;
        var attained = await earlier.SumAsync(c => (decimal?)(c.ProductQuotaValue + c.ServiceRevenue + c.ContractRevenue), ct) ?? 0m;
        return (commission, attained);
    }

    public async Task<CommissionCredits?> GetCreditsAsync(int employeeId, int year, int month, CancellationToken ct = default)
    {
        var parameters = new DynamicParameters();
        parameters.Add("@emp_id", employeeId, DbType.Int32);
        parameters.Add("@month", (decimal)month, DbType.Decimal);
        parameters.Add("@year", (decimal)year, DbType.Decimal);
        var rows = await dapper.QueryAsync<dynamic>("dbo.usp_SalesCommission_getTotalCredits", parameters, CommandType.StoredProcedure, ct);
        if (rows.Count == 0)
        {
            return null;
        }

        var row = LegacyRow.Of((object)rows[0]);
        return new CommissionCredits(
            LegacyRow.Decimal(row, "prod_revenue"),
            LegacyRow.Decimal(row, "prod_cost"),
            LegacyRow.Decimal(row, "smartnet_revenue"),
            LegacyRow.Decimal(row, "smartnet_cost"),
            LegacyRow.Decimal(row, "service_revenue"),
            LegacyRow.Decimal(row, "engineering_revenue"),
            LegacyRow.Decimal(row, "maint_revenue"),
            LegacyRow.Decimal(row, "rental_revenue"));
    }

    public async Task<ProductMarginRetirement?> GetProductMarginRetirementAsync(decimal margin, CancellationToken ct = default)
    {
        // Legacy GetProdQuotaRetirementMultiplier: the row of the margin (0 without one) with the lowest and highest rows.
        var margins = context.Set<QuotaProductMargin>().AsNoTracking();
        var low = await margins.OrderBy(m => m.MarginPercent).Select(m => new { m.MarginPercent, m.QuotaRetirementPercent }).FirstOrDefaultAsync(ct);
        if (low is null)
        {
            return null;
        }

        var high = await margins.OrderByDescending(m => m.MarginPercent).Select(m => new { m.MarginPercent, m.QuotaRetirementPercent }).FirstAsync(ct);
        var retirement = await margins.Where(m => m.MarginPercent == margin).Select(m => (decimal?)m.QuotaRetirementPercent).FirstOrDefaultAsync(ct);
        return new ProductMarginRetirement(retirement ?? 0m, low.MarginPercent, low.QuotaRetirementPercent, high.MarginPercent, high.QuotaRetirementPercent);
    }

    public async Task<IReadOnlyList<QuotaPercentageBand>> GetQuotaPercentagesAsync(int employeeId, CancellationToken ct = default) =>
        // Legacy GetQuotaPercentage (v_emp_quota_percentages and v_employee are SELECT * of their tables).
        await (
                from band in context.Set<EmployeeQuotaPercentage>().AsNoTracking()
                join employee in context.Set<Employee>().AsNoTracking() on band.EmployeeId equals employee.EmployeeId
                where band.EmployeeId == employeeId
                orderby band.EmployeeId, band.MinimumPercentValue, band.MaximumPercentValue
                select new QuotaPercentageBand(band.MinimumPercentValue, band.MaximumPercentValue, band.DollarPerPercentagePoint))
            .ToListAsync(ct);

    public async Task SaveAsync(CommissionValues values, int userId, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(values);
        var parameters = new DynamicParameters();
        parameters.Add("@month", (decimal)values.Month, DbType.Decimal);
        parameters.Add("@year", (decimal)values.Year, DbType.Decimal);
        parameters.Add("@emp_id", values.EmployeeId, DbType.Int32);
        parameters.Add("@prod_rev", values.ProductRevenue, DbType.Decimal);
        parameters.Add("@prod_quota", values.ProductQuota, DbType.Decimal);
        parameters.Add("@srv_rev", values.ServiceRevenue, DbType.Decimal);
        parameters.Add("@contract_rev", values.ContractRevenue, DbType.Decimal);
        parameters.Add("@commission", values.Commission, DbType.Decimal);
        parameters.Add("@smartnet_rev", values.SmartNetRevenue, DbType.Decimal);
        parameters.Add("@smartnet_cost", values.SmartNetCost, DbType.Decimal);
        parameters.Add("@prod_cost", values.ProductCost, DbType.Decimal);
        parameters.Add("@user", userId, DbType.Int32);
        await dapper.ExecuteAsync("dbo.usp_sales_commission_save", parameters, CommandType.StoredProcedure, ct);
    }

    public async Task<IReadOnlyList<CommissionRowDto>> GetCommissionAsync(int employeeId, int year, int fromMonth, int toMonth, CancellationToken ct = default)
    {
        var parameters = new DynamicParameters();
        parameters.Add("@emp_id", employeeId, DbType.Int32);
        parameters.Add("@period_yr", (decimal)year, DbType.Decimal);
        parameters.Add("@start_period_mo", (decimal)fromMonth, DbType.Decimal);
        parameters.Add("@end_period_mo", (decimal)toMonth, DbType.Decimal);
        var rows = await dapper.QueryAsync<dynamic>("dbo.usp_SalesCommission_GetCommission", parameters, CommandType.StoredProcedure, ct);
        return rows.Select(item =>
            {
                var row = LegacyRow.Of((object)item);
                return new CommissionRowDto(
                    LegacyRow.Int(row, "emp_id"),
                    LegacyRow.Text(row, "emp_name"),
                    LegacyRow.Int(row, "year"),
                    LegacyRow.Int(row, "month"),
                    LegacyRow.Decimal(row, "prod_revenue"),
                    LegacyRow.Decimal(row, "prod_quota_value"),
                    LegacyRow.Decimal(row, "unit_cost"),
                    LegacyRow.Decimal(row, "smartnet_invoicing"),
                    LegacyRow.Decimal(row, "smartnet_cost"),
                    LegacyRow.Decimal(row, "service_revenue"),
                    LegacyRow.Decimal(row, "contract_revenue"),
                    LegacyRow.Decimal(row, "commission_earned"));
            })
            .ToList();
    }
}
