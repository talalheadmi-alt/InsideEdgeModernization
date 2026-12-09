namespace Acuative.InsideEdge.Caching;

public sealed class RedisSettings
{
    public string ConnectionString { get; set; } = string.Empty;
    public string InstanceName { get; set; } = "InsideEdge:";
}
