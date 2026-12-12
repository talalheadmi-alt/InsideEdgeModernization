using System.Data;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace Acuative.InsideEdge.Infrastructure.Persistence;

/// <summary>
/// A SQL Server application lock (sp_getapplock) owned by its own connection. The lock lives only in the server's lock
/// manager: no table is read or written, and SQL Server releases it by itself if the connection or the process dies.
/// </summary>
public sealed class SqlDistributedLock(IConfiguration configuration) : IDistributedLock
{
    private const string Prefix = "InsideEdge:";

    public async Task<IAsyncDisposable?> TryAcquireAsync(string name, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        var resource = Prefix + name;
        if (resource.Length > 255)
        {
            throw new ArgumentException("The lock name is longer than SQL Server allows.", nameof(name));
        }

        var connectionString = configuration.GetConnectionString(DependencyInjection.ConnectionStringName);
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException($"ConnectionStrings:{DependencyInjection.ConnectionStringName} is not configured.");
        }

        var connection = new SqlConnection(connectionString);
        try
        {
            await connection.OpenAsync(ct);
            await using var command = connection.CreateCommand();
            command.CommandText = "sp_getapplock";
            command.CommandType = CommandType.StoredProcedure;
            command.Parameters.AddWithValue("@Resource", resource);
            command.Parameters.AddWithValue("@LockMode", "Exclusive");
            command.Parameters.AddWithValue("@LockOwner", "Session");
            command.Parameters.AddWithValue("@LockTimeout", 0);
            var result = command.Parameters.Add("@Result", SqlDbType.Int);
            result.Direction = ParameterDirection.ReturnValue;
            await command.ExecuteNonQueryAsync(ct);

            // 0 = granted, 1 = granted after a wait; -1 timeout, -2 cancelled, -3 deadlock, -999 error.
            if ((int)result.Value >= 0)
            {
                return new Held(connection, resource);
            }
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }

        await connection.DisposeAsync();
        return null;
    }

    private sealed class Held(SqlConnection connection, string resource) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            try
            {
                if (connection.State == ConnectionState.Open)
                {
                    await using var command = connection.CreateCommand();
                    command.CommandText = "sp_releaseapplock";
                    command.CommandType = CommandType.StoredProcedure;
                    command.Parameters.AddWithValue("@Resource", resource);
                    command.Parameters.AddWithValue("@LockOwner", "Session");
                    await command.ExecuteNonQueryAsync();
                }
            }
            catch (SqlException)
            {
                // Closing the session below releases the lock anyway.
            }
            finally
            {
                await connection.DisposeAsync();
            }
        }
    }
}
