using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Acuative.InsideEdge.IntegrationTests;

/// <summary>
/// Preservation check for the backend naming cleanup: renaming endpoint classes, handlers and endpoint names must not
/// change any mapped route pattern or HTTP method. The baseline lists "METHODS pattern" per mapped endpoint (sorted),
/// with route parameter names left out, so it does not depend on any C# identifier. To regenerate it deliberately, set INSIDEEDGE_UPDATE_ROUTE_BASELINE=1.
/// </summary>
[Collection(ApiCollection.Name)]
public sealed partial class RouteBaselineTests(ApiFactory factory)
{
    private const string BaselineFileName = "RouteBaseline.txt";

    [Fact]
    public void Mapped_routes_and_http_methods_match_the_baseline()
    {
        var actual = BuildRouteList();

        if (Environment.GetEnvironmentVariable("INSIDEEDGE_UPDATE_ROUTE_BASELINE") == "1")
        {
            File.WriteAllText(SourceBaselinePath(), actual, new UTF8Encoding(false));
        }

        var expected = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, BaselineFileName));

        Assert.Equal(Normalize(expected), Normalize(actual));
    }

    [Fact]
    public void Baseline_contains_the_vendor_type_and_warehouse_bin_routes()
    {
        var actual = BuildRouteList();

        Assert.Contains("GET /api/vendor-types", actual);
        Assert.Contains("GET /api/vendor-types/{}", actual);
        Assert.Contains("POST /api/vendor-types", actual);
        Assert.Contains("PUT /api/vendor-types/{}", actual);
        // Legacy code tables have no Delete (GenericMaintanceForm hides it); only the report tables delete rows.
        Assert.DoesNotContain("DELETE /api/vendor-types/{}", actual);
        Assert.Contains("DELETE /api/automated-reports/code-off/{:int}", actual);
        Assert.Contains("GET /api/warehouse-bins", actual);
        Assert.Contains("PUT /api/warehouse-bins/{:int}/{}/{:int:range(0,255)}/{}", actual);
        Assert.Contains("* /api/{**}", actual);
        Assert.Contains("GET /api/warehouse-bins/lookups/bin-locations", actual);
    }

    private string BuildRouteList()
    {
        var lines = factory.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Select(e =>
            {
                var methods = e.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods.Order(StringComparer.Ordinal).ToList() ?? [];
                var methodText = methods.Count == 0 ? "*" : string.Join(",", methods);
                return $"{methodText} /{WithoutParameterNames((e.RoutePattern.RawText ?? string.Empty).Trim('/'))}";
            })
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal);

        var sb = new StringBuilder();
        sb.AppendLine("# Mapped endpoint route baseline. Format: <HTTP methods> <route pattern>. Sorted; independent of C# identifiers.");
        foreach (var line in lines)
        {
            sb.AppendLine(line);
        }

        return sb.ToString();
    }

    /// <summary>
    /// "{whseId:int}" becomes "{:int}" and "{**path}" becomes "{**}": the URL a client calls, its constraints and catch-alls
    /// are kept, while route parameter names (C# handler parameter names, not visible in the URL) may be renamed.
    /// </summary>
    private static string WithoutParameterNames(string pattern) => ParameterName().Replace(pattern, "{$1");

    [GeneratedRegex(@"\{(\*{0,2})[^}:=?]+")]
    private static partial Regex ParameterName();

    private static string Normalize(string text) => text.Replace("\r\n", "\n").TrimEnd();

    private static string SourceBaselinePath([CallerFilePath] string callerFile = "") =>
        Path.Combine(Path.GetDirectoryName(callerFile)!, BaselineFileName);
}
