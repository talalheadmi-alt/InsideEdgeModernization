using Acuative.InsideEdge.Application.Interfaces.Persistence;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Repositories.Setup;

/// <summary>Client names for the read-only display columns of setup lists (one query per page).</summary>
internal static class ClientNames
{
    public static async Task<IReadOnlyDictionary<int, string>> LoadAsync(IDapperContext dapper, IEnumerable<int> ids, CancellationToken ct)
    {
        var distinct = ids.Distinct().ToList();
        if (distinct.Count == 0)
        {
            return new Dictionary<int, string>();
        }

        var rows = await dapper.QueryAsync<ClientNameRow>(
            "SELECT [client_id] AS ClientId, RTRIM([client_name]) AS ClientName FROM [dbo].[client] WHERE [client_id] IN @ids;",
            new { ids = distinct },
            ct: ct);

        return rows.ToDictionary(r => r.ClientId, r => r.ClientName ?? string.Empty);
    }

    private sealed class ClientNameRow
    {
        public int ClientId { get; set; }

        public string? ClientName { get; set; }
    }
}
