using System.Globalization;
using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using Acuative.InsideEdge.Application.Setup.Employees.Persistence;
using Acuative.InsideEdge.Application.Setup.Inventory.Contracts;
using Acuative.InsideEdge.Application.Setup.Scheduling.Contracts;
using Acuative.InsideEdge.Application.Setup.Shipping.Persistence;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Employees.Queries;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Inventory.Queries;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Labor.Queries;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Scheduling.Queries;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Shipping.Queries;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>
/// The writes of the setup query classes against a local copy of the legacy database, compared with the outcomes and the
/// rows the same writes produced before a change (see <see cref="ResultSnapshot"/>). Every scenario runs in the test's
/// transaction, which is rolled back, so nothing is kept. Values that change from run to run are recorded in a stable
/// form: GETDATE() stamps as "recent", row versions as "rowversion", identity values as whether they are the newest.
/// </summary>
[Collection(LocalDatabaseCollection.Name)]
public sealed class WriteParityDatabaseTests
{
    private const int UserId = 4;
    private static readonly byte[] StaleVersion = [0, 0, 0, 0, 0, 0, 0, 1];

    private static CcShipMethodQueries CcShipMethods(LocalDatabase db) => new(db.Dapper, db.Context);

    private static EmployeeSalesQuotaQueries SalesQuotas(LocalDatabase db) => new(db.Dapper, db.Context);

    private static LaborRateQueries LaborRates(LocalDatabase db) => new(db.Dapper, db.Context);

    private static ShiftTemplateQueries ShiftTemplates(LocalDatabase db) => new(db.Context);

    private static TruckQueries Trucks(LocalDatabase db) => new(db.Dapper, db.Context);

    [LocalDatabaseFact]
    public async Task Ship_method_markup_writes_keep_their_recorded_outcomes()
    {
        await using var db = await LocalDatabase.OpenAsync();
        var queries = CcShipMethods(db);
        var snapshot = new ResultSnapshot("CcShipMethodWrites");

        var (clientId, contractCd) = (await db.QueryAsync<(int, string)>(
            "SELECT TOP (1) [client_id], RTRIM([contract_cd]) FROM [dbo].[client_contract] ORDER BY [client_id], [contract_cd];")).Single();
        var shipCodes = await db.QueryAsync<string>("SELECT TOP (2) RTRIM([ship_cd]) FROM [dbo].[ship_method] ORDER BY [ship_cd];");
        var withContract = new CcShipMethodKey(clientId, contractCd, shipCodes[0]);
        var everyContract = new CcShipMethodKey(clientId, string.Empty, shipCodes[1]);
        var at = new DateTime(2026, 3, 4, 5, 6, 7, 890);
        const string Rows =
            "SELECT [client_id], [contract_cd], [ship_cd], [markup_pct], [last_update_userid], [last_update_dt] FROM [dbo].[cc_ship_method] " +
            "WHERE [client_id] = @clientId ORDER BY [ship_cd], [contract_cd], [markup_pct];";

        await snapshot.AddOutcomeAsync("insert with a contract", () => queries.InsertAsync(withContract, 12.5m, UserId, at));
        await snapshot.AddOutcomeAsync("insert for every contract", () => queries.InsertAsync(everyContract, 0m, UserId, at));
        snapshot.Add("rows after the inserts", await db.ReadRowsAsync(Rows, new { clientId }));
        snapshot.Add("exists with a contract", await queries.ExistsAsync(withContract));
        snapshot.Add("exists for every contract", await queries.ExistsAsync(everyContract));
        snapshot.Add("exists for every contract under the contract's code", await queries.ExistsAsync(everyContract with { ContractCd = contractCd }));

        var version = await VersionAsync(db, "SELECT [curr_timestamp] FROM [dbo].[cc_ship_method] WHERE [client_id] = @clientId AND [contract_cd] IS NULL;", new { clientId });
        await snapshot.AddOutcomeAsync("update for every contract", () => queries.UpdateMarkupAsync(everyContract, 7.25m, version, UserId, at.AddDays(1)));
        await snapshot.AddOutcomeAsync("update with a stale version", () => queries.UpdateMarkupAsync(withContract, 9m, StaleVersion, UserId, at.AddDays(1)));
        await snapshot.AddOutcomeAsync("insert the same key again", () => queries.InsertAsync(withContract, 1m, UserId, at));
        snapshot.Add("rows after the updates", await db.ReadRowsAsync(Rows, new { clientId }));

        snapshot.Verify();
    }

    [LocalDatabaseFact]
    public async Task Employee_sales_quota_writes_keep_their_recorded_outcomes()
    {
        await using var db = await LocalDatabase.OpenAsync();
        var queries = SalesQuotas(db);
        var snapshot = new ResultSnapshot("EmployeeSalesQuotaWrites");

        var employeeId = (await db.QueryAsync<int>(
            "SELECT TOP (1) s.[emp_id] FROM [dbo].[emp_quota_setup] s " +
            "WHERE EXISTS (SELECT 1 FROM [dbo].[emp_quota_percentages] p WHERE p.[emp_id] = s.[emp_id]) ORDER BY s.[emp_id];")).Single();
        const string Employee = "SELECT [comm_payable_ind], [last_update_userid], [last_update_dt] FROM [dbo].[employee] WHERE [emp_id] = @employeeId;";
        const string Quotas =
            "SELECT [effective_dt], [quota_amt], [service_old_client_mult], [maint_new_client_mult], [last_update_userid], [last_update_dt] " +
            "FROM [dbo].[emp_quota_setup] WHERE [emp_id] = @employeeId ORDER BY [effective_dt];";
        const string Percentages =
            "SELECT [min_pct_value], [max_pct_value], [dollar_per_percentage_point], [effective_dt], [last_update_userid], [last_update_dt] " +
            "FROM [dbo].[emp_quota_percentages] WHERE [emp_id] = @employeeId ORDER BY [min_pct_value], [max_pct_value], [dollar_per_percentage_point];";

        var employeeVersion = await VersionAsync(db, "SELECT [curr_timestamp] FROM [dbo].[employee] WHERE [emp_id] = @employeeId;", new { employeeId });
        var current = (await db.QueryAsync<string>("SELECT RTRIM([comm_payable_ind]) FROM [dbo].[employee] WHERE [emp_id] = @employeeId;", new { employeeId })).Single();
        var flipped = current == "Y" ? "N" : "Y";
        await snapshot.AddOutcomeAsync("commission payable", () => queries.UpdateCommissionPayableAsync(employeeId, flipped, employeeVersion, UserId));
        await snapshot.AddOutcomeAsync("commission payable with a stale version", () => queries.UpdateCommissionPayableAsync(employeeId, current, StaleVersion, UserId));
        snapshot.Add("employee", await db.ReadRowsAsync(Employee, new { employeeId }));

        var effective = new DateTime(2031, 1, 1);
        var effectiveWithTime = new DateTime(2031, 2, 1, 10, 30, 45);
        await snapshot.AddOutcomeAsync("quota insert", () => queries.InsertQuotaAsync(employeeId, effective, 125000.5m, UserId));
        await snapshot.AddOutcomeAsync("quota insert with a time", () => queries.InsertQuotaAsync(employeeId, effectiveWithTime, 99.99m, UserId));
        await snapshot.AddOutcomeAsync("quota insert again", () => queries.InsertQuotaAsync(employeeId, effective, 1m, UserId));
        snapshot.Add("quotas after the inserts", await db.ReadRowsAsync(Quotas, new { employeeId }));

        var quotaVersion = await VersionAsync(
            db, "SELECT [curr_timestamp] FROM [dbo].[emp_quota_setup] WHERE [emp_id] = @employeeId AND [effective_dt] = @effective;", new { employeeId, effective });
        await snapshot.AddOutcomeAsync("quota delete with a stale version", () => queries.DeleteQuotaAsync(employeeId, effective, StaleVersion));
        await snapshot.AddOutcomeAsync("quota delete", () => queries.DeleteQuotaAsync(employeeId, effective, quotaVersion));
        await snapshot.AddOutcomeAsync("quota delete again", () => queries.DeleteQuotaAsync(employeeId, effective, quotaVersion));
        snapshot.Add("quotas after the deletes", await db.ReadRowsAsync(Quotas, new { employeeId }));

        var values = new SalesQuotaPercentageValues(900m, 949.99m, 25m, effective);
        var key = new QuotaPercentageKey(900m, 949.99m, 25m);
        await snapshot.AddOutcomeAsync("percentage insert", () => queries.InsertPercentageAsync(employeeId, values, UserId));
        await snapshot.AddOutcomeAsync("percentage insert with a time", () => queries.InsertPercentageAsync(employeeId, values with { MinimumPercentage = 950m, EffectiveDate = effectiveWithTime }, UserId));
        await snapshot.AddOutcomeAsync("percentage insert again", () => queries.InsertPercentageAsync(employeeId, values, UserId));
        snapshot.Add("percentages after the inserts", await db.ReadRowsAsync(Percentages, new { employeeId }));

        var percentageVersion = await VersionAsync(
            db, "SELECT [curr_timestamp] FROM [dbo].[emp_quota_percentages] WHERE [emp_id] = @employeeId AND [min_pct_value] = 900;", new { employeeId });
        await snapshot.AddOutcomeAsync("percentage delete with a stale version", () => queries.DeletePercentageAsync(employeeId, key, StaleVersion));
        await snapshot.AddOutcomeAsync("percentage delete", () => queries.DeletePercentageAsync(employeeId, key, percentageVersion));
        snapshot.Add("percentages after the deletes", await db.ReadRowsAsync(Percentages, new { employeeId }));

        snapshot.Verify();
    }

    [LocalDatabaseFact]
    public async Task Labor_rate_writes_keep_their_recorded_outcomes()
    {
        await using var db = await LocalDatabase.OpenAsync();
        var queries = LaborRates(db);
        var snapshot = new ResultSnapshot("LaborRateWrites");

        var (clientId, contractCd) = (await db.QueryAsync<(int, string)>(
            "SELECT TOP (1) cc.[client_id], RTRIM(cc.[contract_cd]) FROM [dbo].[client_contract] cc " +
            "WHERE EXISTS (SELECT 1 FROM [dbo].[cc_labor_rates] r WHERE r.[client_id] = cc.[client_id] AND r.[contract_cd] = cc.[contract_cd]) " +
            "ORDER BY cc.[client_id], cc.[contract_cd];")).Single();
        var (emptyClientId, emptyContractCd) = (await db.QueryAsync<(int, string)>(
            "SELECT TOP (1) cc.[client_id], RTRIM(cc.[contract_cd]) FROM [dbo].[client_contract] cc " +
            "WHERE NOT EXISTS (SELECT 1 FROM [dbo].[cc_labor_rates] r WHERE r.[client_id] = cc.[client_id] AND r.[contract_cd] = cc.[contract_cd]) " +
            "ORDER BY cc.[client_id], cc.[contract_cd];")).Single();
        const string Rates =
            "SELECT [day_id], [hour_id], [straight_time_rate], [minimum_billing_hours], [last_update_userid], [last_update_dt] FROM [dbo].[cc_labor_rates] " +
            "WHERE [client_id] = @clientId AND [contract_cd] = @contractCd ORDER BY [hour_id], [day_id];";
        var cell = (await db.QueryAsync<(byte Day, byte Hour, byte[] Version)>(
            "SELECT TOP (1) [day_id], [hour_id], [curr_timestamp] FROM [dbo].[cc_labor_rates] WHERE [client_id] = @clientId AND [contract_cd] = @contractCd " +
            "ORDER BY [hour_id], [day_id];", new { clientId, contractCd })).Single();

        await snapshot.AddOutcomeAsync("save a cell", () => queries.SaveRatesAsync(clientId, contractCd, [new(cell.Day, cell.Hour, 95.5m, 2m, cell.Version)], UserId));
        await snapshot.AddOutcomeAsync("save it again with its old version", () => queries.SaveRatesAsync(clientId, contractCd, [new(cell.Day, cell.Hour, 96m, 2m, cell.Version)], UserId));
        await snapshot.AddOutcomeAsync("save it without a version", () => queries.SaveRatesAsync(clientId, contractCd, [new(cell.Day, cell.Hour, 97m, 2m, null)], UserId));
        await snapshot.AddOutcomeAsync("save no cells", () => queries.SaveRatesAsync(clientId, contractCd, [], UserId));
        await snapshot.AddOutcomeAsync(
            "save new cells",
            () => queries.SaveRatesAsync(emptyClientId, emptyContractCd, [new(1, 8, 95.5m, 2m, null), new(7, 23, 140m, 4.25m, null), new(2, 9, 0m, 0m, null)], UserId));
        snapshot.Add("rates", await db.ReadRowsAsync(Rates, new { clientId, contractCd }));
        snapshot.Add("new rates", await db.ReadRowsAsync(Rates, new { clientId = emptyClientId, contractCd = emptyContractCd }));

        await snapshot.AddOutcomeAsync("copy from a contract without rates", () => queries.CopyRatesAsync(emptyClientId, emptyContractCd, -1, "NONE", UserId));
        snapshot.Add("rates after the empty copy", await db.ReadRowsAsync(Rates, new { clientId = emptyClientId, contractCd = emptyContractCd }));
        await snapshot.AddOutcomeAsync("copy", () => queries.CopyRatesAsync(emptyClientId, emptyContractCd, clientId, contractCd, UserId));
        snapshot.Add("copied rates", await db.ReadRowsAsync(Rates, new { clientId = emptyClientId, contractCd = emptyContractCd }));

        snapshot.Verify();
    }

    [LocalDatabaseFact]
    public async Task Shift_template_writes_keep_their_recorded_outcomes()
    {
        await using var db = await LocalDatabase.OpenAsync();
        var queries = ShiftTemplates(db);
        var snapshot = new ResultSnapshot("ShiftTemplateWrites");

        var withParameter = (await db.QueryAsync<int>(
            "SELECT TOP (1) p.[emp_id] FROM [dbo].[emp_shift_param] p WHERE EXISTS (SELECT 1 FROM [dbo].[emp_shift_template] t WHERE t.[emp_id] = p.[emp_id]) ORDER BY p.[emp_id];")).Single();
        var withoutParameter = (await db.QueryAsync<int>(
            "SELECT TOP (1) e.[emp_id] FROM [dbo].[employee] e WHERE NOT EXISTS (SELECT 1 FROM [dbo].[emp_shift_param] p WHERE p.[emp_id] = e.[emp_id]) ORDER BY e.[emp_id];")).Single();
        var parameter = new ShiftParameterValues(1.5m, 2m, 3.25m, 0.5m, "08:00", "17:00", 0.25m, 1m, 0.62m, 45m, 67.5m);
        var zeros = new ShiftParameterValues(0m, 0m, 0m, 0m, "07:00", "15:00", 0m, 0m, 0m, 0m, 0m);
        var template = new ShiftTemplateValues(
            new DateTime(2030, 5, 4, 13, 14, 15), new DateTime(2030, 12, 31), "WKLY", "07:30", "16:30", 2m, 1.5m, 3m, 0.25m, 0.62m, 45m, 67.5m, 0.5m, 1m);
        const string Parameters =
            "SELECT [travel_to_hrs], [travel_from_hrs], [travel_max_hrs], [start_time], [end_time], [snap_time_hrs], [cost_km], [cost_hrs], [cost_ot], " +
            "[alt_travel_to_hrs], [ot_hrs], [last_update_userid], [last_update_dt] FROM [dbo].[emp_shift_param] WHERE [emp_id] = @employeeId;";
        const string Template =
            "SELECT [emp_id], [sched_start_dt], [sched_end_dt], [recurrence], [start_time], [end_time], [travel_to_hrs], [travel_from_hrs], [travel_max_hrs], " +
            "[snap_time_hrs], [cost_km], [cost_hrs], [cost_ot], [alt_travel_to_hrs], [ot_hrs], [last_update_userid], [last_update_dt] " +
            "FROM [dbo].[emp_shift_template] WHERE [emp_shift_id] = @templateId;";
        const string Employee = "SELECT [emp_360_valid_ind], [last_update_userid], [last_update_dt] FROM [dbo].[employee] WHERE [emp_id] = @employeeId;";

        await snapshot.AddOutcomeAsync("parameter insert", () => queries.InsertParameterAsync(withoutParameter, zeros, UserId));
        await snapshot.AddOutcomeAsync("parameter insert again", () => queries.InsertParameterAsync(withoutParameter, parameter, UserId));
        snapshot.Add("inserted parameter", await db.ReadRowsAsync(Parameters, new { employeeId = withoutParameter }));

        var parameterVersion = await VersionAsync(db, "SELECT [curr_timestamp] FROM [dbo].[emp_shift_param] WHERE [emp_id] = @employeeId;", new { employeeId = withParameter });
        await snapshot.AddOutcomeAsync("parameter update with a stale version", () => queries.UpdateParameterAsync(withParameter, parameter, StaleVersion, UserId));
        await snapshot.AddOutcomeAsync("parameter update", () => queries.UpdateParameterAsync(withParameter, parameter, parameterVersion, UserId));
        snapshot.Add("updated parameter", await db.ReadRowsAsync(Parameters, new { employeeId = withParameter }));

        var indicator = (await db.QueryAsync<string>("SELECT [emp_360_valid_ind] FROM [dbo].[employee] WHERE [emp_id] = @employeeId;", new { employeeId = withParameter })).Single();
        await snapshot.AddOutcomeAsync("360 valid indicator unchanged", () => queries.SetArsValidIndicatorAsync(withParameter, indicator, UserId));
        snapshot.Add("employee after the unchanged indicator", await db.ReadRowsAsync(Employee, new { employeeId = withParameter }));
        await snapshot.AddOutcomeAsync("360 valid indicator changed", () => queries.SetArsValidIndicatorAsync(withParameter, indicator == "Y" ? "N" : "Y", UserId));
        snapshot.Add("employee after the changed indicator", await db.ReadRowsAsync(Employee, new { employeeId = withParameter }));

        var templateId = 0;
        await snapshot.AddOutcomeAsync("template insert", async () =>
        {
            templateId = await queries.InsertTemplateAsync(withParameter, template, UserId);
            var newest = (await db.QueryAsync<int>("SELECT MAX([emp_shift_id]) FROM [dbo].[emp_shift_template] WHERE [emp_id] = @employeeId;", new { employeeId = withParameter })).Single();
            return templateId == newest ? "the newest template" : "another template";
        });
        snapshot.Add("inserted template", await db.ReadRowsAsync(Template, new { templateId }));

        var templateVersion = await VersionAsync(db, "SELECT [curr_timestamp] FROM [dbo].[emp_shift_template] WHERE [emp_shift_id] = @templateId;", new { templateId });
        var changed = template with { Recurrence = "DAILY", EndDate = new DateTime(2031, 6, 30, 8, 9, 10), CostPerKm = 0m };
        await snapshot.AddOutcomeAsync("template update with a stale version", () => queries.UpdateTemplateAsync(withParameter, templateId, changed, StaleVersion, UserId));
        await snapshot.AddOutcomeAsync("template update", () => queries.UpdateTemplateAsync(withParameter, templateId, changed, templateVersion, UserId));
        await snapshot.AddOutcomeAsync("template update for another employee", () => queries.UpdateTemplateAsync(withoutParameter, templateId, changed, templateVersion, UserId));
        snapshot.Add("updated template", await db.ReadRowsAsync(Template, new { templateId }));

        templateVersion = await VersionAsync(db, "SELECT [curr_timestamp] FROM [dbo].[emp_shift_template] WHERE [emp_shift_id] = @templateId;", new { templateId });
        await snapshot.AddOutcomeAsync("template end with a stale version", () => queries.EndTemplateAsync(withParameter, templateId, new DateTime(2030, 6, 30, 10, 0, 0), StaleVersion, UserId));
        await snapshot.AddOutcomeAsync("template end", () => queries.EndTemplateAsync(withParameter, templateId, new DateTime(2030, 6, 30, 10, 0, 0), templateVersion, UserId));
        snapshot.Add("ended template", await db.ReadRowsAsync(Template, new { templateId }));

        snapshot.Verify();
    }

    [LocalDatabaseFact]
    public async Task Truck_maintenance_writes_keep_their_recorded_outcomes()
    {
        await using var db = await LocalDatabase.OpenAsync();
        var queries = Trucks(db);
        var snapshot = new ResultSnapshot("TruckMaintenanceWrites");

        var truckId = (await db.QueryAsync<int>(
            "SELECT TOP (1) t.[truck_id] FROM [dbo].[trucks] t WHERE NOT EXISTS (SELECT 1 FROM [dbo].[truck_maint] m WHERE m.[truck_id] = t.[truck_id] AND m.[maint_dt] >= '20300101') " +
            "ORDER BY t.[truck_id];")).Single();
        var driverId = (await db.QueryAsync<int>("SELECT TOP (1) [emp_id] FROM [dbo].[employee] WHERE [active_ind] = 'Y' ORDER BY [emp_id];")).Single();
        const string Rows =
            "SELECT CONVERT(date, [maint_dt]) AS [maint_day], " +
            "CASE WHEN ABS(DATEDIFF(second, CAST([maint_dt] AS time), CAST(GETDATE() AS time))) < 900 THEN 'the current time' ELSE CONVERT(varchar(12), CAST([maint_dt] AS time), 114) END AS [maint_time], " +
            "[maint_amt], [mileage], [serviced_by], [comments], [approved_by], [truck_po], [emp_id], [last_update_userid], [last_update_dt] " +
            "FROM [dbo].[truck_maint] WHERE [truck_id] = @truckId AND [maint_dt] >= '20300101' ORDER BY [maint_dt];";

        var full = new TruckMaintenanceValues(new DateTime(2030, 3, 4), 45300, "JIFFY LUBE", 89.95m, "PO-1", "Oil change", driverId, driverId);
        var sparse = new TruckMaintenanceValues(new DateTime(2030, 7, 8, 9, 10, 11), 0, "  ", 0m, string.Empty, string.Empty, 0, null);
        DateTime first = default, late = default;
        await snapshot.AddOutcomeAsync("insert", async () => Describe(first = await queries.InsertMaintenanceAsync(truckId, full, UserId)));
        await snapshot.AddOutcomeAsync("insert with zero and empty values", async () => Describe(await queries.InsertMaintenanceAsync(truckId, sparse, UserId)));

        await db.ExecuteAsync(
            "INSERT INTO [dbo].[truck_maint] ([maint_dt], [truck_id], [maint_amt], [last_update_userid], [last_update_dt]) VALUES (@at, @truckId, 1, 1, '20200101');",
            new { at = new DateTime(2030, 5, 6, 23, 59, 59), truckId });
        await snapshot.AddOutcomeAsync(
            "insert on a day with a later record",
            async () => Describe(late = await queries.InsertMaintenanceAsync(truckId, full with { MaintenanceDate = new DateTime(2030, 5, 6) }, UserId)));
        await snapshot.AddOutcomeAsync(
            "insert again on that day",
            async () => Describe(await queries.InsertMaintenanceAsync(truckId, full with { MaintenanceDate = new DateTime(2030, 5, 6), Comments = "Second" }, UserId)));
        snapshot.Add("rows after the inserts", await db.ReadRowsAsync(Rows, new { truckId }));

        var version = await VersionAsync(db, "SELECT [curr_timestamp] FROM [dbo].[truck_maint] WHERE [truck_id] = @truckId AND [maint_dt] = @first;", new { truckId, first });
        await snapshot.AddOutcomeAsync("update with a stale version", async () => Describe(await queries.UpdateMaintenanceAsync(truckId, first, full, StaleVersion, UserId)));
        await snapshot.AddOutcomeAsync(
            "update on the same day",
            async () => Describe(await queries.UpdateMaintenanceAsync(truckId, first, full with { MaintenanceDate = first.AddHours(1), Mileage = 46000, ServicedBy = null }, version, UserId)));
        version = await VersionAsync(db, "SELECT [curr_timestamp] FROM [dbo].[truck_maint] WHERE [truck_id] = @truckId AND [maint_dt] = @first;", new { truckId, first });
        await snapshot.AddOutcomeAsync(
            "update to another day",
            async () => Describe(first = await queries.UpdateMaintenanceAsync(truckId, first, full with { MaintenanceDate = new DateTime(2030, 9, 10), DriverEmployeeId = 0 }, version, UserId)));
        var lateVersion = await VersionAsync(db, "SELECT [curr_timestamp] FROM [dbo].[truck_maint] WHERE [truck_id] = @truckId AND [maint_dt] = @late;", new { truckId, late });
        await snapshot.AddOutcomeAsync(
            "update to the day with a later record",
            async () => Describe(await queries.UpdateMaintenanceAsync(truckId, late, full with { MaintenanceDate = new DateTime(2030, 5, 6, 1, 2, 3) }, lateVersion, UserId)));
        snapshot.Add("rows after the updates", await db.ReadRowsAsync(Rows, new { truckId }));

        version = await VersionAsync(db, "SELECT [curr_timestamp] FROM [dbo].[truck_maint] WHERE [truck_id] = @truckId AND [maint_dt] = @first;", new { truckId, first });
        await snapshot.AddOutcomeAsync("delete with a stale version", () => queries.DeleteMaintenanceAsync(truckId, first, StaleVersion));
        await snapshot.AddOutcomeAsync("delete", () => queries.DeleteMaintenanceAsync(truckId, first, version));
        await snapshot.AddOutcomeAsync("delete again", () => queries.DeleteMaintenanceAsync(truckId, first, version));
        snapshot.Add("rows after the deletes", await db.ReadRowsAsync(Rows, new { truckId }));

        snapshot.Verify();
    }

    private static async Task<byte[]> VersionAsync(LocalDatabase db, string sql, object parameters) =>
        (await db.QueryAsync<byte[]>(sql, parameters)).First();

    /// <summary>A maintenance date: its day and its time, or "the current time" for the server time of a save.</summary>
    private static string Describe(DateTime value) =>
        Math.Abs((value.TimeOfDay - DateTime.Now.TimeOfDay).TotalMinutes) < 15
            ? value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + " at the current time"
            : value.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture);
}
