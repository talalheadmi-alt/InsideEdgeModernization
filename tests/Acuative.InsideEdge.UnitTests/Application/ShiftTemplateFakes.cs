using System.Data;
using Acuative.InsideEdge.Application.Common.Exceptions;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using Acuative.InsideEdge.Application.Setup.Employees.Persistence;
using Acuative.InsideEdge.Application.Setup.Scheduling.Contracts;
using Acuative.InsideEdge.Application.Setup.Scheduling.Persistence;
using Acuative.InsideEdge.SharedKernel.Paging;

namespace Acuative.InsideEdge.UnitTests.Application;

/// <summary>
/// In-memory emp_shift_param, emp_shift_template, emp_shift_recurrence and employee.emp_360_valid_ind for the Shift
/// Template service. Updates match the row version like the SQL statements do.
/// </summary>
internal sealed class FakeShiftTemplateDb : IShiftTemplateQueries, IShiftTemplateStore
{
    private int _version = 1000;
    private int _nextTemplateId = 100;
    private int _inserted;

    public Dictionary<int, ShiftTechnicianDto> Technicians { get; } = [];

    public Dictionary<int, string> Indicators { get; private set; } = [];

    public Dictionary<int, ShiftParameterDto> Parameters { get; private set; } = [];

    public List<ShiftTemplateRowDto> Templates { get; private set; } = [];

    /// <summary>The active recurrences in their table order (the legacy Add Template creates its rows in it).</summary>
    public List<ShiftRecurrenceOption> Recurrences { get; } =
    [
        new("FRI", "FRIDAY (WEEKLY)"),
        new("MON", "MONDAY (WEEKLY)"),
        new("THU", "THURSDAY (WEEKLY)"),
        new("TUE", "TUESDAY (WEEKLY)"),
        new("WED", "WEDNESDAY (WEEKLY)"),
    ];

    public List<string> Writes { get; private set; } = [];

    public (int? EmployeeId, ShiftTechnicianSort? Sort, int Page, int PageSize) LastList { get; private set; }

    /// <summary>When set, the template insert after this many inserts throws (a foreign key rejected it).</summary>
    public int? FailInsertAfter { get; set; }

    public int? LastUserId { get; private set; }

    public byte[] NextVersion() => BitConverter.GetBytes(++_version);

    public static ShiftTechnicianDto Technician(int id, string last, string first) =>
        new(id, last, first, $"{last}, {first}", "DALLAS", "TX", "75001", "US", "Y", "N", 4, "FIELD TECHNICIAN");

    public ShiftParameterDto AddParameter(int employeeId, string start = "08:00", string end = "17:00")
    {
        var parameter = new ShiftParameterDto(
            employeeId, 1.5m, 1.25m, 3m, 1m, start, end, 2m, 2.5m, 0.25m, 25m, 37.5m, 10428, new DateTime(2026, 1, 5, 10, 0, 0), "SHAH, PRITI K.", NextVersion());
        Parameters[employeeId] = parameter;
        return parameter;
    }

    public ShiftTemplateRowDto AddTemplate(int employeeId, string recurrence, DateTime start, DateTime? end)
    {
        var row = new ShiftTemplateRowDto(
            ++_nextTemplateId, employeeId, start, end, recurrence, "08:00", "17:00", 1.5m, 1.5m, 3m, 2m, 0.25m, 25m, 37.5m, 1m, 2m,
            10428, new DateTime(2026, 1, 5, 10, 0, 0), NextVersion());
        Templates.Add(row);
        return row;
    }

    public ShiftTemplateRowDto Row(int templateId) => Templates.Single(t => t.TemplateId == templateId);

    public Snapshot Take() => new(new(Indicators), new(Parameters), [.. Templates], [.. Writes]);

    public void Restore(Snapshot snapshot)
    {
        Indicators = new(snapshot.Indicators);
        Parameters = new(snapshot.Parameters);
        Templates = [.. snapshot.Templates];
        Writes = [.. snapshot.Writes];
    }

    // ---- Queries ----

    public Task<PagedResult<ShiftTechnicianDto>> GetTechniciansAsync(
        int? employeeId, ShiftTechnicianSort? sort, int page, int pageSize, CancellationToken ct = default)
    {
        LastList = (employeeId, sort, page, pageSize);
        var items = Technicians.Values.Where(t => employeeId is null || t.EmployeeId == employeeId).ToList();
        return Task.FromResult(new PagedResult<ShiftTechnicianDto>(items, page, pageSize, items.Count));
    }

    public Task<ShiftTechnicianDto?> FindTechnicianAsync(int employeeId, CancellationToken ct = default) =>
        Task.FromResult(Technicians.GetValueOrDefault(employeeId));

    public Task<IReadOnlyList<int>> FilterTechniciansAsync(IReadOnlyCollection<int> employeeIds, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<int>>(employeeIds.Where(Technicians.ContainsKey).ToList());

    public Task<string?> FindArsValidIndicatorAsync(int employeeId, CancellationToken ct = default) =>
        Task.FromResult(Indicators.GetValueOrDefault(employeeId));

    public Task<ShiftParameterDto?> FindParameterAsync(int employeeId, CancellationToken ct = default) =>
        Task.FromResult(Parameters.GetValueOrDefault(employeeId));

    public Task<IReadOnlyList<ShiftTemplateRowDto>> GetTemplatesAsync(int employeeId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<ShiftTemplateRowDto>>(
            Templates.Where(t => t.EmployeeId == employeeId).OrderBy(t => t.StartDate).ThenBy(t => t.TemplateId).ToList());

    public Task<IReadOnlyList<ShiftRecurrenceOption>> GetActiveRecurrencesAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<ShiftRecurrenceOption>>(Recurrences);

    // ---- Store ----

    public Task InsertParameterAsync(int employeeId, ShiftParameterValues values, int userId, CancellationToken ct = default)
    {
        if (Parameters.ContainsKey(employeeId))
        {
            throw new DuplicateKeyException("The technician has a shift parameter.");
        }

        Parameters[employeeId] = ToParameter(employeeId, values, userId);
        Writes.Add($"insert parameter {employeeId}");
        return Task.CompletedTask;
    }

    public Task UpdateParameterAsync(int employeeId, ShiftParameterValues values, byte[] rowVersion, int userId, CancellationToken ct = default)
    {
        if (!Parameters.TryGetValue(employeeId, out var existing) || !existing.RowVersion.SequenceEqual(rowVersion))
        {
            throw new ConcurrencyConflictException("The shift parameter was changed.");
        }

        Parameters[employeeId] = ToParameter(employeeId, values, userId);
        Writes.Add($"update parameter {employeeId}");
        return Task.CompletedTask;
    }

    public Task SetArsValidIndicatorAsync(int employeeId, string indicator, int userId, CancellationToken ct = default)
    {
        LastUserId = userId;
        if (Indicators.GetValueOrDefault(employeeId) != indicator)
        {
            Indicators[employeeId] = indicator;
            Writes.Add($"ars {employeeId} {indicator}");
        }

        return Task.CompletedTask;
    }

    public Task<int> InsertTemplateAsync(int employeeId, ShiftTemplateValues values, int userId, CancellationToken ct = default)
    {
        if (FailInsertAfter is { } limit && _inserted >= limit)
        {
            throw new ReferenceConstraintException("A foreign key rejected the row.");
        }

        _inserted++;
        var row = ToRow(++_nextTemplateId, employeeId, values, userId);
        Templates.Add(row);
        Writes.Add($"insert template {row.TemplateId} {values.Recurrence}");
        return Task.FromResult(row.TemplateId);
    }

    public Task UpdateTemplateAsync(int employeeId, int templateId, ShiftTemplateValues values, byte[] rowVersion, int userId, CancellationToken ct = default)
    {
        var index = Matching(employeeId, templateId, rowVersion);
        Templates[index] = ToRow(templateId, employeeId, values, userId);
        Writes.Add($"update template {templateId}");
        return Task.CompletedTask;
    }

    public Task EndTemplateAsync(int employeeId, int templateId, DateTime endDate, byte[] rowVersion, int userId, CancellationToken ct = default)
    {
        var index = Matching(employeeId, templateId, rowVersion);
        Templates[index] = Templates[index] with { EndDate = endDate, LastUpdateUserId = userId, RowVersion = NextVersion() };
        Writes.Add($"end template {templateId} {endDate:yyyy-MM-dd}");
        return Task.CompletedTask;
    }

    private int Matching(int employeeId, int templateId, byte[] rowVersion)
    {
        var index = Templates.FindIndex(t => t.EmployeeId == employeeId && t.TemplateId == templateId);
        if (index < 0 || !Templates[index].RowVersion.SequenceEqual(rowVersion))
        {
            throw new ConcurrencyConflictException("The shift template row was changed.");
        }

        return index;
    }

    private ShiftParameterDto ToParameter(int employeeId, ShiftParameterValues values, int userId) => new(
        employeeId, values.TravelFromHours, values.TravelToHours, values.TravelMaxHours, values.AlternateTravelToHours, values.StartTime,
        values.EndTime, values.SnapTimeHours, values.OvertimeHours, values.CostPerKm, values.CostPerHour, values.CostOvertime, userId,
        new DateTime(2026, 3, 10, 9, 30, 0), "SMITH, ANN", NextVersion());

    private ShiftTemplateRowDto ToRow(int templateId, int employeeId, ShiftTemplateValues values, int userId) => new(
        templateId, employeeId, values.StartDate, values.EndDate, values.Recurrence, values.StartTime, values.EndTime, values.TravelToHours,
        values.TravelFromHours, values.TravelMaxHours, values.SnapTimeHours, values.CostPerKm, values.CostPerHour, values.CostOvertime,
        values.AlternateTravelToHours, values.OvertimeHours, userId, new DateTime(2026, 3, 10, 9, 30, 0), NextVersion());

    public sealed record Snapshot(
        Dictionary<int, string> Indicators, Dictionary<int, ShiftParameterDto> Parameters, List<ShiftTemplateRowDto> Templates, List<string> Writes);
}

/// <summary>A unit of work over <see cref="FakeShiftTemplateDb"/> that restores the tables when the operation throws (a rollback).</summary>
internal sealed class ShiftTemplateUnitOfWork(FakeShiftTemplateDb db) : IUnitOfWork
{
    public int Transactions { get; private set; }

    public int Rollbacks { get; private set; }

    public IGenericRepository<T> Repository<T>() where T : class => throw new NotSupportedException();

    public IDapperContext Dapper => throw new NotSupportedException();

    public bool HasActiveTransaction => false;

    public Task<int> SaveChangesAsync(CancellationToken ct = default) => Task.FromResult(0);

    public Task BeginTransactionAsync(IsolationLevel isolationLevel = IsolationLevel.ReadCommitted, CancellationToken ct = default) => Task.CompletedTask;

    public Task CommitTransactionAsync(CancellationToken ct = default) => Task.CompletedTask;

    public Task RollbackTransactionAsync(CancellationToken ct = default) => Task.CompletedTask;

    public Task ExecuteInTransactionAsync(Func<CancellationToken, Task> operation, IsolationLevel isolationLevel = IsolationLevel.ReadCommitted, CancellationToken ct = default) =>
        ExecuteInTransactionAsync(
            async token =>
            {
                await operation(token);
                return true;
            },
            isolationLevel,
            ct);

    public async Task<T> ExecuteInTransactionAsync<T>(Func<CancellationToken, Task<T>> operation, IsolationLevel isolationLevel = IsolationLevel.ReadCommitted, CancellationToken ct = default)
    {
        Transactions++;
        var snapshot = db.Take();
        try
        {
            return await operation(ct);
        }
        catch
        {
            db.Restore(snapshot);
            Rollbacks++;
            throw;
        }
    }
}

/// <summary>The shared last name search: returns the matches it was given and records the prefix.</summary>
internal sealed class FakeShiftEmployeeSearch : IEmployeeSearchQueries
{
    public List<EmployeeSearchResult> Matches { get; } = [];

    public string? LastPrefix { get; private set; }

    public Task<IReadOnlyList<EmployeeSearchResult>> SearchByLastNameAsync(string lastNamePrefix, CancellationToken ct = default)
    {
        LastPrefix = lastNamePrefix;
        return Task.FromResult<IReadOnlyList<EmployeeSearchResult>>(Matches);
    }

    public Task<IReadOnlyList<EmployeeTypeOption>> GetEmployeeTypesAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<EmployeeTypeOption>>([]);

    public Task<IReadOnlyList<RegionOption>> GetRegionsAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<RegionOption>>([]);

    public Task<IReadOnlyList<DispatchZoneOption>> GetDispatchZonesAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<DispatchZoneOption>>([]);
}
