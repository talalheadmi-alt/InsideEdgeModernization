using System.Linq.Expressions;
using Acuative.InsideEdge.Application.Common.Exceptions;
using Acuative.InsideEdge.Application.Setup.Scheduling.Contracts;
using Acuative.InsideEdge.Application.Setup.Scheduling.Persistence;
using Acuative.InsideEdge.Domain.Setup.Employees;
using Acuative.InsideEdge.Domain.Setup.Geography;
using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Acuative.InsideEdge.SharedKernel.Paging;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Scheduling.Queries;

/// <summary>
/// The queries of the Shift Template screen over the legacy employee, emp_emp_type, emp_employment_type, emp_title,
/// emp_shift_param, emp_shift_template and emp_shift_recurrence tables (shared with the running WinForms application; no
/// schema change), as LINQ on the tables EF maps. The reads are the legacy ShiftTemplate_GetTech,
/// ShiftTemplate_GetEmpShiftParamByEmpId, ShiftTemplate_GetEmpShiftTemplateByEmpId and SQL_ALL_RECURRENCE queries; the
/// writes are the statements of usp_ShiftTemplate_Save, matching curr_timestamp on every update.
/// </summary>
public sealed class ShiftTemplateQueries(AppDbContext context) : IShiftTemplateQueries, IShiftTemplateStore
{
    /// <summary>The length of the char(5) time and recurrence columns.</summary>
    private const int CodeLength = 5;

    /// <summary>An employee with its title (LEFT JOIN emp_title), the source of a technician row.</summary>
    private sealed class TechnicianSource
    {
        public Employee Employee { get; init; } = null!;

        public EmpTitle? Title { get; init; }
    }

    /// <summary>The order of each sortable technician column (whitelist); the legacy order is last and first name.</summary>
    private static readonly Dictionary<string, Func<IQueryable<TechnicianSource>, bool, IOrderedQueryable<TechnicianSource>>> TechnicianOrder =
        new(StringComparer.OrdinalIgnoreCase)
        {
            [ShiftTechnicianSort.EmployeeId] = (q, descending) => Order(q, s => s.Employee.EmployeeId, descending),
            [ShiftTechnicianSort.FullName] = (q, descending) =>
                ThenOrder(Order(q, s => s.Employee.LastName, descending), s => s.Employee.FirstName, descending),
            [ShiftTechnicianSort.City] = (q, descending) => Order(q, s => s.Employee.City, descending),
            [ShiftTechnicianSort.State] = (q, descending) => Order(q, s => s.Employee.State, descending),
            [ShiftTechnicianSort.Zip] = (q, descending) => Order(q, s => s.Employee.Zip, descending),
            [ShiftTechnicianSort.Country] = (q, descending) => Order(q, s => s.Employee.Country, descending),
            [ShiftTechnicianSort.ActiveIndicator] = (q, descending) => Order(q, s => s.Employee.ActiveInd, descending),
            [ShiftTechnicianSort.ConsultantIndicator] = (q, descending) => Order(q, s => s.Employee.ConsultantIndicator, descending),
            [ShiftTechnicianSort.Zone] = (q, descending) => Order(q, s => s.Employee.Zone, descending),
            [ShiftTechnicianSort.TitleDescription] = (q, descending) => Order(q, s => s.Title!.EmpTitleDesc, descending),
        };

    // ---- Reads ----

    public async Task<PagedResult<ShiftTechnicianDto>> GetTechniciansAsync(
        int? employeeId, ShiftTechnicianSort? sort, int page, int pageSize, CancellationToken ct = default)
    {
        var total = await Technicians().CountAsync(e => employeeId == null || e.EmployeeId == employeeId, ct);

        var source = TechnicianSources().Where(s => employeeId == null || s.Employee.EmployeeId == employeeId);
        // Every sort ends with the employee id; sorting by the employee id itself needs no second key.
        var ordered = sort is not null && TechnicianOrder.TryGetValue(sort.Key, out var order)
            ? order(source, sort.Descending)
            : source.OrderBy(s => s.Employee.LastName).ThenBy(s => s.Employee.FirstName);
        if (sort is null || !string.Equals(sort.Key, ShiftTechnicianSort.EmployeeId, StringComparison.OrdinalIgnoreCase))
        {
            ordered = ordered.ThenBy(s => s.Employee.EmployeeId);
        }

        var skip = (page - 1) * pageSize;
        var items = await ToTechnicians(ordered.Skip(skip).Take(pageSize)).ToListAsync(ct);
        return new PagedResult<ShiftTechnicianDto>(items, page, pageSize, total);
    }

    public Task<ShiftTechnicianDto?> FindTechnicianAsync(int employeeId, CancellationToken ct = default) =>
        ToTechnicians(TechnicianSources().Where(s => s.Employee.EmployeeId == employeeId)).FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<int>> FilterTechniciansAsync(IReadOnlyCollection<int> employeeIds, CancellationToken ct = default)
    {
        if (employeeIds.Count == 0)
        {
            return [];
        }

        return await Technicians().Where(e => employeeIds.Contains(e.EmployeeId)).Select(e => e.EmployeeId).ToListAsync(ct);
    }

    public Task<string?> FindArsValidIndicatorAsync(int employeeId, CancellationToken ct = default) =>
        context.Set<Employee>()
            .Where(e => e.EmployeeId == employeeId)
            .Select(e => (string?)e.Employee360ValidIndicator)
            .SingleOrDefaultAsync(ct);

    public Task<ShiftParameterDto?> FindParameterAsync(int employeeId, CancellationToken ct = default) =>
        (from p in context.Set<EmployeeShiftParameter>()
         join u in context.Set<Employee>() on p.LastUpdateUserId equals u.EmployeeId into users
         from u in users.DefaultIfEmpty()
         where p.EmployeeId == employeeId
         let name = DatabaseFunctions.Concat(u!.LastName, ", ", u.FirstName)
         select new ShiftParameterDto(
             p.EmployeeId,
             p.TravelFromHours,
             p.TravelToHours,
             p.TravelMaximumHours,
             p.AlternateTravelToHours,
             p.StartTime.TrimEnd(),
             p.EndTime.TrimEnd(),
             p.SnapTimeHours,
             p.OvertimeHours,
             p.CostKilometer,
             p.CostHours,
             p.CostOvertime,
             p.LastUpdateUserId,
             p.LastUpdateDateTime,
             name == "" ? null : name,
             p.RowVersion))
        .FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<ShiftTemplateRowDto>> GetTemplatesAsync(int employeeId, CancellationToken ct = default) =>
        await context.Set<EmployeeShiftTemplate>()
            .Where(t => t.EmployeeId == employeeId)
            .OrderBy(t => t.ScheduleStartDate)
            .ThenBy(t => t.EmployeeShiftId)
            .Select(t => new ShiftTemplateRowDto(
                t.EmployeeShiftId,
                t.EmployeeId,
                t.ScheduleStartDate,
                t.ScheduleEndDate,
                t.Recurrence.TrimEnd(),
                t.StartTime.TrimEnd(),
                t.EndTime.TrimEnd(),
                t.TravelToHours,
                t.TravelFromHours,
                t.TravelMaximumHours,
                t.SnapTimeHours,
                t.CostKilometer,
                t.CostHours,
                t.CostOvertime,
                t.AlternateTravelToHours,
                t.OvertimeHours,
                t.LastUpdateUserId,
                t.LastUpdateDateTime,
                t.RowVersion))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<ShiftRecurrenceOption>> GetActiveRecurrencesAsync(CancellationToken ct = default) =>
        await context.Set<EmployeeShiftRecurrence>()
            .Where(r => r.ActiveIndicator == "Y")
            .OrderBy(r => r.Recurrence)
            .Select(r => new ShiftRecurrenceOption(r.Recurrence.TrimEnd(), r.RecurrenceDescription.TrimEnd()))
            .ToListAsync(ct);

    /// <summary>
    /// Legacy ShiftTemplate_GetTech as one condition (its UNION of two selects): employees of type TECH that are active
    /// with an employment type valid for 360, or that already have a shift template.
    /// </summary>
    private IQueryable<Employee> Technicians() =>
        context.Set<Employee>().Where(e =>
            context.Set<EmployeeEmployeeType>().Any(t => t.EmployeeId == e.EmployeeId && t.EmployeeTypeCode == "TECH")
            && ((e.ActiveInd == "Y"
                    && context.Set<EmployeeEmploymentType>().Any(y =>
                        y.EmployeeEmploymentTypeCode == e.EmployeeEmploymentTypeCode && y.EmploymentType360ValidIndicator == "Y"))
                || context.Set<EmployeeShiftTemplate>().Any(s => s.EmployeeId == e.EmployeeId)));

    private IQueryable<TechnicianSource> TechnicianSources() =>
        from e in Technicians()
        join t in context.Set<EmpTitle>() on e.TitleCode equals t.EmpTitleCd into titles
        from t in titles.DefaultIfEmpty()
        select new TechnicianSource { Employee = e, Title = t };

    private static IQueryable<ShiftTechnicianDto> ToTechnicians(IQueryable<TechnicianSource> source) =>
        source.Select(s => new ShiftTechnicianDto(
            s.Employee.EmployeeId,
            s.Employee.LastName.TrimEnd(),
            s.Employee.FirstName.TrimEnd(),
            DatabaseFunctions.Concat(s.Employee.LastName, ", ", s.Employee.FirstName)!,
            s.Employee.City!.TrimEnd(),
            s.Employee.State!.TrimEnd(),
            s.Employee.Zip!.TrimEnd(),
            s.Employee.Country!.TrimEnd(),
            s.Employee.ActiveInd,
            s.Employee.ConsultantIndicator,
            (int?)s.Employee.Zone,
            s.Title!.EmpTitleDesc.TrimEnd()));

    private static IOrderedQueryable<TechnicianSource> Order<TKey>(
        IQueryable<TechnicianSource> source, Expression<Func<TechnicianSource, TKey>> key, bool descending) =>
        descending ? source.OrderByDescending(key) : source.OrderBy(key);

    private static IOrderedQueryable<TechnicianSource> ThenOrder<TKey>(
        IOrderedQueryable<TechnicianSource> source, Expression<Func<TechnicianSource, TKey>> key, bool descending) =>
        descending ? source.ThenByDescending(key) : source.ThenBy(key);

    // ---- Writes (usp_ShiftTemplate_Save) ----

    public Task InsertParameterAsync(int employeeId, ShiftParameterValues values, int userId, CancellationToken ct = default) =>
        Translate(async () =>
        {
            var parameter = new EmployeeShiftParameter
            {
                EmployeeId = employeeId,
                TravelToHours = values.TravelToHours,
                TravelFromHours = values.TravelFromHours,
                TravelMaximumHours = values.TravelMaxHours,
                StartTime = Fit(values.StartTime, CodeLength)!,
                EndTime = Fit(values.EndTime, CodeLength)!,
                SnapTimeHours = values.SnapTimeHours,
                CostKilometer = values.CostPerKm,
                CostHours = values.CostPerHour,
                CostOvertime = values.CostOvertime,
                LastUpdateUserId = userId,
                LastUpdateDateTime = await DatabaseNowAsync(ct),
                OvertimeHours = values.OvertimeHours,
                AlternateTravelToHours = values.AlternateTravelToHours,
            };
            return await SaveNewAsync(parameter, ct);
        });

    public Task UpdateParameterAsync(int employeeId, ShiftParameterValues values, byte[] rowVersion, int userId, CancellationToken ct = default) =>
        Translate(async () =>
        {
            var startTime = Fit(values.StartTime, CodeLength);
            var endTime = Fit(values.EndTime, CodeLength);
            var updated = await context.Set<EmployeeShiftParameter>()
                .Where(p => p.EmployeeId == employeeId && p.RowVersion == rowVersion)
                .ExecuteUpdateAsync(
                    s => s.SetProperty(p => p.TravelToHours, values.TravelToHours)
                        .SetProperty(p => p.TravelFromHours, values.TravelFromHours)
                        .SetProperty(p => p.TravelMaximumHours, values.TravelMaxHours)
                        .SetProperty(p => p.StartTime, startTime)
                        .SetProperty(p => p.EndTime, endTime)
                        .SetProperty(p => p.SnapTimeHours, values.SnapTimeHours)
                        .SetProperty(p => p.CostKilometer, values.CostPerKm)
                        .SetProperty(p => p.CostHours, values.CostPerHour)
                        .SetProperty(p => p.CostOvertime, values.CostOvertime)
                        .SetProperty(p => p.LastUpdateUserId, userId)
                        .SetProperty(p => p.LastUpdateDateTime, p => DateTime.Now)
                        .SetProperty(p => p.OvertimeHours, values.OvertimeHours)
                        .SetProperty(p => p.AlternateTravelToHours, values.AlternateTravelToHours),
                    ct);
            return updated > 0 ? updated : throw new ConcurrencyConflictException("The shift parameter was changed or deleted since it was read.");
        });

    public Task SetArsValidIndicatorAsync(int employeeId, string indicator, int userId, CancellationToken ct = default) =>
        Translate(() =>
        {
            var value = Fit(indicator, 1);
            return context.Set<Employee>()
                .Where(e => e.EmployeeId == employeeId && e.Employee360ValidIndicator != value)
                .ExecuteUpdateAsync(
                    s => s.SetProperty(e => e.Employee360ValidIndicator, value)
                        .SetProperty(e => e.LastUpdateUserId, userId)
                        .SetProperty(e => e.LastUpdateDateTime, e => DateTime.Now),
                    ct);
        });

    public Task<int> InsertTemplateAsync(int employeeId, ShiftTemplateValues values, int userId, CancellationToken ct = default) =>
        Translate(async () =>
        {
            var template = new EmployeeShiftTemplate
            {
                EmployeeId = employeeId,
                ScheduleStartDate = values.StartDate.Date,
                ScheduleEndDate = values.EndDate.Date,
                Recurrence = Fit(values.Recurrence, CodeLength)!,
                StartTime = Fit(values.StartTime, CodeLength)!,
                EndTime = Fit(values.EndTime, CodeLength)!,
                TravelToHours = values.TravelToHours,
                TravelFromHours = values.TravelFromHours,
                TravelMaximumHours = values.TravelMaxHours,
                SnapTimeHours = values.SnapTimeHours,
                CostKilometer = values.CostPerKm,
                CostHours = values.CostPerHour,
                CostOvertime = values.CostOvertime,
                LastUpdateUserId = userId,
                LastUpdateDateTime = await DatabaseNowAsync(ct),
                OvertimeHours = values.OvertimeHours,
                AlternateTravelToHours = values.AlternateTravelToHours,
            };
            await SaveNewAsync(template, ct);
            return template.EmployeeShiftId;
        });

    public Task UpdateTemplateAsync(int employeeId, int templateId, ShiftTemplateValues values, byte[] rowVersion, int userId, CancellationToken ct = default) =>
        Translate(async () =>
        {
            var startDate = values.StartDate.Date;
            var endDate = (DateTime?)values.EndDate.Date;
            var recurrence = Fit(values.Recurrence, CodeLength);
            var startTime = Fit(values.StartTime, CodeLength);
            var endTime = Fit(values.EndTime, CodeLength);
            var updated = await context.Set<EmployeeShiftTemplate>()
                .Where(t => t.EmployeeId == employeeId && t.EmployeeShiftId == templateId && t.RowVersion == rowVersion)
                .ExecuteUpdateAsync(
                    s => s.SetProperty(t => t.ScheduleStartDate, startDate)
                        .SetProperty(t => t.ScheduleEndDate, endDate)
                        .SetProperty(t => t.Recurrence, recurrence)
                        .SetProperty(t => t.StartTime, startTime)
                        .SetProperty(t => t.EndTime, endTime)
                        .SetProperty(t => t.TravelToHours, values.TravelToHours)
                        .SetProperty(t => t.TravelFromHours, values.TravelFromHours)
                        .SetProperty(t => t.TravelMaximumHours, values.TravelMaxHours)
                        .SetProperty(t => t.SnapTimeHours, values.SnapTimeHours)
                        .SetProperty(t => t.CostKilometer, values.CostPerKm)
                        .SetProperty(t => t.CostHours, values.CostPerHour)
                        .SetProperty(t => t.CostOvertime, values.CostOvertime)
                        .SetProperty(t => t.LastUpdateUserId, userId)
                        .SetProperty(t => t.LastUpdateDateTime, t => DateTime.Now)
                        .SetProperty(t => t.OvertimeHours, values.OvertimeHours)
                        .SetProperty(t => t.AlternateTravelToHours, values.AlternateTravelToHours),
                    ct);
            return updated > 0 ? updated : throw new ConcurrencyConflictException("The shift template row was changed or deleted since it was read.");
        });

    public Task EndTemplateAsync(int employeeId, int templateId, DateTime endDate, byte[] rowVersion, int userId, CancellationToken ct = default) =>
        Translate(async () =>
        {
            var end = (DateTime?)endDate.Date;
            var updated = await context.Set<EmployeeShiftTemplate>()
                .Where(t => t.EmployeeId == employeeId && t.EmployeeShiftId == templateId && t.RowVersion == rowVersion)
                .ExecuteUpdateAsync(
                    s => s.SetProperty(t => t.ScheduleEndDate, end)
                        .SetProperty(t => t.LastUpdateUserId, userId)
                        .SetProperty(t => t.LastUpdateDateTime, t => DateTime.Now),
                    ct);
            return updated > 0 ? updated : throw new ConcurrencyConflictException("The current shift template was changed since it was read.");
        });

    /// <summary>
    /// GETDATE() of the database server, which the legacy INSERT stored as last_update_dt (an EF INSERT sends values
    /// only): read first, so the stamp keeps the clock and time zone of the database server, not of the API host.
    /// </summary>
    private Task<DateTime> DatabaseNowAsync(CancellationToken ct) =>
        context.Set<Employee>().Select(_ => DateTime.Now).FirstAsync(ct);

    /// <summary>Inserts a new row and detaches it, so the request's shared context does not keep it.</summary>
    private async Task<int> SaveNewAsync<TEntity>(TEntity entity, CancellationToken ct)
        where TEntity : class
    {
        context.Add(entity);
        try
        {
            return await context.SaveChangesAsync(ct);
        }
        finally
        {
            context.Entry(entity).State = EntityState.Detached;
        }
    }

    /// <summary>A value cut to the column length, as the legacy fixed-length ANSI parameter silently did.</summary>
    private static string? Fit(string? value, int length) => value is not null && value.Length > length ? value[..length] : value;

    /// <summary>SQL errors as the application's exceptions (duplicate key, foreign key, legacy concurrency error 50010).</summary>
    private static async Task<T> Translate<T>(Func<Task<T>> action)
    {
        try
        {
            return await action();
        }
        catch (Exception ex) when (Sql(ex) is { } sql && Is(sql, 2601, 2627))
        {
            throw new DuplicateKeyException("A row with the same key already exists.", sql);
        }
        catch (Exception ex) when (Sql(ex) is { } sql && Is(sql, 547))
        {
            throw new ReferenceConstraintException("A foreign key rejected the change.", sql);
        }
        catch (Exception ex) when (Sql(ex) is { } sql && sql.Message.Contains("50010", StringComparison.Ordinal))
        {
            throw new ConcurrencyConflictException("The row was changed since it was read.", sql);
        }
    }

    /// <summary>The SqlException of a failed command: itself, or the inner exception of an EF DbUpdateException.</summary>
    private static SqlException? Sql(Exception exception) => exception switch
    {
        SqlException sql => sql,
        DbUpdateException { InnerException: SqlException sql } => sql,
        _ => null,
    };

    private static bool Is(SqlException exception, params int[] numbers) =>
        numbers.Contains(exception.Number)
        || numbers.Any(n => exception.Message.StartsWith(n.ToString(System.Globalization.CultureInfo.InvariantCulture) + ":", StringComparison.Ordinal));
}
