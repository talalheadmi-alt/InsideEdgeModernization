using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Acuative.InsideEdge.PerformanceTests;
using NBomber.Contracts;
using NBomber.Contracts.Stats;
using NBomber.CSharp;
using NBomber.Http.CSharp;

// Read-only load test of the API (every request is a GET), run by tools/perf/Run-LoadTest.ps1 against an API on this
// machine that uses the local copy of the database. One NBomber session per number of concurrent users, so the report
// shows how throughput and latency change as users are added. Exit code 1 when a level breaks the thresholds.

var settings = LoadSettings.FromEnvironment();
var token = TestToken.Create(settings.SigningKey, settings.EmployeeId, TimeSpan.FromHours(4));

using var handler = new SocketsHttpHandler
{
    PooledConnectionLifetime = TimeSpan.FromMinutes(5),
    MaxConnectionsPerServer = 1024,
    // The development certificate of the local API.
    SslOptions = { RemoteCertificateValidationCallback = (_, _, _, _) => true },
};
using var http = new HttpClient(handler) { BaseAddress = settings.BaseUrl, Timeout = TimeSpan.FromSeconds(30) };
http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

// What a user opens: sign-in landing (identity, menu, dashboard), setup grids, and searches typed into them.
string[] landing = ["/api/me", "/api/me/menu", "/api/dashboard"];
string[] grids =
[
    "/api/countries?page=1&pageSize=25", "/api/carriers?page=1&pageSize=25", "/api/departments?page=1&pageSize=25",
    "/api/bins?page=1&pageSize=25", "/api/billing-terms?page=1&pageSize=25", "/api/comment-types?page=1&pageSize=25",
    "/api/contact-types?page=1&pageSize=25", "/api/credit-card-types?page=1&pageSize=25",
    "/api/activity-types?page=1&pageSize=25", "/api/appointment-types?page=1&pageSize=25",
    "/api/employee-phone-numbers?page=1&pageSize=25", "/api/client-shipping-markup?page=1&pageSize=25",
];
string[] searches =
[
    "/api/countries?page=1&pageSize=25&search=un", "/api/carriers?page=1&pageSize=25&search=a",
    "/api/departments?page=1&pageSize=25&search=a", "/api/bins?page=3&pageSize=50&search=1",
];

Console.WriteLine($"Target {settings.BaseUrl} as employee {settings.EmployeeId}; users {string.Join(", ", settings.Users)}; {settings.StageDuration.TotalSeconds:0}s each.");
landing = await ReachableAsync(http, landing);
grids = await ReachableAsync(http, grids);
searches = await ReachableAsync(http, searches);
if (landing.Length == 0 && grids.Length == 0)
{
    Console.Error.WriteLine("No endpoint answered 200: is the API running, and does the employee have permissions?");
    return 2;
}

var summary = new List<string>
{
    "| Users | Scenario | Requests/s | p50 ms | p95 ms | p99 ms | Errors % |",
    "|---:|---|---:|---:|---:|---:|---:|",
};
var failed = false;

foreach (var users in settings.Users)
{
    var scenarios = new List<ScenarioProps>();
    if (landing.Length > 0) scenarios.Add(Browse("landing", landing, users, sequential: true));
    if (grids.Length > 0) scenarios.Add(Browse("setup-grids", grids, users, sequential: false));
    if (searches.Length > 0) scenarios.Add(Browse("grid-search", searches, users, sequential: false));

    var result = NBomberRunner
        .RegisterScenarios([.. scenarios])
        .WithTestSuite("InsideEdge")
        .WithTestName($"{users}-users")
        .WithReportFolder(Path.Combine(settings.ReportFolder, $"{users}-users"))
        .WithReportFormats(ReportFormat.Html, ReportFormat.Md, ReportFormat.Csv)
        .Run();

    foreach (var stats in result.ScenarioStats)
    {
        var total = stats.Ok.Request.Count + stats.Fail.Request.Count;
        var errors = total == 0 ? 0 : 100.0 * stats.Fail.Request.Count / total;
        var rps = stats.Ok.Request.RPS + stats.Fail.Request.RPS;
        summary.Add(string.Create(CultureInfo.InvariantCulture,
            $"| {users} | {stats.ScenarioName} | {rps:0} | {stats.Ok.Latency.Percent50:0} | {stats.Ok.Latency.Percent95:0} | {stats.Ok.Latency.Percent99:0} | {errors:0.00} |"));
        failed |= stats.Ok.Latency.Percent95 > settings.MaxP95Milliseconds || errors > settings.MaxErrorPercent;
    }
}

var report = new StringBuilder()
    .AppendLine(string.Create(CultureInfo.InvariantCulture,
        $"Thresholds: p95 <= {settings.MaxP95Milliseconds} ms and errors <= {settings.MaxErrorPercent}% at every level."))
    .AppendLine()
    .AppendJoin(Environment.NewLine, summary)
    .AppendLine()
    .ToString();
Directory.CreateDirectory(settings.ReportFolder);
await File.WriteAllTextAsync(Path.Combine(settings.ReportFolder, "summary.md"), report);
Console.WriteLine();
Console.WriteLine(report);
Console.WriteLine(failed ? "RESULT: a level broke the thresholds." : "RESULT: every level met the thresholds.");
return failed ? 1 : 0;

// Each virtual user loops: a landing user opens the pages in order, a grid user picks one at random.
ScenarioProps Browse(string name, string[] paths, int users, bool sequential) =>
    Scenario.Create(name, async context =>
        {
            if (!sequential)
            {
                var path = paths[Random.Shared.Next(paths.Length)];
                return await Http.Send(http, Http.CreateRequest("GET", path));
            }

            foreach (var path in paths)
            {
                var step = await Step.Run(path, context, async () => await Http.Send(http, Http.CreateRequest("GET", path)));
                if (step.IsError)
                {
                    return step;
                }
            }

            return Response.Ok();
        })
        .WithWarmUpDuration(settings.WarmUp)
        .WithLoadSimulations(
            Simulation.RampingConstant(copies: users, during: TimeSpan.FromSeconds(10)),
            Simulation.KeepConstant(copies: users, during: settings.StageDuration));

static async Task<string[]> ReachableAsync(HttpClient http, string[] paths)
{
    var reachable = new List<string>();
    foreach (var path in paths)
    {
        using var response = await http.GetAsync(path);
        if (response.StatusCode == HttpStatusCode.OK)
        {
            reachable.Add(path);
        }
        else
        {
            Console.WriteLine($"  left out {path}: {(int)response.StatusCode} {response.StatusCode}");
        }
    }

    return [.. reachable];
}
