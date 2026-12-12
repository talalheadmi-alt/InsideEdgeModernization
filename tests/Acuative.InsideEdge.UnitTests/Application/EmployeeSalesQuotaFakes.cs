using System.Globalization;
using Acuative.InsideEdge.Application.Common.Exceptions;
using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using Acuative.InsideEdge.Application.Setup.Employees.Persistence;

namespace Acuative.InsideEdge.UnitTests.Application;

/// <summary>
/// In-memory employee, emp_quota_setup and emp_quota_percentages tables for the Employee Sales Quota service. Deletes and
/// the employee update match the row version like the SQL; inserts reject a duplicate key. Every write is recorded.
/// </summary>
internal sealed class FakeSalesQuotaDb : IEmployeeSalesQuotaQueries, IEmployeeSalesQuotaStore, IEmployeeSearchQueries
{
    private long _version = 100;

    public Dictionary<int, SalesQuotaEmployeeDto> Employees { get; } = [];

    public List<(int EmployeeId, SalesQuotaRowDto Row)> Quotas { get; } = [];

    public List<(int EmployeeId, QuotaPercentageRowDto Row)> Percentages { get; } = [];

    public List<string> Writes { get; } = [];

    public int Reads { get; private set; }

    public string? SearchedText { get; private set; }

    /// <summary>Thrown by the next write (to simulate another user's change at save time).</summary>
    public Exception? FailNextWrite { get; set; }

    public byte[] NextVersion() => BitConverter.GetBytes(++_version);

    public SalesQuotaEmployeeDto AddEmployee(int employeeId, string active = "Y", string indicator = "A")
    {
        var employee = new SalesQuotaEmployeeDto(
            employeeId, "DOE", "JOHN", "SALES", active, indicator, 11005, "SMITH, ANN", new DateTime(2026, 3, 4, 14, 5, 0), NextVersion());
        Employees[employeeId] = employee;
        return employee;
    }

    public SalesQuotaRowDto AddQuota(int employeeId, DateTime effectiveDate, decimal amount)
    {
        var row = new SalesQuotaRowDto(effectiveDate, amount, 11005, new DateTime(2026, 1, 2), NextVersion());
        Quotas.Add((employeeId, row));
        return row;
    }

    public QuotaPercentageRowDto AddPercentage(int employeeId, decimal minimum, decimal maximum, decimal dollars, DateTime? effectiveDate)
    {
        var row = new QuotaPercentageRowDto(minimum, maximum, dollars, effectiveDate, 11005, new DateTime(2026, 1, 2), NextVersion());
        Percentages.Add((employeeId, row));
        return row;
    }

    public Task<SalesQuotaEmployeeDto?> FindEmployeeAsync(int employeeId, CancellationToken ct = default)
    {
        Reads++;
        return Task.FromResult(Employees.GetValueOrDefault(employeeId));
    }

    public Task<IReadOnlyList<SalesQuotaRowDto>> GetQuotasAsync(int employeeId, CancellationToken ct = default)
    {
        Reads++;
        return Task.FromResult<IReadOnlyList<SalesQuotaRowDto>>(
            Quotas.Where(q => q.EmployeeId == employeeId).Select(q => q.Row).OrderBy(r => r.EffectiveDate).ToList());
    }

    public Task<IReadOnlyList<QuotaPercentageRowDto>> GetPercentagesAsync(int employeeId, CancellationToken ct = default)
    {
        Reads++;
        return Task.FromResult<IReadOnlyList<QuotaPercentageRowDto>>(
            Percentages.Where(p => p.EmployeeId == employeeId).Select(p => p.Row)
                .OrderBy(r => r.MinimumPercentage).ThenBy(r => r.MaximumPercentage).ThenBy(r => r.DollarsPerPercentagePoint).ToList());
    }

    public Task UpdateCommissionPayableAsync(int employeeId, string indicator, byte[] rowVersion, int userId, CancellationToken ct = default)
    {
        ThrowIfFailing();
        if (!Employees.TryGetValue(employeeId, out var employee) || !employee.RowVersion.AsSpan().SequenceEqual(rowVersion))
        {
            throw new ConcurrencyConflictException("The employee was changed.");
        }

        Employees[employeeId] = employee with { CommissionPayableIndicator = indicator, LastUpdateUserId = userId, RowVersion = NextVersion() };
        Writes.Add($"employee {employeeId} {indicator} by {userId}");
        return Task.CompletedTask;
    }

    public Task DeleteQuotaAsync(int employeeId, DateTime effectiveDate, byte[] rowVersion, CancellationToken ct = default)
    {
        ThrowIfFailing();
        var index = Quotas.FindIndex(q => q.EmployeeId == employeeId && q.Row.EffectiveDate == effectiveDate && q.Row.RowVersion.AsSpan().SequenceEqual(rowVersion));
        if (index < 0)
        {
            throw new ConcurrencyConflictException("The quota row was changed.");
        }

        Quotas.RemoveAt(index);
        Writes.Add($"delete quota {effectiveDate:yyyy-MM-dd}");
        return Task.CompletedTask;
    }

    public Task InsertQuotaAsync(int employeeId, DateTime effectiveDate, decimal quotaAmount, int userId, CancellationToken ct = default)
    {
        ThrowIfFailing();
        if (Quotas.Any(q => q.EmployeeId == employeeId && q.Row.EffectiveDate == effectiveDate))
        {
            throw new DuplicateKeyException("Duplicate quota.");
        }

        Quotas.Add((employeeId, new SalesQuotaRowDto(effectiveDate, quotaAmount, userId, new DateTime(2026, 12, 15), NextVersion())));
        Writes.Add(string.Create(CultureInfo.InvariantCulture, $"insert quota {effectiveDate:yyyy-MM-dd} {quotaAmount} by {userId}"));
        return Task.CompletedTask;
    }

    public Task DeletePercentageAsync(int employeeId, QuotaPercentageKey key, byte[] rowVersion, CancellationToken ct = default)
    {
        ThrowIfFailing();
        var index = Percentages.FindIndex(p => p.EmployeeId == employeeId
            && p.Row.MinimumPercentage == key.MinimumPercentage && p.Row.MaximumPercentage == key.MaximumPercentage
            && p.Row.DollarsPerPercentagePoint == key.DollarsPerPercentagePoint && p.Row.RowVersion.AsSpan().SequenceEqual(rowVersion));
        if (index < 0)
        {
            throw new ConcurrencyConflictException("The percentage row was changed.");
        }

        Percentages.RemoveAt(index);
        Writes.Add(string.Create(CultureInfo.InvariantCulture, $"delete percentage {key.MinimumPercentage}-{key.MaximumPercentage}-{key.DollarsPerPercentagePoint}"));
        return Task.CompletedTask;
    }

    public Task InsertPercentageAsync(int employeeId, SalesQuotaPercentageValues values, int userId, CancellationToken ct = default)
    {
        ThrowIfFailing();
        if (Percentages.Any(p => p.EmployeeId == employeeId && p.Row.MinimumPercentage == values.MinimumPercentage
            && p.Row.MaximumPercentage == values.MaximumPercentage && p.Row.DollarsPerPercentagePoint == values.DollarsPerPercentagePoint))
        {
            throw new DuplicateKeyException("Duplicate percentage.");
        }

        Percentages.Add((employeeId, new QuotaPercentageRowDto(
            values.MinimumPercentage, values.MaximumPercentage, values.DollarsPerPercentagePoint, values.EffectiveDate, userId, new DateTime(2026, 12, 15), NextVersion())));
        Writes.Add(string.Create(
            CultureInfo.InvariantCulture,
            $"insert percentage {values.MinimumPercentage}-{values.MaximumPercentage}-{values.DollarsPerPercentagePoint} {values.EffectiveDate:yyyy-MM-dd} by {userId}"));
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<EmployeeSearchResult>> SearchByLastNameAsync(string lastNamePrefix, CancellationToken ct = default)
    {
        SearchedText = lastNamePrefix;
        return Task.FromResult<IReadOnlyList<EmployeeSearchResult>>([new EmployeeSearchResult(7, "DOE", "JOHN", "SALES", "Y", null)]);
    }

    public Task<IReadOnlyList<EmployeeTypeOption>> GetEmployeeTypesAsync(CancellationToken ct = default) => throw new NotSupportedException();

    public Task<IReadOnlyList<RegionOption>> GetRegionsAsync(CancellationToken ct = default) => throw new NotSupportedException();

    public Task<IReadOnlyList<DispatchZoneOption>> GetDispatchZonesAsync(CancellationToken ct = default) => throw new NotSupportedException();

    private void ThrowIfFailing()
    {
        if (FailNextWrite is { } failure)
        {
            FailNextWrite = null;
            throw failure;
        }
    }
}
