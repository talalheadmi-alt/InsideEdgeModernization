using System.Globalization;

namespace Acuative.InsideEdge.PerformanceTests;

/// <summary>
/// The run's settings, from environment variables (tools/perf/Run-LoadTest.ps1 sets them). Only an API on this machine
/// is accepted: a load test must never reach a shared or production server.
/// </summary>
internal sealed record LoadSettings(
    Uri BaseUrl,
    string SigningKey,
    int EmployeeId,
    IReadOnlyList<int> Users,
    TimeSpan StageDuration,
    TimeSpan WarmUp,
    double MaxP95Milliseconds,
    double MaxErrorPercent,
    string ReportFolder)
{
    public static LoadSettings FromEnvironment()
    {
        var baseUrl = new Uri(Required("PERF_BASE_URL"));
        if (!baseUrl.IsLoopback)
        {
            throw new InvalidOperationException($"PERF_BASE_URL must be an API on this machine; '{baseUrl}' is refused.");
        }

        return new LoadSettings(
            baseUrl,
            Required("PERF_SIGNING_KEY"),
            int.Parse(Required("PERF_EMPLOYEE_ID"), CultureInfo.InvariantCulture),
            (Environment.GetEnvironmentVariable("PERF_USERS") ?? "25,50,100,200")
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(u => int.Parse(u, CultureInfo.InvariantCulture))
                .ToList(),
            TimeSpan.FromSeconds(Number("PERF_STAGE_SECONDS", 30)),
            TimeSpan.FromSeconds(Number("PERF_WARMUP_SECONDS", 10)),
            Number("PERF_MAX_P95_MS", 500),
            Number("PERF_MAX_ERROR_PERCENT", 1),
            Environment.GetEnvironmentVariable("PERF_REPORT_FOLDER") ?? "reports");
    }

    private static string Required(string name) =>
        Environment.GetEnvironmentVariable(name) is { Length: > 0 } value
            ? value
            : throw new InvalidOperationException($"Set {name}.");

    private static double Number(string name, double fallback) =>
        double.TryParse(Environment.GetEnvironmentVariable(name), NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ? value : fallback;
}
