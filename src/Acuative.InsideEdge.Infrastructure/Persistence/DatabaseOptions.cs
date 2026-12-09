using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Infrastructure.Persistence;

public sealed class DatabaseOptions
{
    public const string SectionName = "Database";

    [Range(1, 3600)]
    public int CommandTimeoutSeconds { get; set; } = 60;

    [Range(0, 10)]
    public int MaxRetryCount { get; set; } = 3;
}
