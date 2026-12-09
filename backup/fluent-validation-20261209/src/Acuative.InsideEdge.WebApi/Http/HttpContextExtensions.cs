using Acuative.InsideEdge.Application.Identity.Models;

namespace Acuative.InsideEdge.WebApi.Http;

internal static class HttpContextExtensions
{
    public static ClientInfo ToClientInfo(this HttpContext httpContext) =>
        new(httpContext.Connection.RemoteIpAddress?.ToString(), httpContext.Request.Headers.UserAgent.ToString());
}
