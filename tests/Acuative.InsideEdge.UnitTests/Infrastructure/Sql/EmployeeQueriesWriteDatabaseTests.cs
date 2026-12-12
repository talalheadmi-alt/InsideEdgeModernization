using System.Data;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Employees.Queries;
using Dapper;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>
/// Every write of the Employees screen against a local copy of the legacy database: the outcome of each call and the rows
/// it leaves, compared with what the same calls did before a change (see <see cref="ResultSnapshot"/>). Each scenario runs
/// in its own transaction, always rolled back. The save procedure is never executed: the employee table carries an
/// EXTERNAL_ACCESS CLR trigger (trc_employee_v2), so the save is checked up to the procedure call (the parameters it
/// would send, including the commission flag it reads first).
/// </summary>
[Collection(LocalDatabaseCollection.Name)]
public sealed class EmployeeQueriesWriteDatabaseTests
{
    private const int UserId = 1;
    private const int OtherUserId = 2;
    private static readonly DateTime Expiry = new(2027, 5, 31, 13, 45, 0);

    private const string CardRows =
        "SELECT [credit_card_type_cd], [credit_card_num], [emp_id], [expire_dt], [last_update_userid], [last_update_dt], [curr_timestamp] " +
        "FROM [dbo].[emp_credit] WHERE [emp_id] IN (@first, @second) ORDER BY [emp_id], [credit_card_type_cd], [credit_card_num];";

    [LocalDatabaseFact]
    public async Task Employee_writes_leave_the_recorded_rows()
    {
        var snapshot = new ResultSnapshot("EmployeeQueriesWrites");
        await CreditCardWritesAsync(snapshot);
        await SaveAsync(snapshot);
        snapshot.Verify();
    }

    private static async Task CreditCardWritesAsync(ResultSnapshot snapshot)
    {
        // Insert, read, update and delete the same cards; a second employee's card is the neighbour that must not change.
        await using (var db = await LocalDatabase.OpenAsync())
        {
            var queries = new EmployeeQueries(db.Dapper, db.Context);
            var (first, second, types) = await InputsAsync(db);
            var keys = new { first, second };
            var type = types[0];
            var otherType = types[1];

            await snapshot.AddOutcomeAsync("insert", () => queries.InsertCreditCardAsync(first, new(type, "4111", Expiry), UserId));
            snapshot.Add("insert: rows", await db.ReadRowsAsync(CardRows, keys));
            await snapshot.AddOutcomeAsync("insert second card of the type", () => queries.InsertCreditCardAsync(first, new(type, "4222", Expiry.AddMonths(1)), UserId));
            await snapshot.AddOutcomeAsync("insert padded values", () => queries.InsertCreditCardAsync(first, new($"{otherType}  ", " 4333 ", Expiry.AddYears(1)), OtherUserId));
            await snapshot.AddOutcomeAsync("insert neighbour", () => queries.InsertCreditCardAsync(second, new(type, "4111", Expiry), UserId));
            snapshot.Add("inserts: rows", await db.ReadRowsAsync(CardRows, keys));
            snapshot.Add("inserts: cards of the first employee", Stable(await queries.GetCreditCardsAsync(first)));
            snapshot.Add("inserts: cards of the second employee", Stable(await queries.GetCreditCardsAsync(second)));

            var version = await VersionAsync(db, first, type, "4111");
            await snapshot.AddOutcomeAsync("update", () => queries.UpdateCreditCardAsync(first, new(type, "4111", new DateTime(2028, 1, 15, 8, 0, 0)), version, OtherUserId));
            snapshot.Add("update: rows", await db.ReadRowsAsync(CardRows, keys));
            await snapshot.AddOutcomeAsync("update with the old row version", () => queries.UpdateCreditCardAsync(first, new(type, "4111", Expiry), version, UserId));
            await snapshot.AddOutcomeAsync("update an unknown number", async () => await queries.UpdateCreditCardAsync(
                first, new(type, "4999", Expiry), await VersionAsync(db, first, type, "4222"), UserId));
            await snapshot.AddOutcomeAsync("update an unknown employee", () => queries.UpdateCreditCardAsync(
                -1, new(type, "4222", Expiry), version, UserId));
            await snapshot.AddOutcomeAsync("update lower-case and padded keys", async () => await queries.UpdateCreditCardAsync(
                first, new(type.ToLowerInvariant() + " ", "4222 ", Expiry.AddDays(10)), await VersionAsync(db, first, type, "4222"), UserId));
            snapshot.Add("updates: rows", await db.ReadRowsAsync(CardRows, keys));

            await snapshot.AddOutcomeAsync("delete with a stale row version", () => queries.DeleteCreditCardAsync(first, type, version));
            await snapshot.AddOutcomeAsync("delete one card of the type", async () => await queries.DeleteCreditCardAsync(
                first, type, await VersionAsync(db, first, type, "4222")));
            snapshot.Add("delete: rows", await db.ReadRowsAsync(CardRows, keys));
            await snapshot.AddOutcomeAsync("delete a type with a leading space", async () => await queries.DeleteCreditCardAsync(
                first, $" {otherType}", await VersionAsync(db, first, otherType, " 4333")));
            await snapshot.AddOutcomeAsync("delete a type with trailing spaces", async () => await queries.DeleteCreditCardAsync(
                first, $"{otherType}   ", await VersionAsync(db, first, otherType, " 4333")));
            await snapshot.AddOutcomeAsync("delete unknown employee", async () => await queries.DeleteCreditCardAsync(
                -1, type, await VersionAsync(db, first, type, "4111")));
            await snapshot.AddOutcomeAsync("delete the last card of the type", async () => await queries.DeleteCreditCardAsync(
                first, type, await VersionAsync(db, first, type, "4111")));
            snapshot.Add("deletes: rows", await db.ReadRowsAsync(CardRows, keys));
            snapshot.Add("deletes: cards of the first employee", Stable(await queries.GetCreditCardsAsync(first)));
        }

        // Guards and edge values of the insert, each in its own transaction.
        foreach (var (scenario, write) in new (string, Func<EmployeeQueries, int, string, Task>)[]
        {
            ("insert a duplicate", async (q, e, t) => { await q.InsertCreditCardAsync(e, new(t, "5111", Expiry), UserId); await q.InsertCreditCardAsync(e, new(t, "5111", Expiry), UserId); }),
            ("insert a duplicate with trailing spaces", async (q, e, t) => { await q.InsertCreditCardAsync(e, new(t, "5111", Expiry), UserId); await q.InsertCreditCardAsync(e, new(t + " ", "5111  ", Expiry), UserId); }),
            ("insert a card type with a leading space", (q, e, t) => q.InsertCreditCardAsync(e, new($" {t}", "5111", Expiry), UserId)),
            ("insert an unknown card type", (q, e, t) => q.InsertCreditCardAsync(e, new("ZZZNOTYPE", "5111", Expiry), UserId)),
            ("insert an unknown employee", (q, e, t) => q.InsertCreditCardAsync(-1, new(t, "5111", Expiry), UserId)),
            ("insert a lower-case card type", (q, e, t) => q.InsertCreditCardAsync(e, new(t.ToLowerInvariant(), "5111", Expiry), UserId)),
            ("insert a number longer than the column", (q, e, t) => q.InsertCreditCardAsync(e, new(t, "1234567890123456789", Expiry), UserId)),
            ("insert a type longer than the column", (q, e, t) => q.InsertCreditCardAsync(e, new(t + "XXXXXXXXXXXXX", "5111", Expiry), UserId)),
            ("insert an empty number", (q, e, t) => q.InsertCreditCardAsync(e, new(t, string.Empty, Expiry), UserId)),
            ("insert the last smalldatetime day", (q, e, t) => q.InsertCreditCardAsync(e, new(t, "5111", new DateTime(2079, 6, 6, 23, 59, 0)), UserId)),
            ("insert past the smalldatetime range", (q, e, t) => q.InsertCreditCardAsync(e, new(t, "5111", new DateTime(2080, 1, 1)), UserId)),
            ("insert an unknown user", (q, e, t) => q.InsertCreditCardAsync(e, new(t, "5111", Expiry), -7)),
        })
        {
            await using var db = await LocalDatabase.OpenAsync();
            var (first, second, types) = await InputsAsync(db);
            await snapshot.AddOutcomeAsync(scenario, () => write(new EmployeeQueries(db.Dapper, db.Context), first, types[0]));
            snapshot.Add($"{scenario}: rows", await db.ReadRowsAsync(CardRows, new { first, second }));
        }
    }

    /// <summary>The save up to the procedure call: the parameters it sends, the commission flag it reads first included.</summary>
    private static async Task SaveAsync(ResultSnapshot snapshot)
    {
        await using var db = await LocalDatabase.OpenAsync();
        var employees = await db.QueryAsync<int>(
            "SELECT [emp_id] FROM (SELECT TOP (3) [emp_id] FROM [dbo].[employee] WHERE [comm_payable_ind] = 'A' ORDER BY [emp_id]) a " +
            "UNION SELECT [emp_id] FROM (SELECT TOP (3) [emp_id] FROM [dbo].[employee] WHERE [comm_payable_ind] = 'N' ORDER BY [emp_id]) n " +
            "UNION SELECT [emp_id] FROM (SELECT TOP (2) [emp_id] FROM [dbo].[employee] WHERE [comm_payable_ind] IS NULL ORDER BY [emp_id]) z " +
            "ORDER BY [emp_id];");
        var unknownEmployee = (await db.QueryAsync<int>("SELECT MAX([emp_id]) + 1000 FROM [dbo].[employee];")).Single();
        Assert.NotEmpty(employees);

        var values = new EmployeeSaveValues
        {
            LastName = "Parity", FirstName = "Test", EmployeeTypeCode = "TECH", OfficeCode = "001", Country = "USA",
            HireDate = new DateTime(2020, 2, 3, 4, 5, 0), ReportsTo = 12345, Region = 3, DispatchZone = 4, WarehouseId = 77,
            ReasonCode = "R1", ReasonComments = "comment", GpsEnabled = true, RowVersion = [0, 0, 0, 0, 0, 0, 0, 1],
        };

        foreach (var employeeId in employees.Concat([unknownEmployee]))
        {
            var dapper = new ProcedureCapturingDapper(db.Dapper);
            await snapshot.AddOutcomeAsync($"update {employeeId}", () => new EmployeeQueries(dapper, db.Context).SaveAsync(values with { EmployeeId = employeeId }, UserId));
            snapshot.Add($"update {employeeId}: procedure calls", dapper.Calls);
        }

        var add = new ProcedureCapturingDapper(db.Dapper);
        await snapshot.AddOutcomeAsync("add", () => new EmployeeQueries(add, db.Context).SaveAsync(values, UserId));
        snapshot.Add("add: procedure calls", add.Calls);
    }

    private static async Task<(int First, int Second, IReadOnlyList<string> Types)> InputsAsync(LocalDatabase db)
    {
        var employees = await db.QueryAsync<int>("SELECT TOP (2) [emp_id] FROM [dbo].[employee] WHERE [active_ind] = 'Y' ORDER BY [emp_id];");
        var types = await db.QueryAsync<string>("SELECT RTRIM([credit_card_type_cd]) FROM [dbo].[corp_credit_cards] WHERE [active_ind] = 'Y' ORDER BY [credit_card_type_cd];");
        var existing = (await db.QueryAsync<int>(
            "SELECT COUNT(*) FROM [dbo].[emp_credit] WHERE [emp_id] IN @employees;", new { employees })).Single();
        Assert.Equal(0, existing);
        Assert.True(types.Count >= 2);
        return (employees[0], employees[1], types);
    }

    private static async Task<byte[]> VersionAsync(LocalDatabase db, int employeeId, string type, string number) =>
        (await db.QueryAsync<byte[]>(
            "SELECT [curr_timestamp] FROM [dbo].[emp_credit] WHERE [emp_id] = @employeeId AND [credit_card_type_cd] = @type AND [credit_card_num] = @number;",
            new { employeeId, type, number })).SingleOrDefault() ?? new byte[8];

    /// <summary>The cards without the values that change from run to run (row version, GETDATE() stamp).</summary>
    private static object Stable(IReadOnlyList<EmployeeCreditCardDto> cards) =>
        cards.Select(card => new
        {
            card.CreditCardTypeCode, card.CreditCardDescription, card.CreditCardNumber, card.ExpireDate, card.LastUpdateUserId,
            LastUpdateDate = Math.Abs((card.LastUpdateDate - DateTime.Now).TotalMinutes) < 15 ? "recent" : card.LastUpdateDate.ToString("O"),
            RowVersion = card.RowVersion?.Length,
        }).ToList();

    /// <summary>
    /// The production Dapper context, except that a stored procedure is not executed: its name and parameters are kept.
    /// </summary>
    private sealed class ProcedureCapturingDapper(IDapperContext inner) : IDapperContext
    {
        public List<object> Calls { get; } = [];

        public Task<IReadOnlyList<T>> QueryAsync<T>(string sql, object? param = null, CommandType commandType = CommandType.Text, CancellationToken ct = default) =>
            inner.QueryAsync<T>(sql, param, commandType, ct);

        public Task<T?> QuerySingleOrDefaultAsync<T>(string sql, object? param = null, CommandType commandType = CommandType.Text, CancellationToken ct = default) =>
            inner.QuerySingleOrDefaultAsync<T>(sql, param, commandType, ct);

        public Task<T?> ExecuteScalarAsync<T>(string sql, object? param = null, CommandType commandType = CommandType.Text, CancellationToken ct = default) =>
            inner.ExecuteScalarAsync<T>(sql, param, commandType, ct);

        public Task<IReadOnlyList<IReadOnlyList<dynamic>>> QueryResultSetsAsync(string sql, object? param = null, CommandType commandType = CommandType.Text, CancellationToken ct = default) =>
            inner.QueryResultSetsAsync(sql, param, commandType, ct);

        public Task<int> ExecuteAsync(string sql, object? param = null, CommandType commandType = CommandType.Text, CancellationToken ct = default)
        {
            if (commandType != CommandType.StoredProcedure)
            {
                return inner.ExecuteAsync(sql, param, commandType, ct);
            }

            var parameters = (DynamicParameters)param!;
            Calls.Add(new
            {
                Procedure = sql,
                Parameters = parameters.ParameterNames.Order(StringComparer.Ordinal).ToDictionary(
                    name => name,
                    name => parameters.Get<object?>(name) switch
                    {
                        DbString text => text.Value,
                        byte[] bytes => Convert.ToHexString(bytes),
                        var value => value?.ToString(),
                    }),
            });
            return Task.FromResult(1);
        }
    }
}
