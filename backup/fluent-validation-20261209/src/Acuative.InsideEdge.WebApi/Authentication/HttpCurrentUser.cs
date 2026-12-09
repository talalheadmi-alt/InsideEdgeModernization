using System.Globalization;
using System.Security.Claims;
using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Interfaces.Identity;
using Acuative.InsideEdge.Domain.Identity;
using Microsoft.IdentityModel.JsonWebTokens;

namespace Acuative.InsideEdge.WebApi.Authentication;

internal sealed class HttpCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    private ClaimsPrincipal? User => accessor.HttpContext?.User;

    public int? EmployeeId =>
        int.TryParse(User?.FindFirstValue(JwtRegisteredClaimNames.Sub), NumberStyles.None, CultureInfo.InvariantCulture, out var id) ? id : null;

    public AuthenticationMode? AuthenticationMode =>
        Enum.TryParse<AuthenticationMode>(User?.FindFirstValue(InsideEdgeClaimTypes.AuthenticationMode), out var mode) ? mode : null;

    public string? IpAddress => accessor.HttpContext?.Connection.RemoteIpAddress?.ToString();
}
