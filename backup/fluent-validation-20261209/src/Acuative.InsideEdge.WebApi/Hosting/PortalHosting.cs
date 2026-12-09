using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Net.Http.Headers;

namespace Acuative.InsideEdge.WebApi.Hosting;

/// <summary>
/// Serves the Angular portal (the build published to wwwroot) from the API host: security headers, static files
/// with cache rules, deep links answered with index.html, and 404s for unknown API routes and missing files.
/// </summary>
internal static partial class PortalHosting
{
    /// <summary>Angular injects component styles at run time ('unsafe-inline' styles); the Outfit font comes from Google Fonts.</summary>
    public const string ContentSecurityPolicy =
        "default-src 'self'; script-src 'self'; style-src 'self' 'unsafe-inline' https://fonts.googleapis.com; " +
        "font-src 'self' https://fonts.gstatic.com data:; img-src 'self' data:; connect-src 'self'; " +
        "frame-ancestors 'none'; base-uri 'self'; form-action 'self'; object-src 'none'";

    public const string IndexFile = "index.html";
    public const string NoCache = "no-cache";
    public const string Immutable = "public, max-age=31536000, immutable";

    /// <summary>Names produced by Angular output hashing, for example "main-5ZP3SVJ2.js" or "styles-ABCD1234.css".</summary>
    [GeneratedRegex(@"-[A-Z0-9]{8}\.(?:js|mjs|css)$", RegexOptions.CultureInvariant)]
    private static partial Regex HashedAssetName();

    /// <summary>index.html is always revalidated (it names the current bundles); hashed bundles never change.</summary>
    public static string? CacheControlFor(string fileName) =>
        string.Equals(fileName, IndexFile, StringComparison.OrdinalIgnoreCase) ? NoCache
        : HashedAssetName().IsMatch(fileName) ? Immutable
        : null;

    /// <summary>Adds the security headers to every response. Swagger UI (inline scripts) gets no CSP.</summary>
    public static IApplicationBuilder UseSecurityHeaders(this IApplicationBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        return app.Use((context, next) =>
        {
            // OnStarting: the headers survive the exception handler, which clears the response before writing the error.
            context.Response.OnStarting(() =>
            {
                var headers = context.Response.Headers;
                headers[HeaderNames.XContentTypeOptions] = "nosniff";
                headers[HeaderNames.XFrameOptions] = "DENY";
                headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
                if (!context.Request.Path.StartsWithSegments("/swagger", StringComparison.OrdinalIgnoreCase))
                {
                    headers[HeaderNames.ContentSecurityPolicy] = ContentSecurityPolicy;
                }

                return Task.CompletedTask;
            });

            return next(context);
        });
    }

    /// <summary>The portal's files are public: call this before routing and authorization.</summary>
    public static IApplicationBuilder UsePortalFiles(this IApplicationBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        app.UseDefaultFiles();
        return app.UseStaticFiles(CreateStaticFileOptions());
    }

    public static IEndpointRouteBuilder MapPortal(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        // Unknown API routes are API errors, never the portal page.
        endpoints.MapFallback("/api/{**path}", ApiRouteNotFound).AllowAnonymous().ExcludeFromDescription();

        // A missing file (for example a bundle of an older build) is a 404, not the portal page.
        endpoints.MapFallback("{*path:file}", () => Results.NotFound()).AllowAnonymous().ExcludeFromDescription();

        // Deep links such as /setup/countries load the portal, which then routes in the browser.
        endpoints.MapFallbackToFile(IndexFile, CreateStaticFileOptions()).AllowAnonymous();

        return endpoints;
    }

    private static ProblemHttpResult ApiRouteNotFound() =>
        TypedResults.Problem(
            detail: "The requested API endpoint does not exist.",
            statusCode: StatusCodes.Status404NotFound,
            extensions: new Dictionary<string, object?> { ["code"] = "api.not_found" });

    private static StaticFileOptions CreateStaticFileOptions() => new()
    {
        OnPrepareResponse = context =>
        {
            if (CacheControlFor(context.File.Name) is { } cacheControl)
            {
                context.Context.Response.Headers.CacheControl = cacheControl;
            }
        }
    };
}
