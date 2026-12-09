using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Caching;

public sealed class CachingOptions
{
    public const string SectionName = "Caching";

    public CacheProvider Provider { get; set; } = CacheProvider.Memory;

    [Required]
    public string KeyPrefix { get; set; } = "insideedge:";

    [Range(1, 1440)]
    public int DefaultExpirationMinutes { get; set; } = 5;

    [Range(1, 1440)]
    public int LocalExpirationMinutes { get; set; } = 5;

    public RedisSettings Redis { get; set; } = new();
}
