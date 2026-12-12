using System.Globalization;
using Acuative.InsideEdge.Application.Setup.Inventory.Contracts;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Inventory.Queries;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>
/// The maintenance writes of the Trucks screen (insert, update, delete of dbo.truck_maint) against a local copy of the
/// legacy database: the outcome of each call and the rows read back, compared with what the code before a change did.
/// Each scenario runs in its own transaction, always rolled back. A maint_dt that carries the server time is recorded
/// as "{day} at server time"; other dates are recorded exactly. The procedure writes (usp_Trucks_Save,
/// usp_Trucks_AssignedTo) are not covered: they stay procedure calls.
/// </summary>
[Collection(LocalDatabaseCollection.Name)]
public sealed class TruckQueriesWriteDatabaseTests
{
    private const string MaintenanceColumns =
        "[maint_dt], [truck_id], [maint_amt], [mileage], [serviced_by], [comments], [approved_by], [truck_po], [emp_id], " +
        "[last_update_userid], [last_update_dt], [curr_timestamp]";

    [LocalDatabaseFact]
    public async Task Maintenance_writes_return_and_store_the_recorded_values()
    {
        var snapshot = new ResultSnapshot("TruckQueriesWrites");
        Inputs inputs;
        await using (var lookup = await LocalDatabase.OpenAsync())
        {
            inputs = await Inputs.ReadAsync(lookup);
        }

        var truck = inputs.Truck;
        var emptyDay = inputs.EmptyDay;

        // ---- insert ----
        await Scenario(snapshot, "insert: every value", async (db, queries, record) =>
        {
            await record.Add("call", () => Describe(queries.InsertMaintenanceAsync(truck, Values(emptyDay.AddHours(15)), inputs.UserId)));
            await record.Add("rows", () => ReadDayAsync(db, truck, emptyDay));
        });

        await Scenario(snapshot, "insert: zero and empty values", async (db, queries, record) =>
        {
            var values = new TruckMaintenanceValues(emptyDay, 0, string.Empty, 0m, string.Empty, string.Empty, 0, 0);
            await record.Add("call", () => Describe(queries.InsertMaintenanceAsync(truck, values, inputs.UserId)));
            await record.Add("rows", () => ReadDayAsync(db, truck, emptyDay));
        });

        await Scenario(snapshot, "insert: null values", async (db, queries, record) =>
        {
            var values = new TruckMaintenanceValues(emptyDay, null, null, 1.5m, null, null, null, null);
            await record.Add("call", () => Describe(queries.InsertMaintenanceAsync(truck, values, inputs.UserId)));
            await record.Add("rows", () => ReadDayAsync(db, truck, emptyDay));
        });

        await Scenario(snapshot, "insert: blank and padded text", async (db, queries, record) =>
        {
            var values = Values(emptyDay) with { ServicedBy = "  ", PurchaseOrderNumber = " PO 1 ", Comments = "  comment  " };
            await record.Add("call", () => Describe(queries.InsertMaintenanceAsync(truck, values, inputs.UserId)));
            await record.Add("rows", () => ReadDayAsync(db, truck, emptyDay));
        });

        await Scenario(snapshot, "insert: maximum lengths", async (db, queries, record) =>
        {
            var values = Values(emptyDay) with
            {
                ServicedBy = new string('S', 15), PurchaseOrderNumber = new string('P', 20), Comments = new string('C', 500), MaintenanceAmount = 999999.99m,
            };
            await record.Add("call", () => Describe(queries.InsertMaintenanceAsync(truck, values, inputs.UserId)));
            await record.Add("rows", () => ReadDayAsync(db, truck, emptyDay));
        });

        await Scenario(snapshot, "insert: over maximum lengths", async (db, queries, record) =>
        {
            var values = Values(emptyDay) with
            {
                ServicedBy = new string('S', 16), PurchaseOrderNumber = new string('P', 21), Comments = new string('C', 501),
            };
            await record.Add("call", () => Describe(queries.InsertMaintenanceAsync(truck, values, inputs.UserId)));
            await record.Add("rows", () => ReadDayAsync(db, truck, emptyDay));
        });

        await Scenario(snapshot, "insert: amount with three decimals", async (db, queries, record) =>
        {
            await record.Add("call", () => Describe(queries.InsertMaintenanceAsync(truck, Values(emptyDay) with { MaintenanceAmount = 12.345m }, inputs.UserId)));
            await record.Add("rows", () => ReadDayAsync(db, truck, emptyDay));
        });

        await Scenario(snapshot, "insert: amount too large", async (db, queries, record) =>
        {
            await record.Add("call", () => Describe(queries.InsertMaintenanceAsync(truck, Values(emptyDay) with { MaintenanceAmount = 1000000m }, inputs.UserId)));
            await record.Add("rows", () => ReadDayAsync(db, truck, emptyDay));
        });

        await Scenario(snapshot, "insert: day of an existing record", async (db, queries, record) =>
        {
            await record.Add("call", () => Describe(queries.InsertMaintenanceAsync(truck, Values(inputs.LoneRecordDay), inputs.UserId)));
            await record.Add("rows", () => ReadDayAsync(db, truck, inputs.LoneRecordDay));
        });

        await Scenario(snapshot, "insert: day before a midnight record", async (db, queries, record) =>
        {
            var dayBefore = inputs.LoneRecordDay.AddDays(-1);
            await record.Add("call", () => Describe(queries.InsertMaintenanceAsync(truck, Values(dayBefore), inputs.UserId)));
            await record.Add("rows", () => ReadDayAsync(db, truck, dayBefore, days: 2));
        });

        await Scenario(snapshot, "insert: day of a later record", async (db, queries, record) =>
        {
            await InsertRowAsync(db, truck, emptyDay.AddHours(23).AddMinutes(59), inputs.UserId);
            await record.Add("first", () => Describe(queries.InsertMaintenanceAsync(truck, Values(emptyDay), inputs.UserId)));
            await record.Add("second", () => Describe(queries.InsertMaintenanceAsync(truck, Values(emptyDay) with { Mileage = 2 }, inputs.UserId)));
            await record.Add("rows", () => ReadDayAsync(db, truck, emptyDay, days: 2));
        });

        await Scenario(snapshot, "insert: day of a record at the last tick", async (db, queries, record) =>
        {
            await InsertRowAsync(db, truck, emptyDay.AddDays(1).AddMilliseconds(-3), inputs.UserId);
            await record.Add("call", () => Describe(queries.InsertMaintenanceAsync(truck, Values(emptyDay), inputs.UserId)));
            await record.Add("rows", () => ReadDayAsync(db, truck, emptyDay, days: 2));
        });

        await Scenario(snapshot, "insert: other truck same day", async (db, queries, record) =>
        {
            await record.Add("call", () => Describe(queries.InsertMaintenanceAsync(inputs.OtherTruck, Values(emptyDay), inputs.UserId)));
            await record.Add("rows", () => ReadDayAsync(db, inputs.OtherTruck, emptyDay));
            await record.Add("first truck rows", () => ReadDayAsync(db, truck, emptyDay));
        });

        await Scenario(snapshot, "insert: unknown truck", async (db, queries, record) =>
        {
            await record.Add("call", () => Describe(queries.InsertMaintenanceAsync(inputs.UnknownTruck, Values(emptyDay), inputs.UserId)));
            await record.Add("rows", () => ReadDayAsync(db, inputs.UnknownTruck, emptyDay));
        });

        await Scenario(snapshot, "insert: unknown driver", async (db, queries, record) =>
        {
            await record.Add("call", () => Describe(queries.InsertMaintenanceAsync(truck, Values(emptyDay) with { DriverEmployeeId = inputs.UnknownEmployee }, inputs.UserId)));
            await record.Add("rows", () => ReadDayAsync(db, truck, emptyDay));
        });

        await Scenario(snapshot, "insert: unknown approver", async (db, queries, record) =>
        {
            await record.Add("call", () => Describe(queries.InsertMaintenanceAsync(truck, Values(emptyDay) with { ApprovedByEmployeeId = inputs.UnknownEmployee }, inputs.UserId)));
            await record.Add("rows", () => ReadDayAsync(db, truck, emptyDay));
        });

        await Scenario(snapshot, "insert: inactive driver and approver, unknown user", async (db, queries, record) =>
        {
            var values = Values(emptyDay) with { DriverEmployeeId = inputs.InactiveEmployee, ApprovedByEmployeeId = inputs.InactiveEmployee };
            await record.Add("call", () => Describe(queries.InsertMaintenanceAsync(truck, values, inputs.UnknownEmployee)));
            await record.Add("rows", () => ReadDayAsync(db, truck, emptyDay));
        });

        // ---- update ----
        var (recordDay, recordDate) = (inputs.LoneRecordDay, inputs.LoneRecordDate);

        await Scenario(snapshot, "update: same day", async (db, queries, record) =>
        {
            var rowVersion = await RowVersionAsync(db, truck, recordDate);
            await record.Add("call", () => Describe(queries.UpdateMaintenanceAsync(truck, recordDate, Values(recordDay.AddHours(9)), rowVersion, inputs.UserId)));
            await record.Add("rows", () => ReadDayAsync(db, truck, recordDay.AddDays(-1), days: 3));
            await record.Add("neighbour", () => ReadRowAsync(db, truck, inputs.NeighbourDate));
        });

        await Scenario(snapshot, "update: zero and empty values", async (db, queries, record) =>
        {
            var rowVersion = await RowVersionAsync(db, truck, recordDate);
            var values = new TruckMaintenanceValues(recordDay, 0, string.Empty, 0m, string.Empty, string.Empty, 0, 0);
            await record.Add("call", () => Describe(queries.UpdateMaintenanceAsync(truck, recordDate, values, rowVersion, inputs.UserId)));
            await record.Add("rows", () => ReadDayAsync(db, truck, recordDay));
        });

        await Scenario(snapshot, "update: null values and over maximum lengths", async (db, queries, record) =>
        {
            var rowVersion = await RowVersionAsync(db, truck, recordDate);
            var values = new TruckMaintenanceValues(recordDay, null, new string('S', 16), 5m, null, new string('C', 501), null, null);
            await record.Add("call", () => Describe(queries.UpdateMaintenanceAsync(truck, recordDate, values, rowVersion, inputs.UserId)));
            await record.Add("rows", () => ReadDayAsync(db, truck, recordDay));
        });

        await Scenario(snapshot, "update: to an empty day", async (db, queries, record) =>
        {
            var rowVersion = await RowVersionAsync(db, truck, recordDate);
            await record.Add("call", () => Describe(queries.UpdateMaintenanceAsync(truck, recordDate, Values(emptyDay), rowVersion, inputs.UserId)));
            await record.Add("old day", () => ReadDayAsync(db, truck, recordDay));
            await record.Add("new day", () => ReadDayAsync(db, truck, emptyDay));
        });

        await Scenario(snapshot, "update: to the day before (its own midnight record)", async (db, queries, record) =>
        {
            var rowVersion = await RowVersionAsync(db, truck, recordDate);
            await record.Add("call", () => Describe(queries.UpdateMaintenanceAsync(truck, recordDate, Values(recordDay.AddDays(-1)), rowVersion, inputs.UserId)));
            await record.Add("rows", () => ReadDayAsync(db, truck, recordDay.AddDays(-1), days: 2));
        });

        await Scenario(snapshot, "update: to a day with a later record", async (db, queries, record) =>
        {
            await InsertRowAsync(db, truck, emptyDay.AddHours(23).AddMinutes(59), inputs.UserId);
            var rowVersion = await RowVersionAsync(db, truck, recordDate);
            await record.Add("call", () => Describe(queries.UpdateMaintenanceAsync(truck, recordDate, Values(emptyDay), rowVersion, inputs.UserId)));
            await record.Add("rows", () => ReadDayAsync(db, truck, emptyDay));
            await record.Add("old day", () => ReadDayAsync(db, truck, recordDay));
        });

        await Scenario(snapshot, "update: stale row version", async (db, queries, record) =>
        {
            var stale = await RowVersionAsync(db, truck, inputs.NeighbourDate);
            await record.Add("call", () => Describe(queries.UpdateMaintenanceAsync(truck, recordDate, Values(recordDay), stale, inputs.UserId)));
            await record.Add("rows", () => ReadDayAsync(db, truck, recordDay));
        });

        await Scenario(snapshot, "update: stale row version to another day", async (db, queries, record) =>
        {
            var stale = new byte[8];
            await record.Add("call", () => Describe(queries.UpdateMaintenanceAsync(truck, recordDate, Values(emptyDay), stale, inputs.UserId)));
            await record.Add("rows", () => ReadDayAsync(db, truck, recordDay));
            await record.Add("new day", () => ReadDayAsync(db, truck, emptyDay));
        });

        await Scenario(snapshot, "update: unknown original date", async (db, queries, record) =>
        {
            var rowVersion = await RowVersionAsync(db, truck, recordDate);
            await record.Add("call", () => Describe(queries.UpdateMaintenanceAsync(truck, recordDate.AddMilliseconds(3), Values(recordDay), rowVersion, inputs.UserId)));
            await record.Add("rows", () => ReadDayAsync(db, truck, recordDay));
        });

        await Scenario(snapshot, "update: other truck with the row version", async (db, queries, record) =>
        {
            var rowVersion = await RowVersionAsync(db, truck, recordDate);
            await record.Add("call", () => Describe(queries.UpdateMaintenanceAsync(inputs.OtherTruck, recordDate, Values(recordDay), rowVersion, inputs.UserId)));
            await record.Add("rows", () => ReadDayAsync(db, truck, recordDay));
        });

        await Scenario(snapshot, "update: unknown driver", async (db, queries, record) =>
        {
            var rowVersion = await RowVersionAsync(db, truck, recordDate);
            var values = Values(recordDay) with { DriverEmployeeId = inputs.UnknownEmployee };
            await record.Add("call", () => Describe(queries.UpdateMaintenanceAsync(truck, recordDate, values, rowVersion, inputs.UserId)));
            await record.Add("rows", () => ReadDayAsync(db, truck, recordDay));
        });

        await Scenario(snapshot, "update: unknown approver", async (db, queries, record) =>
        {
            var rowVersion = await RowVersionAsync(db, truck, recordDate);
            var values = Values(recordDay) with { ApprovedByEmployeeId = inputs.UnknownEmployee };
            await record.Add("call", () => Describe(queries.UpdateMaintenanceAsync(truck, recordDate, values, rowVersion, inputs.UserId)));
            await record.Add("rows", () => ReadDayAsync(db, truck, recordDay));
        });

        // ---- delete ----
        await Scenario(snapshot, "delete: current row version", async (db, queries, record) =>
        {
            var rowVersion = await RowVersionAsync(db, truck, recordDate);
            await record.Add("call", () => queries.DeleteMaintenanceAsync(truck, recordDate, rowVersion));
            await record.Add("rows", () => ReadDayAsync(db, truck, recordDay.AddDays(-1), days: 3));
            await record.Add("neighbour", () => ReadRowAsync(db, truck, inputs.NeighbourDate));
            await record.Add("again", () => queries.DeleteMaintenanceAsync(truck, recordDate, rowVersion));
        });

        await Scenario(snapshot, "delete: stale row version", async (db, queries, record) =>
        {
            var stale = await RowVersionAsync(db, truck, inputs.NeighbourDate);
            await record.Add("call", () => queries.DeleteMaintenanceAsync(truck, recordDate, stale));
            await record.Add("rows", () => ReadDayAsync(db, truck, recordDay));
        });

        await Scenario(snapshot, "delete: unknown date", async (db, queries, record) =>
        {
            var rowVersion = await RowVersionAsync(db, truck, recordDate);
            await record.Add("call", () => queries.DeleteMaintenanceAsync(truck, recordDate.AddDays(1).AddMilliseconds(3), rowVersion));
            await record.Add("rows", () => ReadDayAsync(db, truck, recordDay));
        });

        await Scenario(snapshot, "delete: other truck", async (db, queries, record) =>
        {
            var rowVersion = await RowVersionAsync(db, truck, recordDate);
            await record.Add("call", () => queries.DeleteMaintenanceAsync(inputs.OtherTruck, recordDate, rowVersion));
            await record.Add("rows", () => ReadDayAsync(db, truck, recordDay));
        });

        // ---- insert, update, delete of the same row ----
        await Scenario(snapshot, "insert then update then delete", async (db, queries, record) =>
        {
            var saved = await queries.InsertMaintenanceAsync(truck, Values(emptyDay), inputs.UserId);
            await record.Add("insert", () => Task.FromResult(Describe(saved)));
            var rowVersion = await RowVersionAsync(db, truck, saved);
            var updated = await queries.UpdateMaintenanceAsync(truck, saved, Values(emptyDay) with { Comments = "changed", Mileage = 7 }, rowVersion, inputs.UserId);
            await record.Add("update", () => Task.FromResult(Describe(updated)));
            await record.Add("same date", () => Task.FromResult(saved == updated));
            await record.Add("rows after update", () => ReadDayAsync(db, truck, emptyDay));
            await record.Add("delete with the old row version", () => queries.DeleteMaintenanceAsync(truck, updated, rowVersion));
            var current = await RowVersionAsync(db, truck, updated);
            await record.Add("delete", () => queries.DeleteMaintenanceAsync(truck, updated, current));
            await record.Add("rows after delete", () => ReadDayAsync(db, truck, emptyDay));
        });

        snapshot.Verify();
    }

    /// <summary>Records the steps of one scenario under "{scenario}: {step}".</summary>
    private sealed class Steps(ResultSnapshot snapshot, string name)
    {
        public Task Add<T>(string step, Func<Task<T>> write) => snapshot.AddOutcomeAsync($"{name}: {step}", write);

        public Task Add(string step, Func<Task> write) => snapshot.AddOutcomeAsync($"{name}: {step}", write);
    }

    private static async Task Scenario(ResultSnapshot snapshot, string name, Func<LocalDatabase, TruckQueries, Steps, Task> body)
    {
        await using var db = await LocalDatabase.OpenAsync();
        var queries = new TruckQueries(db.Dapper, db.Context);
        await body(db, queries, new Steps(snapshot, name));
    }

    private static TruckMaintenanceValues Values(DateTime date) =>
        new(date, 12345, "Shop A", 250.75m, "PO-77", "Oil change", Inputs.Current!.DriverId, Inputs.Current!.ApproverId);

    /// <summary>A date with the server time of day (GETDATE()) is recorded by its day only; others exactly.</summary>
    private static string Describe(DateTime date)
    {
        var gap = Math.Abs((date.TimeOfDay - DateTime.Now.TimeOfDay).TotalMinutes);
        return gap < 5 || gap > 1435
            ? date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + " at server time"
            : date.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture);
    }

    private static async Task<string> Describe(Task<DateTime> date) => Describe(await date);

    private static async Task<IReadOnlyList<SortedDictionary<string, object?>>> ReadDayAsync(LocalDatabase db, int truckId, DateTime day, int days = 1)
    {
        var rows = await db.ReadRowsAsync(
            $"SELECT {MaintenanceColumns} FROM [dbo].[truck_maint] WHERE [truck_id] = @truckId AND [maint_dt] >= @from AND [maint_dt] < @to ORDER BY [maint_dt];",
            new { truckId, from = day.Date, to = day.Date.AddDays(days) });
        foreach (var row in rows)
        {
            if (row["maint_dt"] is DateTime date)
            {
                row["maint_dt"] = Describe(date);
            }
        }

        return rows;
    }

    private static async Task<IReadOnlyList<SortedDictionary<string, object?>>> ReadRowAsync(LocalDatabase db, int truckId, DateTime date) =>
        await db.ReadRowsAsync(
            $"SELECT {MaintenanceColumns} FROM [dbo].[truck_maint] WHERE [truck_id] = @truckId AND [maint_dt] = @date;",
            new { truckId, date });

    private static async Task<byte[]> RowVersionAsync(LocalDatabase db, int truckId, DateTime date) =>
        (await db.QueryAsync<byte[]>(
            "SELECT [curr_timestamp] FROM [dbo].[truck_maint] WHERE [truck_id] = @truckId AND [maint_dt] = @date;",
            new { truckId, date })).Single();

    /// <summary>A setup row, inside the test transaction (rolled back).</summary>
    private static Task InsertRowAsync(LocalDatabase db, int truckId, DateTime date, int userId) =>
        db.QueryAsync<int>(
            "INSERT INTO [dbo].[truck_maint] ([maint_dt], [truck_id], [maint_amt], [last_update_userid], [last_update_dt]) " +
            "VALUES (@date, @truckId, 1, @userId, '2001-01-01'); SELECT @@ROWCOUNT;",
            new { date, truckId, userId });

    private sealed record Inputs(
        int Truck, int OtherTruck, int UnknownTruck, int UserId, int DriverId, int ApproverId, int InactiveEmployee, int UnknownEmployee,
        DateTime EmptyDay, DateTime LoneRecordDay, DateTime LoneRecordDate, DateTime NeighbourDate)
    {
        public static Inputs? Current { get; private set; }

        public static async Task<Inputs> ReadAsync(LocalDatabase db)
        {
            var truck = (await db.QueryAsync<int>(
                "SELECT TOP (1) [truck_id] FROM [dbo].[truck_maint] GROUP BY [truck_id] ORDER BY COUNT(*) DESC, [truck_id];")).Single();
            var otherTruck = (await db.QueryAsync<int>(
                "SELECT TOP (1) [truck_id] FROM [dbo].[truck_maint] WHERE [truck_id] <> @truck GROUP BY [truck_id] ORDER BY COUNT(*) DESC, [truck_id];",
                new { truck })).Single();
            var unknownTruck = (await db.QueryAsync<int>("SELECT MAX([truck_id]) + 1000 FROM [dbo].[trucks];")).Single();
            var active = await db.QueryAsync<int>("SELECT TOP (3) [emp_id] FROM [dbo].[employee] WHERE [active_ind] = 'Y' ORDER BY [emp_id];");
            var inactive = (await db.QueryAsync<int>("SELECT TOP (1) [emp_id] FROM [dbo].[employee] WHERE [active_ind] <> 'Y' ORDER BY [emp_id];")).Single();
            var unknownEmployee = (await db.QueryAsync<int>("SELECT MAX([emp_id]) + 1000 FROM [dbo].[employee];")).Single();

            // A midnight record with no record the day before, the day after or the day after that.
            var lone = (await db.QueryAsync<DateTime>(
                "SELECT TOP (1) m.[maint_dt] FROM [dbo].[truck_maint] m WHERE m.[truck_id] = @truck AND CAST(m.[maint_dt] AS time) = '00:00' " +
                "AND NOT EXISTS (SELECT 1 FROM [dbo].[truck_maint] o WHERE o.[truck_id] = m.[truck_id] AND o.[maint_dt] <> m.[maint_dt] " +
                "AND o.[maint_dt] >= DATEADD(day, -2, m.[maint_dt]) AND o.[maint_dt] < DATEADD(day, 3, m.[maint_dt])) ORDER BY m.[maint_dt] DESC;",
                new { truck })).Single();
            var neighbour = (await db.QueryAsync<DateTime>(
                "SELECT TOP (1) [maint_dt] FROM [dbo].[truck_maint] WHERE [truck_id] = @truck AND [maint_dt] < @lone ORDER BY [maint_dt] DESC;",
                new { truck, lone })).Single();

            var emptyDay = new DateTime(2031, 3, 14, 0, 0, 0, DateTimeKind.Unspecified);
            var taken = (await db.QueryAsync<int>(
                "SELECT COUNT(*) FROM [dbo].[truck_maint] WHERE [maint_dt] >= @from AND [maint_dt] < @to;",
                new { from = emptyDay.AddDays(-1), to = emptyDay.AddDays(3) })).Single();
            Assert.Equal(0, taken);

            Current = new Inputs(truck, otherTruck, unknownTruck, active[0], active[1], active[2], inactive, unknownEmployee,
                emptyDay, lone.Date, lone, neighbour);
            return Current;
        }
    }
}
