using System.Data;

namespace Acuative.InsideEdge.Application.Interfaces.Persistence;

public interface IDapperContext
{
    Task<IReadOnlyList<T>> QueryAsync<T>(string sql, object? param = null, CommandType commandType = CommandType.Text, CancellationToken ct = default);
    Task<T?> QuerySingleOrDefaultAsync<T>(string sql, object? param = null, CommandType commandType = CommandType.Text, CancellationToken ct = default);
    Task<T?> ExecuteScalarAsync<T>(string sql, object? param = null, CommandType commandType = CommandType.Text, CancellationToken ct = default);
    Task<int> ExecuteAsync(string sql, object? param = null, CommandType commandType = CommandType.Text, CancellationToken ct = default);

    /// <summary>Reads every result set of a command (a procedure that returns several), each as dynamic rows.</summary>
    Task<IReadOnlyList<IReadOnlyList<dynamic>>> QueryResultSetsAsync(string sql, object? param = null, CommandType commandType = CommandType.Text, CancellationToken ct = default);
}
