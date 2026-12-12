using System.Net;
using System.Text;

namespace Acuative.InsideEdge.UnitTests.Integrations;

/// <summary>
/// A carrier API stand-in: answers each request from the first route whose method and path prefix match, and keeps
/// every request with its body (read before the client disposes it) for the assertions.
/// </summary>
internal sealed class CarrierHandler : HttpMessageHandler
{
    private readonly List<(HttpMethod Method, string Path, Func<HttpResponseMessage> Respond)> _routes = [];

    public List<(HttpRequestMessage Request, string Body)> Requests { get; } = [];

    public CarrierHandler On(HttpMethod method, string path, Func<HttpResponseMessage> respond)
    {
        _routes.Add((method, path, respond));
        return this;
    }

    public CarrierHandler On(HttpMethod method, string path, HttpStatusCode status, string json) =>
        On(method, path, () => Json(status, json));

    public IEnumerable<HttpRequestMessage> To(string path) =>
        Requests.Where(r => r.Request.RequestUri!.AbsolutePath.StartsWith(path, StringComparison.Ordinal)).Select(r => r.Request);

    public static HttpResponseMessage Json(HttpStatusCode status, string json) =>
        new(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
        Requests.Add((request, body));
        var route = _routes.FirstOrDefault(r =>
            r.Method == request.Method && request.RequestUri!.AbsolutePath.StartsWith(r.Path, StringComparison.Ordinal));
        return route.Respond is null ? new HttpResponseMessage(HttpStatusCode.NotImplemented) : route.Respond();
    }
}

/// <summary>A clock the test moves forward, for token expiry.</summary>
internal sealed class MovingClock(DateTimeOffset now) : TimeProvider
{
    public DateTimeOffset Now { get; set; } = now;

    public override DateTimeOffset GetUtcNow() => Now;
}
