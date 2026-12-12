using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Infrastructure.Persistence;

public sealed class DatabaseOptions
{
    public const string SectionName = "Database";

    [Range(1, 3600)]
    public int CommandTimeoutSeconds { get; set; } = 60;

    [Range(0, 10)]
    public int MaxRetryCount { get; set; } = 3;

    /// <summary>
    /// The SQL Server compatibility level of the InsidEdge database (120 = SQL Server 2014). Below 130 EF Core
    /// must not translate list parameters with OPENJSON, which such a database rejects as a syntax error.
    /// </summary>
    [Range(100, 170)]
    public int CompatibilityLevel { get; set; } = 120;
}
