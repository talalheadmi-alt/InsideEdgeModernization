using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.EntityFrameworkCore;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Repositories.Setup;

/// <summary>Client names for the read-only display columns of setup lists (one query per page).</summary>
internal static class ClientNames
{
    public static async Task<IReadOnlyDictionary<int, string>> LoadAsync(AppDbContext context, IEnumerable<int> ids, CancellationToken ct)
    {
        var distinct = ids.Distinct().ToList();
        if (distinct.Count == 0)
        {
            return new Dictionary<int, string>();
        }

        return await context.Set<Client>()
            .Where(c => distinct.Contains(c.ClientId))
            .Select(c => new { c.ClientId, ClientName = c.ClientName.TrimEnd() })
            .ToDictionaryAsync(c => c.ClientId, c => c.ClientName, ct);
    }
}
