using System.Data;
using System.Data.SqlTypes;
using System.Globalization;
using System.Linq.Expressions;
using System.Runtime.ExceptionServices;
using Acuative.InsideEdge.Application.Common.Exceptions;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Inventory.Contracts;
using Acuative.InsideEdge.Application.Setup.Inventory.Persistence;
using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Acuative.InsideEdge.SharedKernel.Paging;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Inventory.Queries;

/// <summary>
/// Queries of the Trucks screen over the legacy trucks, employee, emp_emp_type, truck_chg and truck_maint tables
/// (shared with the running WinForms application; no schema change), as EF Core LINQ on <see cref="AppDbContext"/>.
/// A truck is saved with the legacy procedures usp_Trucks_Save and usp_Trucks_AssignedTo, so the trucks, employee and
/// truck_chg rows are the WinForms ones. The maintenance writes are the statements of usp_Trucks_SaveTruckMaint (the
/// date plus the server time, 2 ms after a later record of the same day), with a curr_timestamp match on update and
/// delete.
/// </summary>
public sealed class TruckQueries(IDapperContext dapper, AppDbContext context) : ITruckQueries, ITruckStore
{
    private const int MaxEmployeeRows = 200;

    /// <summary>The length of the LIKE parameters of the legacy statements (varchar(70)).</summary>
    private const int PatternLength = 70;

    private const string ConcurrencyMessage = "The maintenance record was changed or deleted since it was read.";

    /// <summary>Sort fields of TruckText.SortFields and their columns.</summary>
    private static readonly Dictionary<string, Expression<Func<TruckRow, object?>>[]> SortColumns = new(StringComparer.OrdinalIgnoreCase)
    {
        ["truckId"] = [r => r.Truck.TruckId],
        ["assignedTruckNumber"] = [r => r.Truck.AssignedTruckNumber],
        ["vin"] = [r => r.Truck.Vin],
        ["year"] = [r => r.Truck.Year],
        ["make"] = [r => r.Truck.Make],
        ["model"] = [r => r.Truck.Model],
        ["licensePlateNumber"] = [r => r.Truck.LicensePlateNumber],
        ["mileage"] = [r => r.Truck.Mileage],
        ["activeIndicator"] = [r => r.Truck.ActiveIndicator],
        ["gpsEnabled"] = [r => r.Truck.GpsEnabled],
        ["assignedEmployeeName"] = [r => r.Assigned!.LastName, r => r.Assigned!.FirstName],
        ["lastUpdateDate"] = [r => r.Truck.LastUpdateDateTime],
    };

    /// <summary>
    /// A truck row (TruckDto): the assigned employee is the employee whose truck_id is the truck (legacy LEFT JOIN
    /// v_employee ON employee.truck_id = trucks.truck_id), the first by id when there are several.
    /// </summary>
    private static readonly Expression<Func<TruckRow, TruckDto>> TruckProjection = r => new TruckDto
    {
        TruckId = r.Truck.TruckId,
        AssignedTruckNumber = r.Truck.AssignedTruckNumber,
        Vin = r.Truck.Vin!.TrimEnd(),
        KeyNumber = r.Truck.KeyNumber!.TrimEnd(),
        Year = r.Truck.Year,
        Make = r.Truck.Make!.TrimEnd(),
        Model = r.Truck.Model!.TrimEnd(),
        CapNumber = r.Truck.CapNumber,
        LicensePlateNumber = r.Truck.LicensePlateNumber!.TrimEnd(),
        RegistrationNumber = r.Truck.RegistrationNumber!.TrimEnd(),
        RegistrationExpireDate = r.Truck.RegistrationExpireDate,
        Mileage = r.Truck.Mileage,
        Condition = r.Truck.Condition!.TrimEnd(),
        AcIndicator = r.Truck.AirConditioningIndicator.TrimEnd(),
        Comments = r.Truck.Comments!.TrimEnd(),
        ActiveIndicator = r.Truck.ActiveIndicator.TrimEnd(),
        WexCardNumber = r.Truck.WexcardNumber!.TrimEnd(),
        GpsEnabled = r.Truck.GpsEnabled,
        AssignedEmployeeId = r.Assigned == null ? null : r.Assigned.EmployeeId,
        AssignedEmployeeLastName = r.Assigned == null ? null : r.Assigned.LastName.TrimEnd(),
        AssignedEmployeeFirstName = r.Assigned == null ? null : r.Assigned.FirstName.TrimEnd(),
        AssignedEmployeeActiveIndicator = r.Assigned == null ? null : r.Assigned.ActiveInd.TrimEnd(),
        LastUpdateUserId = r.Truck.LastUpdateUserId,
        LastUpdateDate = r.Truck.LastUpdateDateTime,
        LastUpdateUserName = r.Truck.LastUpdateUserId.ToString()
            + (r.User == null ? string.Empty : " - " + r.User.LastName.TrimEnd() + ", " + r.User.FirstName.TrimEnd()),
        RowVersion = r.Truck.RowVersion,
    };

    /// <summary>
    /// An employee of the Assigned To, Driver and Approved By dropdowns. Legacy GetEmployeeDetails joined
    /// v_emp_emp_type (one row per type); here there is one row per employee, with its first type, and the truck the
    /// employee has.
    /// </summary>
    private static readonly Expression<Func<EmployeeRow, TruckEmployeeOption>> EmployeeProjection = r => new TruckEmployeeOption
    {
        EmployeeId = r.Employee.EmployeeId,
        LastName = r.Employee.LastName.TrimEnd(),
        FirstName = r.Employee.FirstName.TrimEnd(),
        EmployeeTypeCode = r.EmployeeTypeCode,
        State = r.Employee.State!.TrimEnd(),
        ActiveIndicator = r.Employee.ActiveInd.TrimEnd(),
        TruckId = r.Employee.TruckId,
        AssignedTruckNumber = r.Truck == null ? null : r.Truck.AssignedTruckNumber,
        Vin = r.Truck == null ? null : r.Truck.Vin!.TrimEnd(),
    };

    // ---- Trucks ----

    public async Task<PagedResult<TruckDto>> GetPageAsync(TruckSearch search, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(search);
        var employees = context.Set<Employee>();
        var trucks = context.Set<Truck>().AsQueryable();
        if (search.ActiveOnly)
        {
            trucks = trucks.Where(t => t.ActiveIndicator == "Y");
        }

        if (search.EmployeeId is { } employeeId)
        {
            trucks = trucks.Where(t => employees.Any(s => s.TruckId == t.TruckId && s.EmployeeId == employeeId));
        }

        if (search.EmployeeLastNamePrefix is { } lastName)
        {
            // Legacy GetEmployeeDetails lists active employees only.
            var lastNamePattern = Pattern(lastName);
            trucks = trucks.Where(t => employees.Any(
                s => s.TruckId == t.TruckId && s.ActiveInd == "Y" && EF.Functions.Like(s.LastName, lastNamePattern, "\\")));
        }

        if (search.TruckNumber is { } truckNumber)
        {
            // The legacy smallint parameter: the number is cut to 16 bits without an overflow check.
            var number = unchecked((short)truckNumber);
            trucks = trucks.Where(t => t.AssignedTruckNumber == number);
        }

        if (search.VinPrefix is { } vin)
        {
            var vinPattern = Pattern(vin);
            trucks = trucks.Where(t => EF.Functions.Like(t.Vin, vinPattern, "\\"));
        }

        var total = await trucks.CountAsync(ct);
        var items = await Sort(TruckRows(trucks), search)
            .Skip((search.Page - 1) * search.PageSize)
            .Take(search.PageSize)
            .Select(TruckProjection)
            .ToListAsync(ct);
        return new PagedResult<TruckDto>(items, search.Page, search.PageSize, total);
    }

    public Task<TruckDto?> FindAsync(int truckId, CancellationToken ct = default) =>
        TruckRows(context.Set<Truck>().Where(t => t.TruckId == truckId)).Select(TruckProjection).FirstOrDefaultAsync(ct);

    public Task<bool> TruckNumberExistsAsync(int truckNumber, CancellationToken ct = default)
    {
        var number = unchecked((short)truckNumber);
        return context.Set<Truck>().AnyAsync(t => t.AssignedTruckNumber == number, ct);
    }

    public async Task<IReadOnlyList<TruckEmployeeOption>> SearchEmployeesAsync(string? prefix, int take, CancellationToken ct = default)
    {
        var rows = EmployeeRows().Where(r => r.Employee.ActiveInd == "Y");
        if (prefix is not null)
        {
            var pattern = Pattern(prefix);
            rows = rows.Where(r => EF.Functions.Like(r.Employee.LastName, pattern, "\\")
                || EF.Functions.Like(r.Employee.FirstName, pattern, "\\")
                || EF.Functions.Like(r.Employee.EmployeeId.ToString(), pattern, "\\"));
        }

        return await rows
            .OrderBy(r => r.Employee.LastName)
            .ThenBy(r => r.Employee.FirstName)
            .ThenBy(r => r.Employee.EmployeeId)
            .Take(Math.Clamp(take, 1, MaxEmployeeRows))
            .Select(EmployeeProjection)
            .ToListAsync(ct);
    }

    public Task<TruckEmployeeOption?> FindEmployeeAsync(int employeeId, CancellationToken ct = default) =>
        EmployeeRows().Where(r => r.Employee.EmployeeId == employeeId).Select(EmployeeProjection).FirstOrDefaultAsync(ct);

    /// <summary>Legacy GetHistory: the truck_chg rows with "{id} - {Last}, {First}" names, in key order.</summary>
    public async Task<IReadOnlyList<TruckHistoryDto>> GetHistoryAsync(int truckId, CancellationToken ct = default)
    {
        var employees = context.Set<Employee>();
        return await (
            from c in context.Set<TruckChange>()
            join f in employees on c.FromEmployeeId equals f.EmployeeId into fromEmployees
            from f in fromEmployees.DefaultIfEmpty()
            join o in employees on c.ToEmployeeId equals o.EmployeeId into toEmployees
            from o in toEmployees.DefaultIfEmpty()
            join u in employees on c.LastUpdateUserId equals u.EmployeeId into users
            from u in users.DefaultIfEmpty()
            where c.TruckId == truckId
            orderby c.AssignDateTime
            select new TruckHistoryDto
            {
                TruckId = c.TruckId,
                AssignDate = c.AssignDateTime,
                FromEmployeeId = c.FromEmployeeId,
                FromEmployeeName = c.FromEmployeeId == null
                    ? null
                    : c.FromEmployeeId!.Value.ToString() + (f == null ? string.Empty : " - " + f.LastName.TrimEnd() + ", " + f.FirstName.TrimEnd()),
                ToEmployeeId = c.ToEmployeeId,
                ToEmployeeName = c.ToEmployeeId == null
                    ? null
                    : c.ToEmployeeId!.Value.ToString() + (o == null ? string.Empty : " - " + o.LastName.TrimEnd() + ", " + o.FirstName.TrimEnd()),
                LastUpdateUserId = c.LastUpdateUserId,
                LastUpdateUserName = c.LastUpdateUserId.ToString()
                    + (u == null ? string.Empty : " - " + u.LastName.TrimEnd() + ", " + u.FirstName.TrimEnd()),
                LastUpdateDate = c.LastUpdateDateTime,
            }).ToListAsync(ct);
    }

    // ---- Truck maintenance ----

    public async Task<IReadOnlyList<TruckMaintenanceDto>> GetMaintenanceAsync(int truckId, CancellationToken ct = default) =>
        await MaintenanceRows(m => m.TruckId == truckId).OrderByDescending(r => r.MaintenanceDate).ToListAsync(ct);

    public Task<TruckMaintenanceDto?> FindMaintenanceAsync(int truckId, DateTime maintenanceDate, CancellationToken ct = default) =>
        MaintenanceRows(m => m.TruckId == truckId && m.MaintenanceDateTime == maintenanceDate).FirstOrDefaultAsync(ct);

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

    /// <summary>Inserts a maintenance record and returns its maint_dt (usp_Trucks_SaveTruckMaint). Zero and empty values are stored as NULL.</summary>
    public Task<DateTime> InsertMaintenanceAsync(int truckId, TruckMaintenanceValues values, int userId, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(values);
        return Translate(async () =>
        {
            var now = await ServerTimeAsync(ct);
            var maintenanceDate = await MaintenanceTimeAsync(truckId, values.MaintenanceDate, now, ct);
            var record = new TruckMaintenance
            {
                MaintenanceDateTime = maintenanceDate,
                TruckId = truckId,
                MaintenanceAmount = values.MaintenanceAmount,
                Mileage = NullIfZero(values.Mileage),
                ServicedBy = NullIfEmpty(values.ServicedBy, 15),
                LastUpdateUserId = userId,
                LastUpdateDateTime = now,
                TruckPo = NullIfEmpty(values.PurchaseOrderNumber, 20),
                Comments = NullIfEmpty(values.Comments, 500),
                EmployeeId = NullIfZero(values.DriverEmployeeId),
                ApprovedBy = NullIfZero(values.ApprovedByEmployeeId),
            };
            context.Add(record);
            try
            {
                await context.SaveChangesAsync(ct);
            }
            finally
            {
                context.Entry(record).State = EntityState.Detached;
            }

            return maintenanceDate;
        });
    }

    /// <summary>
    /// Updates a maintenance record when its curr_timestamp still matches and returns its maint_dt. A record moved to
    /// another day gets the server time like a new one; on the same day it keeps its maint_dt.
    /// </summary>
    public Task<DateTime> UpdateMaintenanceAsync(
        int truckId, DateTime originalDate, TruckMaintenanceValues values, byte[] rowVersion, int userId, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(values);
        return Translate(async () =>
        {
            var now = await ServerTimeAsync(ct);
            var original = DatabaseDateTime(originalDate);
            var maintenanceDate = original.Date == DatabaseDateTime(values.MaintenanceDate).Date
                ? original
                : await MaintenanceTimeAsync(truckId, values.MaintenanceDate, now, ct);
            var mileage = NullIfZero(values.Mileage);
            var servicedBy = NullIfEmpty(values.ServicedBy, 15);
            var purchaseOrder = NullIfEmpty(values.PurchaseOrderNumber, 20);
            var comments = NullIfEmpty(values.Comments, 500);
            var driverId = NullIfZero(values.DriverEmployeeId);
            var approvedById = NullIfZero(values.ApprovedByEmployeeId);
            var updated = await context.Set<TruckMaintenance>()
                .Where(m => m.MaintenanceDateTime == original && m.TruckId == truckId && m.RowVersion == rowVersion)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(m => m.MaintenanceDateTime, maintenanceDate)
                        .SetProperty(m => m.MaintenanceAmount, values.MaintenanceAmount)
                        .SetProperty(m => m.Mileage, mileage)
                        .SetProperty(m => m.ServicedBy, servicedBy)
                        .SetProperty(m => m.LastUpdateUserId, userId)
                        .SetProperty(m => m.LastUpdateDateTime, now)
                        .SetProperty(m => m.EmployeeId, driverId)
                        .SetProperty(m => m.TruckPo, purchaseOrder)
                        .SetProperty(m => m.Comments, comments)
                        .SetProperty(m => m.ApprovedBy, approvedById),
                    ct);
            return updated > 0 ? maintenanceDate : throw new ConcurrencyConflictException(ConcurrencyMessage);
        });
    }

    /// <summary>Deletes a maintenance record when its curr_timestamp still matches.</summary>
    public Task DeleteMaintenanceAsync(int truckId, DateTime maintenanceDate, byte[] rowVersion, CancellationToken ct = default) =>
        Translate(async () =>
        {
            var deleted = await context.Set<TruckMaintenance>()
                .Where(m => m.MaintenanceDateTime == maintenanceDate && m.TruckId == truckId && m.RowVersion == rowVersion)
                .ExecuteDeleteAsync(ct);
            return deleted > 0 ? deleted : throw new ConcurrencyConflictException(ConcurrencyMessage);
        });

    /// <summary>The trucks with the employee each is assigned to and the employee who last updated it.</summary>
    private IQueryable<TruckRow> TruckRows(IQueryable<Truck> trucks)
    {
        var employees = context.Set<Employee>();
        return from t in trucks
               join u in employees on t.LastUpdateUserId equals u.EmployeeId into users
               from u in users.DefaultIfEmpty()
               select new TruckRow
               {
                   Truck = t,
                   Assigned = employees.Where(e => e.TruckId == t.TruckId).OrderBy(e => e.EmployeeId).FirstOrDefault(),
                   User = u,
               };
    }

    /// <summary>The employees with the truck each has and its first employee type.</summary>
    private IQueryable<EmployeeRow> EmployeeRows() =>
        from e in context.Set<Employee>()
        join k in context.Set<Truck>() on e.TruckId equals k.TruckId into assignedTrucks
        from k in assignedTrucks.DefaultIfEmpty()
        select new EmployeeRow
        {
            Employee = e,
            Truck = k,
            EmployeeTypeCode = context.Set<EmployeeEmployeeType>()
                .Where(x => x.EmployeeId == e.EmployeeId)
                .OrderBy(x => x.EmployeeTypeCode)
                .Select(x => x.EmployeeTypeCode.TrimEnd())
                .FirstOrDefault(),
        };

    /// <summary>
    /// Maintenance records (TruckMaintenanceDto). The driver and approver names follow legacy driver_name and
    /// approved_name: the name of an active employee, otherwise the id.
    /// </summary>
    private IQueryable<TruckMaintenanceDto> MaintenanceRows(Expression<Func<TruckMaintenance, bool>> filter)
    {
        var employees = context.Set<Employee>();
        return from m in context.Set<TruckMaintenance>().Where(filter)
               join d in employees.Where(e => e.ActiveInd == "Y") on m.EmployeeId equals d.EmployeeId into drivers
               from d in drivers.DefaultIfEmpty()
               join p in employees.Where(e => e.ActiveInd == "Y") on m.ApprovedBy equals p.EmployeeId into approvers
               from p in approvers.DefaultIfEmpty()
               join u in employees on m.LastUpdateUserId equals u.EmployeeId into users
               from u in users.DefaultIfEmpty()
               select new TruckMaintenanceDto
               {
                   TruckId = m.TruckId,
                   MaintenanceDate = m.MaintenanceDateTime,
                   Mileage = m.Mileage,
                   ServicedBy = m.ServicedBy!.TrimEnd(),
                   MaintenanceAmount = m.MaintenanceAmount,
                   PurchaseOrderNumber = m.TruckPo!.TrimEnd(),
                   Comments = m.Comments!.TrimEnd(),
                   DriverEmployeeId = m.EmployeeId,
                   DriverName = d != null
                       ? d.LastName.TrimEnd() + ", " + d.FirstName.TrimEnd()
                       : m.EmployeeId == null ? null : m.EmployeeId!.Value.ToString(),
                   ApprovedByEmployeeId = m.ApprovedBy,
                   ApprovedByName = p != null
                       ? p.LastName.TrimEnd() + ", " + p.FirstName.TrimEnd()
                       : m.ApprovedBy == null ? null : m.ApprovedBy!.Value.ToString(),
                   LastUpdateUserId = m.LastUpdateUserId,
                   LastUpdateDate = m.LastUpdateDateTime,
                   LastUpdateUserName = m.LastUpdateUserId.ToString()
                       + (u == null ? string.Empty : " - " + u.LastName.TrimEnd() + ", " + u.FirstName.TrimEnd()),
                   RowVersion = m.RowVersion,
               };
    }

    /// <summary>The database server's clock: usp_Trucks_SaveTruckMaint stamps maint_dt and last_update_dt with GETDATE().</summary>
    private Task<DateTime> ServerTimeAsync(CancellationToken ct) =>
        // Raw SQL: LINQ has no row source for a lone server value.
        context.Database.SqlQuery<DateTime>($"SELECT GETDATE() AS [Value]").SingleAsync(ct);

    /// <summary>
    /// The maint_dt of a saved record (usp_Trucks_SaveTruckMaint): the entered day with the server time, or 2 ms
    /// after the last record of that day (the next day's 00:00 included) when that one is later.
    /// </summary>
    private async Task<DateTime> MaintenanceTimeAsync(int truckId, DateTime enteredDate, DateTime now, CancellationToken ct)
    {
        var day = DatabaseDateTime(enteredDate).Date;
        var maintenanceDate = day + now.TimeOfDay;
        var dayEnd = day.AddHours(24);

        // Raw SQL only for the UPDLOCK, HOLDLOCK table hint of the legacy procedure, which LINQ cannot express.
        var last = await context.Set<TruckMaintenance>()
            .FromSql($"SELECT * FROM [dbo].[truck_maint] WITH (UPDLOCK, HOLDLOCK)")
            .Where(m => m.TruckId == truckId && m.MaintenanceDateTime >= day && m.MaintenanceDateTime <= dayEnd)
            .OrderByDescending(m => m.MaintenanceDateTime)
            .Select(m => (DateTime?)m.MaintenanceDateTime)
            .FirstOrDefaultAsync(ct);
        return last >= maintenanceDate ? DatabaseDateTime(last.Value.AddMilliseconds(2)) : maintenanceDate;
    }

    private static IOrderedQueryable<TruckRow> Sort(IQueryable<TruckRow> rows, TruckSearch search)
    {
        if (search.SortBy is not { } key || !SortColumns.TryGetValue(key, out var columns))
        {
            return rows.OrderBy(r => r.Truck.AssignedTruckNumber).ThenBy(r => r.Truck.TruckId);
        }

        var ordered = search.Descending ? rows.OrderByDescending(columns[0]) : rows.OrderBy(columns[0]);
        foreach (var column in columns.Skip(1))
        {
            ordered = search.Descending ? ordered.ThenByDescending(column) : ordered.ThenBy(column);
        }

        return columns == SortColumns["truckId"] ? ordered : ordered.ThenBy(r => r.Truck.TruckId);
    }

    /// <summary>The value as a datetime column holds it (rounded to 1/300 s), as the legacy datetime parameters sent it.</summary>
    private static DateTime DatabaseDateTime(DateTime value) => new SqlDateTime(value).Value;

    private static int? NullIfZero(int? value) => value is null or 0 ? null : value;

    /// <summary>
    /// Legacy NULLIF(@value, '') of a varchar parameter of the given length: the text cut to that length, NULL when it
    /// is empty or blank (varchar comparison ignores trailing spaces).
    /// </summary>
    private static string? NullIfEmpty(string? value, int length)
    {
        if (value is null)
        {
            return null;
        }

        var text = value.Length > length ? value[..length] : value;
        return text.TrimEnd(' ').Length == 0 ? null : text;
    }

    /// <summary>A LIKE prefix pattern, cut to the legacy varchar(70) parameter length.</summary>
    private static string Pattern(string value)
    {
        var pattern = EscapeLike(value) + "%";
        return pattern.Length > PatternLength ? pattern[..PatternLength] : pattern;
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
    /// as "{number}: {message}", so the number is also read from the start of the message. SaveChanges wraps the
    /// SqlException (and the client's parameter check) in a DbUpdateException.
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
        catch (DbUpdateException ex) when (ex.InnerException is SqlException sql && Is(sql, 2601, 2627))
        {
            throw new DuplicateKeyException("A row with the same key already exists.", sql);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException sql && Is(sql, 547))
        {
            throw new ReferenceConstraintException("A foreign key rejected the change.", sql);
        }
        catch (DbUpdateException ex) when (ex.InnerException is ArgumentException argument)
        {
            // An amount beyond decimal(8,2) fails the client's parameter check before any SQL runs, as with Dapper.
            ExceptionDispatchInfo.Throw(argument);
            throw;
        }
    }

    private static bool Is(SqlException exception, params int[] numbers) =>
        numbers.Contains(exception.Number)
        || numbers.Any(n => exception.Message.StartsWith(n.ToString(CultureInfo.InvariantCulture) + ":", StringComparison.Ordinal));

    /// <summary>A truck with its assigned employee and the employee who last updated it, before the list projection.</summary>
    private sealed class TruckRow
    {
        public Truck Truck { get; init; } = null!;

        public Employee? Assigned { get; init; }

        public Employee? User { get; init; }
    }

    /// <summary>An employee with the truck it has and its first employee type, before the dropdown projection.</summary>
    private sealed class EmployeeRow
    {
        public Employee Employee { get; init; } = null!;

        public Truck? Truck { get; init; }

        public string? EmployeeTypeCode { get; init; }
    }
}
