using Acuative.InsideEdge.Application.Interfaces.Caching;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Caching.StackExchangeRedis;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Acuative.InsideEdge.Caching;

public static class DependencyInjection
{
    public static IServiceCollection AddInsideEdgeCaching(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddOptions<CachingOptions>()
            .BindConfiguration(CachingOptions.SectionName)
            .ValidateDataAnnotations()
            .Validate(
                o => o.Provider != CacheProvider.Redis || !string.IsNullOrWhiteSpace(o.Redis.ConnectionString),
                "Caching:Redis:ConnectionString is required when Caching:Provider is Redis.")
            .ValidateOnStart();

        var settings = configuration.GetSection(CachingOptions.SectionName).Get<CachingOptions>() ?? new CachingOptions();

        services.AddMemoryCache();

        if (settings.Provider == CacheProvider.Redis)
        {
            services.AddStackExchangeRedisCache(_ => { });
            services.AddOptions<RedisCacheOptions>().Configure<IOptions<CachingOptions>>((redis, caching) =>
            {
                redis.Configuration = caching.Value.Redis.ConnectionString;
                redis.InstanceName = caching.Value.Redis.InstanceName;
            });
            services.AddHealthChecks().AddCheck<RedisHealthCheck>("redis");
        }

        services.AddHybridCache(hybrid => hybrid.DefaultEntryOptions = new HybridCacheEntryOptions
        {
            Expiration = TimeSpan.FromMinutes(settings.DefaultExpirationMinutes),
            LocalCacheExpiration = TimeSpan.FromMinutes(settings.LocalExpirationMinutes)
        });

        services.AddSingleton<ICacheService, HybridCacheService>();
        return services;
    }
}
