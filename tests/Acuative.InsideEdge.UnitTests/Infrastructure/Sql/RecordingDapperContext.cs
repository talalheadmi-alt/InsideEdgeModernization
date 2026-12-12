using System.Data;
using System.Data.Common;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Infrastructure.Persistence;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>One command a query class sent: its text, its type and its parameters as SQL Server would receive them.</summary>
internal sealed record RecordedCommand(string Text, CommandType Type, IReadOnlyList<string> Parameters);

/// <summary>
/// An IDapperContext that makes the same Dapper calls as DapperContext, against a connection that runs nothing. Dapper
/// still builds every command (text, type, SqlParameters with their types, sizes and values), and each one is recorded.
/// Each command takes the next of the given results, if any: a DataTable is the rows of a read (its first cell for a
/// scalar), a DataSet the result sets of a read of several, another value is the scalar, the count of rows a write changed, or the one row of a read (the count or
/// flag of a LINQ query). Otherwise reads return no rows, scalars are null and writes change 0 rows.
/// </summary>
internal sealed class RecordingDapperContext(IEnumerable<object?>? results = null) : IDapperContext
{
    private readonly RecordingConnection _connection = new(results ?? []);

    public IReadOnlyList<RecordedCommand> Commands => _connection.Commands;

    /// <summary>
    /// An AppDbContext on the same connection: the LINQ queries of a query class are recorded as the SQL that EF sends,
    /// in order with its Dapper commands, and take their results from the same list.
    /// </summary>
    public AppDbContext CreateContext() => new(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(_connection, sql => sql.UseCompatibilityLevel(new DatabaseOptions().CompatibilityLevel)).Options);

    public async Task<IReadOnlyList<T>> QueryAsync<T>(string sql, object? param = null, CommandType commandType = CommandType.Text, CancellationToken ct = default) =>
        (await _connection.QueryAsync<T>(Command(sql, param, commandType, ct))).AsList();

    public Task<T?> QuerySingleOrDefaultAsync<T>(string sql, object? param = null, CommandType commandType = CommandType.Text, CancellationToken ct = default) =>
        _connection.QuerySingleOrDefaultAsync<T>(Command(sql, param, commandType, ct));

    public Task<T?> ExecuteScalarAsync<T>(string sql, object? param = null, CommandType commandType = CommandType.Text, CancellationToken ct = default) =>
        _connection.ExecuteScalarAsync<T>(Command(sql, param, commandType, ct));

    public Task<int> ExecuteAsync(string sql, object? param = null, CommandType commandType = CommandType.Text, CancellationToken ct = default) =>
        _connection.ExecuteAsync(Command(sql, param, commandType, ct));

    public async Task<IReadOnlyList<IReadOnlyList<dynamic>>> QueryResultSetsAsync(string sql, object? param = null, CommandType commandType = CommandType.Text, CancellationToken ct = default)
    {
        await using var grid = await _connection.QueryMultipleAsync(Command(sql, param, commandType, ct));
        var sets = new List<IReadOnlyList<dynamic>>();
        while (!grid.IsConsumed)
        {
            sets.Add((await grid.ReadAsync()).AsList());
        }

        return sets;
    }

    private static CommandDefinition Command(string sql, object? param, CommandType commandType, CancellationToken ct) =>
        new(sql, param, null, null, commandType, cancellationToken: ct);

    private sealed class RecordingConnection(IEnumerable<object?> results) : DbConnection
    {
        private ConnectionState _state = ConnectionState.Closed;

        public List<RecordedCommand> Commands { get; } = [];

        public Queue<object?> Results { get; } = new(results);

        [AllowNull]
        public override string ConnectionString { get; set; } = string.Empty;

        public override string Database => "recording";

        public override string DataSource => "recording";

        public override string ServerVersion => "16.00.1000";

        public override ConnectionState State => _state;

        public override void ChangeDatabase(string databaseName)
        {
        }

        public override void Close() => _state = ConnectionState.Closed;

        public override void Open() => _state = ConnectionState.Open;

        protected override DbTransaction BeginDbTransaction(IsolationLevel isolationLevel) =>
            throw new NotSupportedException("The recording connection runs no transaction.");

        protected override DbCommand CreateDbCommand() => new RecordingCommand(this);
    }

    private sealed class RecordingCommand(RecordingConnection connection) : DbCommand
    {
        // A real SqlCommand only holds the parameters, so they are SqlParameters exactly as in production.
        private readonly SqlCommand _holder = new();

        [AllowNull]
        public override string CommandText { get; set; } = string.Empty;

        public override int CommandTimeout { get; set; }

        public override CommandType CommandType { get; set; }

        public override bool DesignTimeVisible { get; set; }

        public override UpdateRowSource UpdatedRowSource { get; set; }

        protected override DbConnection? DbConnection
        {
            get => connection;
            set { }
        }

        protected override DbParameterCollection DbParameterCollection => _holder.Parameters;

        protected override DbTransaction? DbTransaction { get; set; }

        public override void Cancel()
        {
        }

        public override void Prepare()
        {
        }

        public override int ExecuteNonQuery() => Next() is int rows ? rows : 0;

        public override object? ExecuteScalar() => Next() switch
        {
            DataTable table => table.Rows.Count == 0 ? null : table.Rows[0][0],
            var value => value,
        };

        protected override DbParameter CreateDbParameter() => new SqlParameter();

        protected override DbDataReader ExecuteDbDataReader(CommandBehavior behavior) => Next() switch
        {
            DataSet sets => sets.CreateDataReader(),
            var result => Rows(result).CreateDataReader(),
        };

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _holder.Dispose();
            }

            base.Dispose(disposing);
        }

        /// <summary>The rows of a read: the given table, one row for a single value, otherwise none.</summary>
        private static DataTable Rows(object? result)
        {
            if (result is DataTable rows)
            {
                return rows;
            }

            var table = new DataTable();
            if (result is not null)
            {
                table.Columns.Add("value", result.GetType());
                table.Rows.Add(result);
            }

            return table;
        }

        /// <summary>Records the command and returns its result.</summary>
        private object? Next()
        {
            Record();
            return connection.Results.Count > 0 ? connection.Results.Dequeue() : null;
        }

        private void Record() =>
            connection.Commands.Add(new RecordedCommand(
                CommandText,
                CommandType,
                [.. _holder.Parameters.Cast<SqlParameter>().Select(Describe).Order(StringComparer.Ordinal)]));

        private static string Describe(SqlParameter parameter) =>
            string.Create(
                CultureInfo.InvariantCulture,
                $"{parameter.ParameterName} {parameter.Direction} {parameter.SqlDbType} size={parameter.Size} precision={parameter.Precision} scale={parameter.Scale} = {Format(parameter.Value)}");

        private static string Format(object? value) => value switch
        {
            null => "null",
            DBNull => "DBNull",
            string text => "\"" + text.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal) + "\"",
            DateTime date => "DateTime " + date.ToString("yyyy-MM-dd'T'HH:mm:ss.fffffff", CultureInfo.InvariantCulture) + " " + date.Kind,
            byte[] bytes => "0x" + Convert.ToHexString(bytes),
            bool flag => flag ? "true" : "false",
            IFormattable number => value.GetType().Name + " " + number.ToString(null, CultureInfo.InvariantCulture),
            _ => value.GetType().Name + " " + value,
        };
    }
}
