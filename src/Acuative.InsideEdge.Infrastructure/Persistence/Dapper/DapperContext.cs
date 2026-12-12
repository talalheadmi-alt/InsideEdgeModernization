using System.Data;
using System.Data.Common;
using Dapper;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Options;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Dapper;

public sealed class DapperContext(AppDbContext context, IOptions<DatabaseOptions> options) : IDapperContext
{
    public async Task<IReadOnlyList<T>> QueryAsync<T>(string sql, object? param = null, CommandType commandType = CommandType.Text, CancellationToken ct = default) =>
        (await Connection.QueryAsync<T>(Command(sql, param, commandType, ct))).AsList();

    public Task<T?> QuerySingleOrDefaultAsync<T>(string sql, object? param = null, CommandType commandType = CommandType.Text, CancellationToken ct = default) =>
        Connection.QuerySingleOrDefaultAsync<T>(Command(sql, param, commandType, ct));

    public Task<T?> ExecuteScalarAsync<T>(string sql, object? param = null, CommandType commandType = CommandType.Text, CancellationToken ct = default) =>
        Connection.ExecuteScalarAsync<T>(Command(sql, param, commandType, ct));

    public Task<int> ExecuteAsync(string sql, object? param = null, CommandType commandType = CommandType.Text, CancellationToken ct = default) =>
        Connection.ExecuteAsync(Command(sql, param, commandType, ct));

    public async Task<IReadOnlyList<IReadOnlyList<dynamic>>> QueryResultSetsAsync(string sql, object? param = null, CommandType commandType = CommandType.Text, CancellationToken ct = default)
    {
        await using var grid = await Connection.QueryMultipleAsync(Command(sql, param, commandType, ct));
        var sets = new List<IReadOnlyList<dynamic>>();
        while (!grid.IsConsumed)
        {
            sets.Add((await grid.ReadAsync()).AsList());
        }

        return sets;
    }

    private DbConnection Connection => context.Database.GetDbConnection();

    private CommandDefinition Command(string sql, object? param, CommandType commandType, CancellationToken ct) =>
        new(
            sql,
            param,
            context.Database.CurrentTransaction?.GetDbTransaction(),
            options.Value.CommandTimeoutSeconds,
            commandType,
            cancellationToken: ct);
}
