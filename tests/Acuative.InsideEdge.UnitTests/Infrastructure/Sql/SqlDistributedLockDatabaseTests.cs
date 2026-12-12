using Acuative.InsideEdge.Infrastructure.Persistence;
using Microsoft.Extensions.Configuration;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>The Worker's job lock against a real SQL Server. sp_getapplock touches no table, so nothing is written.</summary>
[Collection(LocalDatabaseCollection.Name)]
public sealed class SqlDistributedLockDatabaseTests
{
    [LocalDatabaseFact]
    public async Task Only_one_holder_at_a_time_and_released_on_dispose()
    {
        var name = "test:" + Guid.NewGuid().ToString("N");
        var first = NewLock();
        var second = NewLock();

        var held = await first.TryAcquireAsync(name);
        Assert.NotNull(held);
        Assert.Null(await second.TryAcquireAsync(name));

        await held.DisposeAsync();

        await using var again = await second.TryAcquireAsync(name);
        Assert.NotNull(again);
    }

    [LocalDatabaseFact]
    public async Task Different_names_do_not_block_each_other()
    {
        var jobLock = NewLock();
        await using var a = await jobLock.TryAcquireAsync("test:a:" + Guid.NewGuid().ToString("N"));
        await using var b = await jobLock.TryAcquireAsync("test:b:" + Guid.NewGuid().ToString("N"));

        Assert.NotNull(a);
        Assert.NotNull(b);
    }

    private static SqlDistributedLock NewLock() => new(new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] = LocalDatabase.ConnectionString(),
        })
        .Build());
}
