using System.Data;
using System.Net;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Acuative.InsideEdge.Infrastructure.Persistence;
using Acuative.InsideEdge.Infrastructure.Persistence.Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Options;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>
/// A database test: it runs only when INSIDEEDGE_PARITY_DATABASE holds the connection string of a SQL Server on this
/// machine (for example a restored copy of the legacy database), and is skipped otherwise.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class LocalDatabaseFactAttribute : FactAttribute
{
    public LocalDatabaseFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(LocalDatabase.ConnectionVariable)))
        {
            Skip = $"Set {LocalDatabase.ConnectionVariable} to the connection string of a local copy of the legacy database to run it.";
        }
    }
}

/// <summary>
/// The database tests run one at a time: a write scenario holds its locks until its transaction is rolled back, so two
/// tests running together could block each other or deadlock. Put every database test class in this collection.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class LocalDatabaseCollection
{
    public const string Name = "Local database";
}

/// <summary>
/// A connection to the local database of a <see cref="LocalDatabaseFactAttribute"/> test. Only a server on this machine
/// is accepted (never a shared or production server), and everything runs in a transaction that is rolled back when
/// the connection is disposed, so a test can never leave a change behind.
/// </summary>
internal sealed class LocalDatabase : IAsyncDisposable
{
    public const string ConnectionVariable = "INSIDEEDGE_PARITY_DATABASE";

    private readonly AppDbContext _context;
    private readonly IDbContextTransaction _transaction;

    private LocalDatabase(AppDbContext context, IDbContextTransaction transaction)
    {
        _context = context;
        _transaction = transaction;
        Dapper = new DapperContext(context, Options.Create(new DatabaseOptions()));
    }

    /// <summary>The EF context of the test transaction (for the read repositories, which take it with the Dapper context).</summary>
    public AppDbContext Context => _context;

    /// <summary>The production Dapper context, on the test transaction.</summary>
    public DapperContext Dapper { get; }

    public static async Task<LocalDatabase> OpenAsync()
    {
        var context = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(ConnectionString(), sql => sql.UseCompatibilityLevel(new DatabaseOptions().CompatibilityLevel)).Options);
        var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);
        return new LocalDatabase(context, transaction);
    }

    /// <summary>Test data lookups (inputs of the scenarios), on the same transaction.</summary>
    public async Task<IReadOnlyList<T>> QueryAsync<T>(string sql) => await Dapper.QueryAsync<T>(sql);

    /// <summary>A test data change (a fixture row of a write scenario), on the same transaction, so it is rolled back too.</summary>
    public Task<int> ExecuteAsync(string sql, object? parameters = null) => Dapper.ExecuteAsync(sql, parameters);

    /// <summary>Test data lookups with parameters, on the same transaction.</summary>
    public async Task<IReadOnlyList<T>> QueryAsync<T>(string sql, object parameters) => await Dapper.QueryAsync<T>(sql, parameters);

    /// <summary>
    /// Reads rows back after a write, column by column, with the values that change from run to run replaced: a
    /// rowversion becomes "rowversion" and a date within 15 minutes of now (a GETDATE() or clock stamp) becomes
    /// "recent". Leave identity values out of the select list, or select them relative to a known key.
    /// </summary>
    public async Task<IReadOnlyList<SortedDictionary<string, object?>>> ReadRowsAsync(string sql, object? parameters = null)
    {
        var rows = await Dapper.QueryAsync<dynamic>(sql, parameters);
        var now = DateTime.Now;
        return rows.Select(row => new SortedDictionary<string, object?>(
            ((IDictionary<string, object?>)row).ToDictionary(column => column.Key, column => Stable(column.Value, now)),
            StringComparer.Ordinal)).ToList();
    }

    private static object? Stable(object? value, DateTime now) => value switch
    {
        byte[] { Length: 8 } => "rowversion",
        DateTime date when date > now.AddMinutes(-15) && date < now.AddMinutes(15) => "recent",
        _ => value,
    };

    public async ValueTask DisposeAsync()
    {
        await _transaction.RollbackAsync();
        await _transaction.DisposeAsync();
        await _context.DisposeAsync();
    }

    /// <summary>The connection string of the local copy; a server that is not on this machine is refused.</summary>
    public static string ConnectionString()
    {
        var builder = new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable(ConnectionVariable))
        {
            ApplicationName = "Acuative.InsideEdge parity tests",
        };

        if (!IsLocal(builder.DataSource))
        {
            throw new InvalidOperationException(
                $"{ConnectionVariable} must name a SQL Server on this machine; '{builder.DataSource}' is refused so a test never reaches a shared database.");
        }

        return builder.ConnectionString;
    }

    private static bool IsLocal(string dataSource)
    {
        var server = dataSource.Trim();
        if (server.StartsWith("tcp:", StringComparison.OrdinalIgnoreCase) || server.StartsWith("np:", StringComparison.OrdinalIgnoreCase)
            || server.StartsWith("lpc:", StringComparison.OrdinalIgnoreCase))
        {
            server = server[(server.IndexOf(':', StringComparison.Ordinal) + 1)..];
        }

        if (server.StartsWith("(localdb)", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        var host = server.Split('\\', ',')[0].Trim();
        return host is "." or "(local)"
            || host.Equals("localhost", StringComparison.OrdinalIgnoreCase)
            || host.Equals(Environment.MachineName, StringComparison.OrdinalIgnoreCase)
            || (IPAddress.TryParse(host, out var address) && IPAddress.IsLoopback(address));
    }
}

/// <summary>
/// Results of a database test, scenario by scenario, compared with the results recorded before a change. Run once with
/// INSIDEEDGE_PARITY_RECORD=1 on the code before the change, then without it on the changed code. The snapshots hold
/// real data, so they are kept on this machine (LocalApplicationData\InsideEdge\parity-snapshots), never in the repository.
/// </summary>
internal sealed class ResultSnapshot(string name)
{
    public const string RecordVariable = "INSIDEEDGE_PARITY_RECORD";

    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private readonly List<KeyValuePair<string, JsonElement>> _results = [];

    public static string Directory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "InsideEdge", "parity-snapshots");

    public void Add(string scenario, object? result) =>
        _results.Add(new(scenario, JsonSerializer.SerializeToElement(result, Json)));

    /// <summary>Adds the result of a read, or the number of the SQL error it fails with (a failure is behaviour too).</summary>
    public async Task AddAsync<T>(string scenario, Func<Task<T>> read)
    {
        try
        {
            Add(scenario, await read());
        }
        catch (SqlException exception)
        {
            Add(scenario, new { SqlError = exception.Number });
        }
    }

    /// <summary>
    /// Adds the outcome of a write: its result, or how it fails. A SQL error is kept as its number, whether it arrives as
    /// a SqlException or inside an EF DbUpdateException (both reach the API the same way); any other exception is kept
    /// as its type name and message, so a write that throws another exception type than before shows as a difference.
    /// </summary>
    public async Task AddOutcomeAsync<T>(string scenario, Func<Task<T>> write)
    {
        try
        {
            Add(scenario, new { Result = await write() });
        }
        catch (Exception exception)
        {
            Add(scenario, Failure(exception));
        }
    }

    /// <summary>Adds the outcome of a write that returns nothing: "done", or how it fails (see the other overload).</summary>
    public Task AddOutcomeAsync(string scenario, Func<Task> write) =>
        AddOutcomeAsync(scenario, async () =>
        {
            await write();
            return "done";
        });

    private static object Failure(Exception exception)
    {
        for (var inner = exception; inner is not null; inner = inner.InnerException)
        {
            if (inner is SqlException sql)
            {
                return new { SqlError = sql.Number };
            }
        }

        return new { Exception = exception.GetType().Name, exception.Message };
    }

    public void Verify()
    {
        var path = Path.Combine(Directory, name + ".json");
        var actual = JsonSerializer.Serialize(_results.ToDictionary(r => r.Key, r => r.Value), Json);
        if (Environment.GetEnvironmentVariable(RecordVariable) == "1")
        {
            System.IO.Directory.CreateDirectory(Directory);
            File.WriteAllText(path, actual, new UTF8Encoding(false));
            return;
        }

        Assert.True(File.Exists(path), $"No recorded results at {path}. Run the test with {RecordVariable}=1 on the code before the change first.");
        var expected = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(File.ReadAllText(path), Json)!;
        Assert.Equal(expected.Keys, _results.Select(r => r.Key));
        foreach (var (scenario, result) in _results)
        {
            if (!JsonElement.DeepEquals(expected[scenario], result))
            {
                var received = Path.Combine(Directory, name + ".received.json");
                File.WriteAllText(received, actual, new UTF8Encoding(false));
                Assert.Fail($"Scenario \"{scenario}\" returned other rows than recorded. Compare {path} with {received}.");
            }
        }
    }
}
