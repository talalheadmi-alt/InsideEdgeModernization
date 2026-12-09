using Acuative.InsideEdge.Application.Interfaces.Caching;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Options;

namespace Acuative.InsideEdge.Caching;

public sealed class HybridCacheService(HybridCache cache, IOptions<CachingOptions> options) : ICacheService
{
    private readonly CachingOptions _options = options.Value;

    public async Task<T> GetOrCreateAsync<T>(
        string key,
        Func<CancellationToken, Task<T>> factory,
        TimeSpan? expiration = null,
        IReadOnlyCollection<string>? tags = null,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(factory);

        return await cache.GetOrCreateAsync<Func<CancellationToken, Task<T>>, T>(
            Key(key),
            factory,
            static async (create, token) => await create(token),
            EntryOptions(expiration),
            Tags(tags),
            ct);
    }

    public async Task SetAsync<T>(
        string key,
        T value,
        TimeSpan? expiration = null,
        IReadOnlyCollection<string>? tags = null,
        CancellationToken ct = default) =>
        await cache.SetAsync(Key(key), value, EntryOptions(expiration), Tags(tags), ct);

    public async Task RemoveAsync(string key, CancellationToken ct = default) =>
        await cache.RemoveAsync(Key(key), ct);

    public async Task RemoveByTagAsync(string tag, CancellationToken ct = default) =>
        await cache.RemoveByTagAsync(Tag(tag), ct);

    private string Key(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        return _options.KeyPrefix + key;
    }

    private string Tag(string tag)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tag);
        return _options.KeyPrefix + tag;
    }

    private string[]? Tags(IReadOnlyCollection<string>? tags) => tags is null ? null : tags.Select(Tag).ToArray();

    private HybridCacheEntryOptions? EntryOptions(TimeSpan? expiration)
    {
        if (expiration is not { } duration)
        {
            return null;
        }

        var local = TimeSpan.FromMinutes(_options.LocalExpirationMinutes);
        return new HybridCacheEntryOptions
        {
            Expiration = duration,
            LocalCacheExpiration = duration < local ? duration : local
        };
    }
}
