using System.Data;
using Acuative.InsideEdge.Application.Common.Exceptions;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.SharedKernel.Paging;
using Dapper;
using Microsoft.Data.SqlClient;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Repositories.Setup;

/// <summary>
/// Parameterized SQL of the Shift Template screen over the legacy employee, emp_emp_type, emp_employment_type,
/// emp_title, emp_shift_param, emp_shift_template and emp_shift_recurrence tables (shared with the running WinForms
/// application; no schema change). The reads are the legacy ShiftTemplate_GetTech, ShiftTemplate_GetEmpShiftParamByEmpId,
/// ShiftTemplate_GetEmpShiftTemplateByEmpId and SQL_ALL_RECURRENCE queries; the writes are the statements of
/// usp_ShiftTemplate_Save, matching curr_timestamp on every update.
/// </summary>
public sealed class ShiftTemplateQueries(IDapperContext dapper) : IShiftTemplateQueries, IShiftTemplateStore
{
    /// <summary>
    /// Legacy ShiftTemplate_GetTech as one filter (its UNION of two selects): employees of type TECH that are active
    /// with an employment type valid for 360, or that already have a shift template.
    /// </summary>
    private const string TechnicianFilter =
        "EXISTS (SELECT 1 FROM [dbo].[emp_emp_type] eet WHERE eet.[emp_id] = e.[emp_id] AND eet.[emp_type_cd] = 'TECH') " +
        "AND ((e.[active_ind] = 'Y' AND EXISTS (SELECT 1 FROM [dbo].[emp_employment_type] ety WHERE ety.[emp_employment_type_cd] = e.[emp_employment_type_cd] " +
        "AND ety.[employment_type_360_valid_ind] = 'Y')) " +
        "OR EXISTS (SELECT 1 FROM [dbo].[emp_shift_template] est WHERE est.[emp_id] = e.[emp_id]))";

    /// <summary>The columns of <see cref="ShiftTechnicianDto"/>, in the order of its constructor.</summary>
    private const string TechnicianSelect =
        "SELECT e.[emp_id] AS EmployeeId, RTRIM(e.[emp_last_name]) AS LastName, RTRIM(e.[emp_first_name]) AS FirstName, " +
        "dbo.f_concat(e.[emp_last_name], ', ', e.[emp_first_name]) AS FullName, RTRIM(e.[emp_city]) AS City, RTRIM(e.[emp_state]) AS State, " +
        "RTRIM(e.[emp_zip]) AS Zip, RTRIM(e.[emp_country]) AS Country, e.[active_ind] AS ActiveIndicator, e.[consultant_ind] AS ConsultantIndicator, " +
        "CAST(e.[zone] AS int) AS Zone, RTRIM(ttl.[emp_title_desc]) AS TitleDescription " +
        "FROM [dbo].[employee] e LEFT JOIN [dbo].[emp_title] ttl ON ttl.[emp_title_cd] = e.[emp_title_cd] ";

    /// <summary>The ORDER BY of each sortable technician column (whitelist); the legacy order is last and first name.</summary>
    private static readonly Dictionary<string, string> TechnicianOrder = new(StringComparer.OrdinalIgnoreCase)
    {
        [ShiftTechnicianSort.EmployeeId] = "e.[emp_id]",
        [ShiftTechnicianSort.FullName] = "e.[emp_last_name], e.[emp_first_name]",
        [ShiftTechnicianSort.City] = "e.[emp_city]",
        [ShiftTechnicianSort.State] = "e.[emp_state]",
        [ShiftTechnicianSort.Zip] = "e.[emp_zip]",
        [ShiftTechnicianSort.Country] = "e.[emp_country]",
        [ShiftTechnicianSort.ActiveIndicator] = "e.[active_ind]",
        [ShiftTechnicianSort.ConsultantIndicator] = "e.[consultant_ind]",
        [ShiftTechnicianSort.Zone] = "e.[zone]",
        [ShiftTechnicianSort.TitleDescription] = "ttl.[emp_title_desc]",
    };

    /// <summary>The columns of <see cref="ShiftParameterDto"/>, in the order of its constructor.</summary>
    private const string ParameterSelect =
        "SELECT p.[emp_id] AS EmployeeId, p.[travel_from_hrs] AS TravelFromHours, p.[travel_to_hrs] AS TravelToHours, p.[travel_max_hrs] AS TravelMaxHours, " +
        "p.[alt_travel_to_hrs] AS AlternateTravelToHours, RTRIM(p.[start_time]) AS StartTime, RTRIM(p.[end_time]) AS EndTime, " +
        "p.[snap_time_hrs] AS SnapTimeHours, p.[ot_hrs] AS OvertimeHours, p.[cost_km] AS CostPerKm, p.[cost_hrs] AS CostPerHour, p.[cost_ot] AS CostOvertime, " +
        "p.[last_update_userid] AS LastUpdateUserId, p.[last_update_dt] AS LastUpdateDate, " +
        "NULLIF(dbo.f_concat(u.[emp_last_name], ', ', u.[emp_first_name]), '') AS LastUpdateName, p.[curr_timestamp] AS RowVersion " +
        "FROM [dbo].[emp_shift_param] p LEFT JOIN [dbo].[employee] u ON u.[emp_id] = p.[last_update_userid] ";

    /// <summary>The columns of <see cref="ShiftTemplateRowDto"/>, in the order of its constructor.</summary>
    private const string TemplateSelect =
        "SELECT t.[emp_shift_id] AS TemplateId, t.[emp_id] AS EmployeeId, t.[sched_start_dt] AS StartDate, t.[sched_end_dt] AS EndDate, " +
        "RTRIM(t.[recurrence]) AS Recurrence, RTRIM(t.[start_time]) AS StartTime, RTRIM(t.[end_time]) AS EndTime, " +
        "t.[travel_to_hrs] AS TravelToHours, t.[travel_from_hrs] AS TravelFromHours, t.[travel_max_hrs] AS TravelMaxHours, t.[snap_time_hrs] AS SnapTimeHours, " +
        "t.[cost_km] AS CostPerKm, t.[cost_hrs] AS CostPerHour, t.[cost_ot] AS CostOvertime, t.[alt_travel_to_hrs] AS AlternateTravelToHours, " +
        "t.[ot_hrs] AS OvertimeHours, t.[last_update_userid] AS LastUpdateUserId, t.[last_update_dt] AS LastUpdateDate, t.[curr_timestamp] AS RowVersion " +
        "FROM [dbo].[emp_shift_template] t ";

    // ---- Reads ----

    public async Task<PagedResult<ShiftTechnicianDto>> GetTechniciansAsync(
        int? employeeId, ShiftTechnicianSort? sort, int page, int pageSize, CancellationToken ct = default)
    {
        var where = "WHERE (@employeeId IS NULL OR e.[emp_id] = @employeeId) AND " + TechnicianFilter + " ";
        var order = sort is not null && TechnicianOrder.TryGetValue(sort.Key, out var column)
            ? string.Join(", ", column.Split(", ").Select(c => c + (sort.Descending ? " DESC" : string.Empty))) + ", e.[emp_id]"
            : "e.[emp_last_name], e.[emp_first_name], e.[emp_id]";
        var parameters = new { employeeId, skip = (page - 1) * pageSize, take = pageSize };

        var total = await dapper.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM [dbo].[employee] e " + where + ";", parameters, ct: ct);
        var items = await dapper.QueryAsync<ShiftTechnicianDto>(
            TechnicianSelect + where + "ORDER BY " + order + " OFFSET @skip ROWS FETCH NEXT @take ROWS ONLY;", parameters, ct: ct);
        return new PagedResult<ShiftTechnicianDto>(items, page, pageSize, total);
    }

    public async Task<ShiftTechnicianDto?> FindTechnicianAsync(int employeeId, CancellationToken ct = default) =>
        (await dapper.QueryAsync<ShiftTechnicianDto>(
            TechnicianSelect + "WHERE e.[emp_id] = @employeeId AND " + TechnicianFilter + ";", new { employeeId }, ct: ct)).FirstOrDefault();

    public async Task<IReadOnlyList<int>> FilterTechniciansAsync(IReadOnlyCollection<int> employeeIds, CancellationToken ct = default)
    {
        if (employeeIds.Count == 0)
        {
            return [];
        }

        return await dapper.QueryAsync<int>(
            "SELECT e.[emp_id] FROM [dbo].[employee] e WHERE e.[emp_id] IN @employeeIds AND " + TechnicianFilter + ";",
            new { employeeIds },
            ct: ct);
    }

    public Task<string?> FindArsValidIndicatorAsync(int employeeId, CancellationToken ct = default) =>
        dapper.QuerySingleOrDefaultAsync<string?>(
            "SELECT [emp_360_valid_ind] FROM [dbo].[employee] WHERE [emp_id] = @employeeId;", new { employeeId }, ct: ct);

    public async Task<ShiftParameterDto?> FindParameterAsync(int employeeId, CancellationToken ct = default) =>
        (await dapper.QueryAsync<ShiftParameterDto>(ParameterSelect + "WHERE p.[emp_id] = @employeeId;", new { employeeId }, ct: ct)).FirstOrDefault();

    public Task<IReadOnlyList<ShiftTemplateRowDto>> GetTemplatesAsync(int employeeId, CancellationToken ct = default) =>
        dapper.QueryAsync<ShiftTemplateRowDto>(
            TemplateSelect + "WHERE t.[emp_id] = @employeeId ORDER BY t.[sched_start_dt], t.[emp_shift_id];", new { employeeId }, ct: ct);

    public Task<IReadOnlyList<ShiftRecurrenceOption>> GetActiveRecurrencesAsync(CancellationToken ct = default) =>
        dapper.QueryAsync<ShiftRecurrenceOption>(
            "SELECT RTRIM([recurrence]) AS Code, RTRIM([recurrence_desc]) AS Description FROM [dbo].[emp_shift_recurrence] " +
            "WHERE [active_ind] = 'Y' ORDER BY [recurrence];",
            ct: ct);

    // ---- Writes (usp_ShiftTemplate_Save) ----

    public Task InsertParameterAsync(int employeeId, ShiftParameterValues values, int userId, CancellationToken ct = default) =>
        Translate(() => dapper.ExecuteAsync(
            "INSERT INTO [dbo].[emp_shift_param] ([emp_id], [travel_to_hrs], [travel_from_hrs], [travel_max_hrs], [start_time], [end_time], " +
            "[snap_time_hrs], [cost_km], [cost_hrs], [cost_ot], [last_update_userid], [last_update_dt], [ot_hrs], [alt_travel_to_hrs]) " +
            "VALUES (@employeeId, @travelTo, @travelFrom, @travelMax, @startTime, @endTime, @snapTime, @costKm, @costHours, @costOvertime, " +
            "@userId, GETDATE(), @overtimeHours, @alternateTravelTo);",
            ParameterValues(employeeId, values, userId),
            ct: ct));

    public Task UpdateParameterAsync(int employeeId, ShiftParameterValues values, byte[] rowVersion, int userId, CancellationToken ct = default) =>
        Translate(async () =>
        {
            var parameters = ParameterValues(employeeId, values, userId);
            parameters.Add("rowVersion", rowVersion, DbType.Binary, size: 8);
            var updated = await dapper.ExecuteAsync(
                "UPDATE [dbo].[emp_shift_param] SET [travel_to_hrs] = @travelTo, [travel_from_hrs] = @travelFrom, [travel_max_hrs] = @travelMax, " +
                "[start_time] = @startTime, [end_time] = @endTime, [snap_time_hrs] = @snapTime, [cost_km] = @costKm, [cost_hrs] = @costHours, " +
                "[cost_ot] = @costOvertime, [last_update_userid] = @userId, [last_update_dt] = GETDATE(), [ot_hrs] = @overtimeHours, " +
                "[alt_travel_to_hrs] = @alternateTravelTo " +
                "WHERE [emp_id] = @employeeId AND [curr_timestamp] = @rowVersion;",
                parameters,
                ct: ct);
            return updated > 0 ? updated : throw new ConcurrencyConflictException("The shift parameter was changed or deleted since it was read.");
        });

    public Task SetArsValidIndicatorAsync(int employeeId, string indicator, int userId, CancellationToken ct = default) =>
        Translate(() => dapper.ExecuteAsync(
            "UPDATE [dbo].[employee] SET [emp_360_valid_ind] = @indicator, [last_update_userid] = @userId, [last_update_dt] = GETDATE() " +
            "WHERE [emp_id] = @employeeId AND [emp_360_valid_ind] <> @indicator;",
            new { employeeId, indicator = Ansi(indicator, 1), userId },
            ct: ct));

    public Task<int> InsertTemplateAsync(int employeeId, ShiftTemplateValues values, int userId, CancellationToken ct = default) =>
        Translate<int>(async () => await dapper.ExecuteScalarAsync<int>(
            "INSERT INTO [dbo].[emp_shift_template] ([emp_id], [sched_start_dt], [sched_end_dt], [recurrence], [start_time], [end_time], " +
            "[travel_to_hrs], [travel_from_hrs], [travel_max_hrs], [snap_time_hrs], [cost_km], [cost_hrs], [cost_ot], [last_update_userid], " +
            "[last_update_dt], [ot_hrs], [alt_travel_to_hrs]) " +
            "VALUES (@employeeId, @startDate, @endDate, @recurrence, @startTime, @endTime, @travelTo, @travelFrom, @travelMax, @snapTime, " +
            "@costKm, @costHours, @costOvertime, @userId, GETDATE(), @overtimeHours, @alternateTravelTo); " +
            "SELECT CAST(SCOPE_IDENTITY() AS int);",
            TemplateValues(employeeId, values, userId),
            ct: ct));

    public Task UpdateTemplateAsync(int employeeId, int templateId, ShiftTemplateValues values, byte[] rowVersion, int userId, CancellationToken ct = default) =>
        Translate(async () =>
        {
            var parameters = TemplateValues(employeeId, values, userId);
            parameters.Add("templateId", templateId);
            parameters.Add("rowVersion", rowVersion, DbType.Binary, size: 8);
            var updated = await dapper.ExecuteAsync(
                "UPDATE [dbo].[emp_shift_template] SET [sched_start_dt] = @startDate, [sched_end_dt] = @endDate, [recurrence] = @recurrence, " +
                "[start_time] = @startTime, [end_time] = @endTime, [travel_to_hrs] = @travelTo, [travel_from_hrs] = @travelFrom, " +
                "[travel_max_hrs] = @travelMax, [snap_time_hrs] = @snapTime, [cost_km] = @costKm, [cost_hrs] = @costHours, [cost_ot] = @costOvertime, " +
                "[last_update_userid] = @userId, [last_update_dt] = GETDATE(), [ot_hrs] = @overtimeHours, [alt_travel_to_hrs] = @alternateTravelTo " +
                "WHERE [emp_id] = @employeeId AND [emp_shift_id] = @templateId AND [curr_timestamp] = @rowVersion;",
                parameters,
                ct: ct);
            return updated > 0 ? updated : throw new ConcurrencyConflictException("The shift template row was changed or deleted since it was read.");
        });

    public Task EndTemplateAsync(int employeeId, int templateId, DateTime endDate, byte[] rowVersion, int userId, CancellationToken ct = default) =>
        Translate(async () =>
        {
            var parameters = new DynamicParameters(new { employeeId, templateId, endDate = endDate.Date, userId });
            parameters.Add("rowVersion", rowVersion, DbType.Binary, size: 8);
            var updated = await dapper.ExecuteAsync(
                "UPDATE [dbo].[emp_shift_template] SET [sched_end_dt] = @endDate, [last_update_userid] = @userId, [last_update_dt] = GETDATE() " +
                "WHERE [emp_id] = @employeeId AND [emp_shift_id] = @templateId AND [curr_timestamp] = @rowVersion;",
                parameters,
                ct: ct);
            return updated > 0 ? updated : throw new ConcurrencyConflictException("The current shift template was changed since it was read.");
        });

    private static DynamicParameters ParameterValues(int employeeId, ShiftParameterValues values, int userId)
    {
        var parameters = new DynamicParameters();
        parameters.Add("employeeId", employeeId);
        parameters.Add("travelTo", values.TravelToHours);
        parameters.Add("travelFrom", values.TravelFromHours);
        parameters.Add("travelMax", values.TravelMaxHours);
        parameters.Add("startTime", Ansi(values.StartTime, 5));
        parameters.Add("endTime", Ansi(values.EndTime, 5));
        parameters.Add("snapTime", values.SnapTimeHours);
        parameters.Add("costKm", values.CostPerKm);
        parameters.Add("costHours", values.CostPerHour);
        parameters.Add("costOvertime", values.CostOvertime);
        parameters.Add("overtimeHours", values.OvertimeHours);
        parameters.Add("alternateTravelTo", values.AlternateTravelToHours);
        parameters.Add("userId", userId);
        return parameters;
    }

    private static DynamicParameters TemplateValues(int employeeId, ShiftTemplateValues values, int userId)
    {
        var parameters = new DynamicParameters();
        parameters.Add("employeeId", employeeId);
        parameters.Add("startDate", values.StartDate.Date);
        parameters.Add("endDate", values.EndDate.Date);
        parameters.Add("recurrence", Ansi(values.Recurrence, 5));
        parameters.Add("startTime", Ansi(values.StartTime, 5));
        parameters.Add("endTime", Ansi(values.EndTime, 5));
        parameters.Add("travelTo", values.TravelToHours);
        parameters.Add("travelFrom", values.TravelFromHours);
        parameters.Add("travelMax", values.TravelMaxHours);
        parameters.Add("snapTime", values.SnapTimeHours);
        parameters.Add("costKm", values.CostPerKm);
        parameters.Add("costHours", values.CostPerHour);
        parameters.Add("costOvertime", values.CostOvertime);
        parameters.Add("overtimeHours", values.OvertimeHours);
        parameters.Add("alternateTravelTo", values.AlternateTravelToHours);
        parameters.Add("userId", userId);
        return parameters;
    }

    private static DbString Ansi(string? value, int length) => new() { Value = value, IsAnsi = true, Length = length };

    private static Task Translate(Func<Task<int>> action) => Translate<int>(action);

    /// <summary>SQL errors as the application's exceptions (duplicate key, foreign key, legacy concurrency error 50010).</summary>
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
        catch (SqlException ex) when (ex.Message.Contains("50010", StringComparison.Ordinal))
        {
            throw new ConcurrencyConflictException("The row was changed since it was read.", ex);
        }
    }

    private static bool Is(SqlException exception, params int[] numbers) =>
        numbers.Contains(exception.Number)
        || numbers.Any(n => exception.Message.StartsWith(n.ToString(System.Globalization.CultureInfo.InvariantCulture) + ":", StringComparison.Ordinal));
}
