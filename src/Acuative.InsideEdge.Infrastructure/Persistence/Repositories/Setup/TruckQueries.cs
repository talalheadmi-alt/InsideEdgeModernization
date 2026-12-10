using System.Data;
using System.Globalization;
using Acuative.InsideEdge.Application.Common.Exceptions;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.SharedKernel.Paging;
using Dapper;
using Microsoft.Data.SqlClient;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Repositories.Setup;

/// <summary>
/// Parameterized SQL of the Trucks screen over the legacy trucks, employee, emp_emp_type, truck_chg and truck_maint
/// tables (shared with the running WinForms application; no schema change). A truck is saved with the legacy
/// procedures usp_Trucks_Save and usp_Trucks_AssignedTo, so the trucks, employee and truck_chg rows are the WinForms
/// ones. The maintenance writes are the statements of usp_Trucks_SaveTruckMaint (the date plus the server time, 2 ms
/// after a later record of the same day), with date arithmetic instead of its date strings and a curr_timestamp match
/// on update and delete.
/// </summary>
public sealed class TruckQueries(IDapperContext dapper) : ITruckQueries, ITruckStore
{
    private const int MaxEmployeeRows = 200;

    private const string TruckColumns =
        "t.[truck_id] AS TruckId, CAST(t.[assigned_truck_num] AS int) AS AssignedTruckNumber, RTRIM(t.[vin]) AS Vin, " +
        "RTRIM(t.[key_num]) AS KeyNumber, CAST(t.[year] AS int) AS [Year], RTRIM(t.[make]) AS Make, RTRIM(t.[model]) AS Model, " +
        "CAST(t.[cap_num] AS int) AS CapNumber, RTRIM(t.[lic_plate_num]) AS LicensePlateNumber, RTRIM(t.[registration_num]) AS RegistrationNumber, " +
        "CAST(t.[registration_expire_dt] AS datetime) AS RegistrationExpireDate, t.[mileage] AS Mileage, RTRIM(t.[condition]) AS Condition, " +
        "RTRIM(t.[ac_ind]) AS AcIndicator, RTRIM(t.[comments]) AS Comments, RTRIM(t.[active_ind]) AS ActiveIndicator, RTRIM(t.[wexcard_num]) AS WexCardNumber, " +
        "t.[gps_enabled] AS GpsEnabled, a.[emp_id] AS AssignedEmployeeId, RTRIM(a.[emp_last_name]) AS AssignedEmployeeLastName, " +
        "RTRIM(a.[emp_first_name]) AS AssignedEmployeeFirstName, RTRIM(a.[active_ind]) AS AssignedEmployeeActiveIndicator, " +
        "t.[last_update_userid] AS LastUpdateUserId, t.[last_update_dt] AS LastUpdateDate, " +
        "CONVERT(varchar(11), t.[last_update_userid]) + ISNULL(' - ' + RTRIM(u.[emp_last_name]) + ', ' + RTRIM(u.[emp_first_name]), '') AS LastUpdateUserName, " +
        "t.[curr_timestamp] AS RowVersion ";

    /// <summary>The assigned employee is the employee whose truck_id is the truck (legacy LEFT JOIN v_employee ON employee.truck_id = trucks.truck_id).</summary>
    private const string TruckSource =
        "FROM [dbo].[trucks] t " +
        "OUTER APPLY (SELECT TOP (1) e.[emp_id], e.[emp_last_name], e.[emp_first_name], e.[active_ind] FROM [dbo].[employee] e " +
        "WHERE e.[truck_id] = t.[truck_id] ORDER BY e.[emp_id]) a " +
        "LEFT JOIN [dbo].[employee] u ON u.[emp_id] = t.[last_update_userid] ";

    private const string EmployeeColumns =
        "e.[emp_id] AS EmployeeId, RTRIM(e.[emp_last_name]) AS LastName, RTRIM(e.[emp_first_name]) AS FirstName, ty.[emp_type_cd] AS EmployeeTypeCode, " +
        "RTRIM(e.[emp_state]) AS State, RTRIM(e.[active_ind]) AS ActiveIndicator, e.[truck_id] AS TruckId, " +
        "CAST(k.[assigned_truck_num] AS int) AS AssignedTruckNumber, RTRIM(k.[vin]) AS Vin ";

    /// <summary>Legacy GetEmployeeDetails joined v_emp_emp_type (one row per type); one row per employee here, with its first type.</summary>
    private const string EmployeeSource =
        "FROM [dbo].[employee] e " +
        "OUTER APPLY (SELECT TOP (1) RTRIM(x.[emp_type_cd]) AS [emp_type_cd] FROM [dbo].[emp_emp_type] x WHERE x.[emp_id] = e.[emp_id] ORDER BY x.[emp_type_cd]) ty " +
        "LEFT JOIN [dbo].[trucks] k ON k.[truck_id] = e.[truck_id] ";

    private const string MaintenanceColumns =
        "m.[truck_id] AS TruckId, m.[maint_dt] AS MaintenanceDate, m.[mileage] AS Mileage, RTRIM(m.[serviced_by]) AS ServicedBy, " +
        "m.[maint_amt] AS MaintenanceAmount, RTRIM(m.[truck_po]) AS PurchaseOrderNumber, RTRIM(m.[comments]) AS Comments, " +
        "m.[emp_id] AS DriverEmployeeId, ISNULL(RTRIM(d.[emp_last_name]) + ', ' + RTRIM(d.[emp_first_name]), CONVERT(varchar(11), m.[emp_id])) AS DriverName, " +
        "m.[approved_by] AS ApprovedByEmployeeId, " +
        "ISNULL(RTRIM(p.[emp_last_name]) + ', ' + RTRIM(p.[emp_first_name]), CONVERT(varchar(11), m.[approved_by])) AS ApprovedByName, " +
        "m.[last_update_userid] AS LastUpdateUserId, m.[last_update_dt] AS LastUpdateDate, " +
        "CONVERT(varchar(11), m.[last_update_userid]) + ISNULL(' - ' + RTRIM(u.[emp_last_name]) + ', ' + RTRIM(u.[emp_first_name]), '') AS LastUpdateUserName, " +
        "m.[curr_timestamp] AS RowVersion ";

    /// <summary>Legacy driver_name and approved_name: the name of an active employee, otherwise the id.</summary>
    private const string MaintenanceSource =
        "FROM [dbo].[truck_maint] m " +
        "LEFT JOIN [dbo].[employee] d ON d.[emp_id] = m.[emp_id] AND d.[active_ind] = 'Y' " +
        "LEFT JOIN [dbo].[employee] p ON p.[emp_id] = m.[approved_by] AND p.[active_ind] = 'Y' " +
        "LEFT JOIN [dbo].[employee] u ON u.[emp_id] = m.[last_update_userid] ";

    /// <summary>usp_Trucks_SaveTruckMaint: the entered date with the server time, 2 ms after the last record of that day.</summary>
    private const string MaintenanceTime =
        "SET @maint = DATEADD(day, DATEDIFF(day, @now, @maintenanceDate), @now); " +
        "SET @day = DATEADD(day, DATEDIFF(day, 0, @maint), 0); " +
        "SELECT TOP (1) @last = [maint_dt] FROM [dbo].[truck_maint] WITH (UPDLOCK, HOLDLOCK) " +
        "WHERE [truck_id] = @truckId AND [maint_dt] BETWEEN @day AND DATEADD(hour, 24, @day) ORDER BY [maint_dt] DESC; " +
        "IF (@last >= @maint) SET @maint = DATEADD(millisecond, 2, @last); ";

    /// <summary>Sort fields of TruckText.SortFields and their columns.</summary>
    private static readonly Dictionary<string, string[]> SortColumns = new(StringComparer.OrdinalIgnoreCase)
    {
        ["truckId"] = ["t.[truck_id]"],
        ["assignedTruckNumber"] = ["t.[assigned_truck_num]"],
        ["vin"] = ["t.[vin]"],
        ["year"] = ["t.[year]"],
        ["make"] = ["t.[make]"],
        ["model"] = ["t.[model]"],
        ["licensePlateNumber"] = ["t.[lic_plate_num]"],
        ["mileage"] = ["t.[mileage]"],
        ["activeIndicator"] = ["t.[active_ind]"],
        ["gpsEnabled"] = ["t.[gps_enabled]"],
        ["assignedEmployeeName"] = ["a.[emp_last_name]", "a.[emp_first_name]"],
        ["lastUpdateDate"] = ["t.[last_update_dt]"],
    };

    // ---- Trucks ----

    public async Task<PagedResult<TruckDto>> GetPageAsync(TruckSearch search, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(search);
        var parameters = new DynamicParameters();
        var conditions = new List<string>();
        if (search.ActiveOnly)
        {
            conditions.Add("t.[active_ind] = 'Y'");
        }

        if (search.EmployeeId is { } employeeId)
        {
            parameters.Add("employeeId", employeeId, DbType.Int32);
            conditions.Add("EXISTS (SELECT 1 FROM [dbo].[employee] s WHERE s.[truck_id] = t.[truck_id] AND s.[emp_id] = @employeeId)");
        }

        if (search.EmployeeLastNamePrefix is { } lastName)
        {
            // Legacy GetEmployeeDetails lists active employees only.
            parameters.Add("lastName", Ansi(EscapeLike(lastName) + "%", 70));
            conditions.Add("EXISTS (SELECT 1 FROM [dbo].[employee] s WHERE s.[truck_id] = t.[truck_id] AND s.[active_ind] = 'Y' AND s.[emp_last_name] LIKE @lastName ESCAPE '\\')");
        }

        if (search.TruckNumber is { } truckNumber)
        {
            parameters.Add("truckNumber", (short)truckNumber, DbType.Int16);
            conditions.Add("t.[assigned_truck_num] = @truckNumber");
        }

        if (search.VinPrefix is { } vin)
        {
            parameters.Add("vin", Ansi(EscapeLike(vin) + "%", 70));
            conditions.Add("t.[vin] LIKE @vin ESCAPE '\\'");
        }

        var where = conditions.Count == 0 ? string.Empty : "WHERE " + string.Join(" AND ", conditions) + " ";
        parameters.Add("skip", (search.Page - 1) * search.PageSize, DbType.Int32);
        parameters.Add("take", search.PageSize, DbType.Int32);

        var total = await dapper.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM [dbo].[trucks] t " + where + ";", parameters, ct: ct);
        var items = await dapper.QueryAsync<TruckDto>(
            "SELECT " + TruckColumns + TruckSource + where + "ORDER BY " + OrderBy(search) + " OFFSET @skip ROWS FETCH NEXT @take ROWS ONLY;",
            parameters,
            ct: ct);
        return new PagedResult<TruckDto>(items, search.Page, search.PageSize, total);
    }

    public async Task<TruckDto?> FindAsync(int truckId, CancellationToken ct = default) =>
        (await dapper.QueryAsync<TruckDto>(
            "SELECT " + TruckColumns + TruckSource + "WHERE t.[truck_id] = @truckId;", new { truckId }, ct: ct)).FirstOrDefault();

    public async Task<bool> TruckNumberExistsAsync(int truckNumber, CancellationToken ct = default)
    {
        var parameters = new DynamicParameters();
        parameters.Add("truckNumber", (short)truckNumber, DbType.Int16);
        return await dapper.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM [dbo].[trucks] WHERE [assigned_truck_num] = @truckNumber;", parameters, ct: ct) > 0;
    }

    public Task<IReadOnlyList<TruckEmployeeOption>> SearchEmployeesAsync(string? prefix, int take, CancellationToken ct = default) =>
        dapper.QueryAsync<TruckEmployeeOption>(
            $"SELECT TOP ({Math.Clamp(take, 1, MaxEmployeeRows)}) " + EmployeeColumns + EmployeeSource +
            "WHERE e.[active_ind] = 'Y' AND (@prefix IS NULL OR e.[emp_last_name] LIKE @prefix ESCAPE '\\' " +
            "OR e.[emp_first_name] LIKE @prefix ESCAPE '\\' OR CONVERT(varchar(11), e.[emp_id]) LIKE @prefix ESCAPE '\\') " +
            "ORDER BY e.[emp_last_name], e.[emp_first_name], e.[emp_id];",
            new { prefix = Ansi(prefix is null ? null : EscapeLike(prefix) + "%", 70) },
            ct: ct);

    public async Task<TruckEmployeeOption?> FindEmployeeAsync(int employeeId, CancellationToken ct = default) =>
        (await dapper.QueryAsync<TruckEmployeeOption>(
            "SELECT " + EmployeeColumns + EmployeeSource + "WHERE e.[emp_id] = @employeeId;", new { employeeId }, ct: ct)).FirstOrDefault();

    /// <summary>Legacy GetHistory: the truck_chg rows with "{id} - {Last}, {First}" names, in key order.</summary>
    public Task<IReadOnlyList<TruckHistoryDto>> GetHistoryAsync(int truckId, CancellationToken ct = default) =>
        dapper.QueryAsync<TruckHistoryDto>(
            "SELECT c.[truck_id] AS TruckId, c.[assign_dt] AS AssignDate, c.[from_emp_id] AS FromEmployeeId, " +
            "CONVERT(varchar(11), c.[from_emp_id]) + ISNULL(' - ' + RTRIM(f.[emp_last_name]) + ', ' + RTRIM(f.[emp_first_name]), '') AS FromEmployeeName, " +
            "c.[to_emp_id] AS ToEmployeeId, " +
            "CONVERT(varchar(11), c.[to_emp_id]) + ISNULL(' - ' + RTRIM(o.[emp_last_name]) + ', ' + RTRIM(o.[emp_first_name]), '') AS ToEmployeeName, " +
            "c.[last_update_userid] AS LastUpdateUserId, " +
            "CONVERT(varchar(11), c.[last_update_userid]) + ISNULL(' - ' + RTRIM(u.[emp_last_name]) + ', ' + RTRIM(u.[emp_first_name]), '') AS LastUpdateUserName, " +
            "c.[last_update_dt] AS LastUpdateDate " +
            "FROM [dbo].[truck_chg] c " +
            "LEFT JOIN [dbo].[employee] f ON f.[emp_id] = c.[from_emp_id] " +
            "LEFT JOIN [dbo].[employee] o ON o.[emp_id] = c.[to_emp_id] " +
            "LEFT JOIN [dbo].[employee] u ON u.[emp_id] = c.[last_update_userid] " +
            "WHERE c.[truck_id] = @truckId ORDER BY c.[assign_dt];",
            new { truckId },
            ct: ct);

    // ---- Truck maintenance ----

    public Task<IReadOnlyList<TruckMaintenanceDto>> GetMaintenanceAsync(int truckId, CancellationToken ct = default) =>
        dapper.QueryAsync<TruckMaintenanceDto>(
            "SELECT " + MaintenanceColumns + MaintenanceSource + "WHERE m.[truck_id] = @truckId ORDER BY m.[maint_dt] DESC;",
            new { truckId },
            ct: ct);

    public async Task<TruckMaintenanceDto?> FindMaintenanceAsync(int truckId, DateTime maintenanceDate, CancellationToken ct = default)
    {
        var parameters = new DynamicParameters();
        parameters.Add("truckId", truckId, DbType.Int32);
        parameters.Add("maintenanceDate", maintenanceDate, DbType.DateTime);
        return (await dapper.QueryAsync<TruckMaintenanceDto>(
            "SELECT " + MaintenanceColumns + MaintenanceSource + "WHERE m.[truck_id] = @truckId AND m.[maint_dt] = @maintenanceDate;",
            parameters,
            ct: ct)).FirstOrDefault();
    }

    // ---- Writes ----

    public Task<int?> SaveTruckAsync(TruckValues values, int truckId, byte[]? rowVersion, int userId, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(values);
        return Translate(async () =>
        {
            var parameters = new DynamicParameters();
            parameters.Add("vin", Ansi(values.Vin, 30));
            parameters.Add("key_num", Ansi(values.KeyNumber, 10));
            parameters.Add("truck_id", truckId, DbType.Int32);
            parameters.Add("year", values.Year ?? 0, DbType.Int32);
            parameters.Add("make", Ansi(values.Make, 25));
            parameters.Add("model", Ansi(values.Model, 25));
            parameters.Add("cap_num", values.CapNumber ?? 0, DbType.Int32);
            parameters.Add("lic_plate_num", Ansi(values.LicensePlateNumber, 8));
            parameters.Add("registration_num", Ansi(values.RegistrationNumber, 20));
            // @reg_expire_dt is varchar(20): yyyyMMdd converts to smalldatetime whatever the session's date format.
            parameters.Add("reg_expire_dt", Ansi(values.RegistrationExpireDate?.ToString("yyyyMMdd", CultureInfo.InvariantCulture), 20));
            parameters.Add("mileage", values.Mileage, DbType.Int32);
            parameters.Add("condition", Ansi(values.Condition, 10));
            parameters.Add("comments", Ansi(values.Comments, 255));
            parameters.Add("active_ind", Flag(values.ActiveIndicator));
            parameters.Add("ac_ind", Flag(values.AcIndicator));
            parameters.Add("assigned_truck_num", values.AssignedTruckNumber ?? 0, DbType.Int32);
            parameters.Add("wexcard_num", Ansi(values.WexCardNumber, 20));
            parameters.Add("last_update_userid", userId, DbType.Int32);
            parameters.Add("Mode", Ansi(truckId == 0 ? "A" : "U", 1));
            parameters.Add("curr_timestamp", rowVersion, DbType.Binary, size: 8);
            parameters.Add("gps_enabled", values.GpsEnabled, DbType.Boolean);
            parameters.Add("sql_message", dbType: DbType.AnsiString, direction: ParameterDirection.Output, size: 100);
            parameters.Add("MaxTruck_id", dbType: DbType.Int32, direction: ParameterDirection.Output);

            await dapper.ExecuteAsync("[dbo].[usp_Trucks_Save]", parameters, CommandType.StoredProcedure, ct);

            var message = parameters.Get<string?>("sql_message")?.Trim();
            if (string.Equals(message, "UPDATED BY ANOTHER USER", StringComparison.OrdinalIgnoreCase))
            {
                throw new ConcurrencyConflictException("The truck was changed by another user since it was read.");
            }

            if (string.Equals(message, "Record Saved Successfully", StringComparison.OrdinalIgnoreCase))
            {
                return parameters.Get<int?>("MaxTruck_id");
            }

            return string.Equals(message, "Record Updated Successfully", StringComparison.OrdinalIgnoreCase) ? truckId : (int?)null;
        });
    }

    public Task AssignEmployeeAsync(int truckId, int? toEmployeeId, int? fromEmployeeId, int userId, CancellationToken ct = default) =>
        Translate(async () =>
        {
            // Legacy SaveTruckDetails: @to_emp_id is 0 without an employee and @from_emp_id NULL without a previous one.
            var parameters = new DynamicParameters();
            parameters.Add("truck_id", truckId, DbType.Int32);
            parameters.Add("to_emp_id", toEmployeeId ?? 0, DbType.Int32);
            parameters.Add("from_emp_id", fromEmployeeId, DbType.Int32);
            parameters.Add("last_update_userid", userId, DbType.Int32);
            return await dapper.ExecuteAsync("[dbo].[usp_Trucks_AssignedTo]", parameters, CommandType.StoredProcedure, ct);
        });

    public Task<DateTime> InsertMaintenanceAsync(int truckId, TruckMaintenanceValues values, int userId, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(values);
        return Translate(async () => await dapper.ExecuteScalarAsync<DateTime>(
            "DECLARE @now datetime = GETDATE(), @maint datetime, @day datetime, @last datetime; " +
            MaintenanceTime +
            "INSERT INTO [dbo].[truck_maint] ([maint_dt], [truck_id], [maint_amt], [mileage], [serviced_by], [last_update_userid], [last_update_dt], " +
            "[truck_po], [comments], [emp_id], [approved_by]) " +
            "VALUES (@maint, @truckId, @amount, NULLIF(@mileage, 0), NULLIF(@servicedBy, ''), @userId, @now, NULLIF(@purchaseOrder, ''), " +
            "NULLIF(@comments, ''), NULLIF(@driverId, 0), NULLIF(@approvedById, 0)); " +
            "SELECT @maint;",
            MaintenanceParameters(truckId, values, userId),
            ct: ct));
    }

    public Task<DateTime> UpdateMaintenanceAsync(
        int truckId, DateTime originalDate, TruckMaintenanceValues values, byte[] rowVersion, int userId, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(values);
        return Translate(async () =>
        {
            var parameters = MaintenanceParameters(truckId, values, userId);
            parameters.Add("originalDate", originalDate, DbType.DateTime);
            parameters.Add("rowVersion", rowVersion, DbType.Binary, size: 8);
            var saved = await dapper.ExecuteScalarAsync<DateTime?>(
                "DECLARE @now datetime = GETDATE(), @maint datetime = @originalDate, @day datetime, @last datetime, @rows int; " +
                "IF (DATEDIFF(day, @originalDate, @maintenanceDate) <> 0) BEGIN " + MaintenanceTime + "END " +
                "UPDATE [dbo].[truck_maint] SET [maint_dt] = @maint, [maint_amt] = @amount, [mileage] = NULLIF(@mileage, 0), " +
                "[serviced_by] = NULLIF(@servicedBy, ''), [last_update_userid] = @userId, [last_update_dt] = @now, [emp_id] = NULLIF(@driverId, 0), " +
                "[truck_po] = NULLIF(@purchaseOrder, ''), [comments] = NULLIF(@comments, ''), [approved_by] = NULLIF(@approvedById, 0) " +
                "WHERE [maint_dt] = @originalDate AND [truck_id] = @truckId AND [curr_timestamp] = @rowVersion; " +
                "SET @rows = @@ROWCOUNT; " +
                "SELECT CASE WHEN @rows = 0 THEN NULL ELSE @maint END;",
                parameters,
                ct: ct);
            return saved ?? throw new ConcurrencyConflictException("The maintenance record was changed or deleted since it was read.");
        });
    }

    public Task DeleteMaintenanceAsync(int truckId, DateTime maintenanceDate, byte[] rowVersion, CancellationToken ct = default) =>
        Translate(async () =>
        {
            var parameters = new DynamicParameters();
            parameters.Add("truckId", truckId, DbType.Int32);
            parameters.Add("maintenanceDate", maintenanceDate, DbType.DateTime);
            parameters.Add("rowVersion", rowVersion, DbType.Binary, size: 8);
            var deleted = await dapper.ExecuteAsync(
                "DELETE FROM [dbo].[truck_maint] WHERE [maint_dt] = @maintenanceDate AND [truck_id] = @truckId AND [curr_timestamp] = @rowVersion;",
                parameters,
                ct: ct);
            return deleted > 0 ? deleted : throw new ConcurrencyConflictException("The maintenance record was changed or deleted since it was read.");
        });

    private static DynamicParameters MaintenanceParameters(int truckId, TruckMaintenanceValues values, int userId)
    {
        var parameters = new DynamicParameters();
        parameters.Add("truckId", truckId, DbType.Int32);
        parameters.Add("maintenanceDate", values.MaintenanceDate, DbType.DateTime);
        parameters.Add("mileage", values.Mileage ?? 0, DbType.Int32);
        parameters.Add("servicedBy", Ansi(values.ServicedBy, 15));
        parameters.Add("amount", values.MaintenanceAmount, DbType.Decimal, precision: 8, scale: 2);
        parameters.Add("purchaseOrder", Ansi(values.PurchaseOrderNumber, 20));
        parameters.Add("comments", Ansi(values.Comments, 500));
        parameters.Add("driverId", values.DriverEmployeeId ?? 0, DbType.Int32);
        parameters.Add("approvedById", values.ApprovedByEmployeeId ?? 0, DbType.Int32);
        parameters.Add("userId", userId, DbType.Int32);
        return parameters;
    }

    private static string OrderBy(TruckSearch search)
    {
        if (search.SortBy is not { } key || !SortColumns.TryGetValue(key, out var columns))
        {
            return "t.[assigned_truck_num] ASC, t.[truck_id] ASC";
        }

        var direction = search.Descending ? " DESC" : " ASC";
        var order = string.Join(", ", columns.Select(column => column + direction));
        return columns.Contains("t.[truck_id]") ? order : order + ", t.[truck_id] ASC";
    }

    private static string EscapeLike(string value) =>
        value.Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal)
            .Replace("[", "\\[", StringComparison.Ordinal);

    private static DbString Ansi(string? value, int length) => new() { Value = value, IsAnsi = true, Length = length };

    private static DbString Flag(string value) => new() { Value = value, IsAnsi = true, IsFixedLength = true, Length = 1 };

    /// <summary>
    /// SQL errors as the application's exceptions. The legacy procedures re-raise errors through usp_handle_exception
    /// as "{number}: {message}", so the number is also read from the start of the message.
    /// </summary>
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
