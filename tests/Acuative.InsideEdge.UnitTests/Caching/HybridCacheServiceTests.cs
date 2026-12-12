using Acuative.InsideEdge.Application.Identity.Models;
using Acuative.InsideEdge.Application.Interfaces.Caching;
using Acuative.InsideEdge.Caching;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Acuative.InsideEdge.UnitTests.Caching;

/// <summary>The cache service over the in-memory HybridCache, as AddInsideEdgeCaching registers it.</summary>
public sealed class HybridCacheServiceTests : IDisposable
{
    private readonly ServiceProvider _provider;
    private readonly ICacheService _cache;

    public HybridCacheServiceTests()
    {
        _provider = Provider(new Dictionary<string, string?>());
        _cache = _provider.GetRequiredService<ICacheService>();
    }

    public void Dispose() => _provider.Dispose();

    [Fact]
    public async Task The_factory_runs_once_and_later_reads_come_from_the_cache()
    {
        var calls = 0;

        var first = await _cache.GetOrCreateAsync("menus:1", _ => Task.FromResult(++calls));
        var second = await _cache.GetOrCreateAsync("menus:1", _ => Task.FromResult(++calls));

        Assert.Equal((1, 1, 1), (first, second, calls));
    }

    [Fact]
    public async Task Cached_permissions_are_reused_instead_of_deserialized_on_every_request()
    {
        var first = await _cache.GetOrCreateAsync("permissions:1", _ => Task.FromResult(new UserPermissions([], [])));
        var second = await _cache.GetOrCreateAsync("permissions:1", _ => Task.FromResult(UserPermissions.Empty));

        Assert.Same(first, second);
    }

    [Fact]
    public async Task Mutable_values_are_copied_so_a_caller_cannot_change_the_cached_entry()
    {
        var first = await _cache.GetOrCreateAsync("list", _ => Task.FromResult(new List<int> { 1 }));
        first.Add(2);

        Assert.Equal([1], await _cache.GetOrCreateAsync("list", _ => Task.FromResult(new List<int>())));
    }

    [Fact]
    public async Task Concurrent_misses_on_one_key_run_the_factory_once()
    {
        var calls = 0;
        var gate = new TaskCompletionSource();

        var readers = Enumerable.Range(0, 20)
            .Select(_ => _cache.GetOrCreateAsync("permissions:7", async _ =>
            {
                Interlocked.Increment(ref calls);
                await gate.Task;
                return "loaded";
            }))
            .ToList();
        gate.SetResult();
        var values = await Task.WhenAll(readers);

        Assert.All(values, v => Assert.Equal("loaded", v));
        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task Set_replaces_the_value_and_remove_forgets_it()
    {
        await _cache.SetAsync("key", "set");
        Assert.Equal("set", await _cache.GetOrCreateAsync("key", _ => Task.FromResult("factory")));

        await _cache.RemoveAsync("key");

        Assert.Equal("factory", await _cache.GetOrCreateAsync("key", _ => Task.FromResult("factory")));
    }

    [Fact]
    public async Task Remove_by_tag_forgets_only_the_tagged_entries()
    {
        await _cache.SetAsync("a", "A", tags: ["employee:5"]);
        await _cache.SetAsync("b", "B", tags: ["employee:6"]);

        await _cache.RemoveByTagAsync("employee:5");

        Assert.Equal("new", await _cache.GetOrCreateAsync("a", _ => Task.FromResult("new")));
        Assert.Equal("B", await _cache.GetOrCreateAsync("b", _ => Task.FromResult("new")));
    }

    [Fact]
    public async Task An_entry_with_a_short_expiration_is_created_again()
    {
        var calls = 0;

        await _cache.GetOrCreateAsync("short", _ => Task.FromResult(++calls), TimeSpan.FromMilliseconds(50));
        await Task.Delay(250);
        await _cache.GetOrCreateAsync("short", _ => Task.FromResult(++calls), TimeSpan.FromMilliseconds(50));

        Assert.Equal(2, calls);
    }

    [Fact]
    public async Task A_failing_factory_caches_nothing()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _cache.GetOrCreateAsync<string>("boom", _ => throw new InvalidOperationException("db down")));

        Assert.Equal("ok", await _cache.GetOrCreateAsync("boom", _ => Task.FromResult("ok")));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public async Task Blank_keys_and_tags_are_refused(string blank)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _cache.GetOrCreateAsync(blank, _ => Task.FromResult(1)));
        await Assert.ThrowsAsync<ArgumentException>(() => _cache.SetAsync(blank, 1));
        await Assert.ThrowsAsync<ArgumentException>(() => _cache.RemoveByTagAsync(blank));
        await Assert.ThrowsAsync<ArgumentException>(() => _cache.SetAsync("ok", 1, tags: [blank]));
    }

    [Fact]
    public async Task A_null_factory_is_refused() =>
        await Assert.ThrowsAsync<ArgumentNullException>(() => _cache.GetOrCreateAsync<int>("key", null!));

    [Fact]
    public async Task Services_with_different_prefixes_do_not_share_entries()
    {
        using var other = Provider(new Dictionary<string, string?> { ["Caching:KeyPrefix"] = "other:" });
        var otherCache = other.GetRequiredService<ICacheService>();

        await _cache.SetAsync("shared", "default prefix");

        Assert.Equal("default prefix", await _cache.GetOrCreateAsync("shared", _ => Task.FromResult("x")));
        Assert.Equal("x", await otherCache.GetOrCreateAsync("shared", _ => Task.FromResult("x")));
    }

    [Fact]
    public void Redis_without_a_connection_string_fails_validation()
    {
        using var provider = Provider(new Dictionary<string, string?> { ["Caching:Provider"] = "Redis" });

        var error = Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IOptions<CachingOptions>>().Value);

        Assert.Contains("Caching:Redis:ConnectionString is required", error.Message);
    }

    private static ServiceProvider Provider(Dictionary<string, string?> settings)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        var services = new ServiceCollection().AddSingleton<IConfiguration>(configuration);
        services.AddInsideEdgeCaching(configuration);
        return services.BuildServiceProvider();
    }
}
