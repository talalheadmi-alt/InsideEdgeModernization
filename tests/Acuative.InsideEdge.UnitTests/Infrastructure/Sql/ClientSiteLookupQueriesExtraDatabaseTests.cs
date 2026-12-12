using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Sites.Queries;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>
/// The Client Site Lookups reads with the inputs <see cref="ClientSiteLookupQueriesDatabaseTests"/> does not try:
/// inactive Cherwell clients and client keys written differently (case, padding, length past the column).
/// </summary>
[Collection(LocalDatabaseCollection.Name)]
public sealed class ClientSiteLookupQueriesExtraDatabaseTests
{
    [LocalDatabaseFact]
    public async Task Client_site_lookup_reads_with_unusual_keys_return_the_recorded_rows()
    {
        await using var db = await LocalDatabase.OpenAsync();
        var queries = new ClientSiteLookupQueries(db.Context);
        var snapshot = new ResultSnapshot("ClientSiteLookupQueriesExtra");

        var inactive = await db.QueryAsync<(int Id, string Uid)>(
            "SELECT [client_id], RTRIM([client_uid]) FROM [dbo].[chw_approved_clients] WHERE [active_ind] <> 'Y' ORDER BY [client_id], [client_uid];");
        var withTypes = await db.QueryAsync<(int Id, string Uid)>(
            "SELECT TOP (3) [client_id], RTRIM([client_uid]) FROM [dbo].[client_site_type] GROUP BY [client_id], [client_uid] ORDER BY COUNT(*) DESC, [client_id], RTRIM([client_uid]);");
        var withStatuses = await db.QueryAsync<(int Id, string Uid)>(
            "SELECT TOP (3) [client_id], RTRIM([client_uid]) FROM [dbo].[client_site_status] GROUP BY [client_id], [client_uid] ORDER BY COUNT(*) DESC, [client_id], RTRIM([client_uid]);");
        var active = await db.QueryAsync<(int Id, string Uid)>(
            "SELECT TOP (3) [client_id], RTRIM([client_uid]) FROM [dbo].[chw_approved_clients] WHERE [active_ind] = 'Y' ORDER BY [client_id] DESC, [client_uid];");
        Assert.NotEmpty(inactive);
        Assert.NotEmpty(withTypes);

        foreach (var (id, uid) in inactive)
        {
            snapshot.Add($"inactive cherwell client {id} {uid}", await queries.FindCherwellClientAsync(id, uid));
            snapshot.Add($"inactive client statuses {id} {uid}", await queries.GetClientStatusesAsync(id, uid));
            snapshot.Add($"inactive client types {id} {uid}", await queries.GetClientTypesAsync(id, uid));
        }

        foreach (var (id, uid) in withTypes.Concat(withStatuses).Concat(active).Distinct())
        {
            foreach (var (label, variant) in Variants(uid))
            {
                snapshot.Add($"cherwell client {id} {uid} {label}", await queries.FindCherwellClientAsync(id, variant));
                snapshot.Add($"client statuses {id} {uid} {label}", await queries.GetClientStatusesAsync(id, variant));
                snapshot.Add($"client types {id} {uid} {label}", await queries.GetClientTypesAsync(id, variant));
            }

            snapshot.Add($"cherwell client {id + 100000} {uid} (other id)", await queries.FindCherwellClientAsync(id + 100000, uid));
            snapshot.Add($"client types {id + 100000} {uid} (other id)", await queries.GetClientTypesAsync(id + 100000, uid));
        }

        foreach (var (id, uid) in new[] { (0, ""), (0, " "), (int.MaxValue, "X"), (int.MinValue, "%") })
        {
            snapshot.Add($"cherwell client {id} '{uid}'", await queries.FindCherwellClientAsync(id, uid));
            snapshot.Add($"client statuses {id} '{uid}'", await queries.GetClientStatusesAsync(id, uid));
            snapshot.Add($"client types {id} '{uid}'", await queries.GetClientTypesAsync(id, uid));
        }

        snapshot.Verify();
    }

    /// <summary>The ways a caller may write a client key: as stored, in other case, padded, and longer than the 28-character column.</summary>
    private static IEnumerable<(string Label, string Value)> Variants(string uid)
    {
        yield return ("upper", uid.ToUpperInvariant());
        yield return ("lower", uid.ToLowerInvariant());
        yield return ("trailing spaces", uid + "   ");
        yield return ("leading space", " " + uid);
        yield return ("padded to 28", uid.PadRight(28));
        yield return ("padded to 28 then X", uid.PadRight(28) + "X");
        yield return ("first 27 characters", uid[..Math.Min(27, uid.Length)]);
        yield return ("with wildcard", uid[..Math.Max(0, uid.Length - 1)] + "%");
    }
}
