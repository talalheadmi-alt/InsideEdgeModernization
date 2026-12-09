namespace Acuative.InsideEdge.Application.Identity.Models;

public sealed record ClientInfo(string? IpAddress, string? UserAgent)
{
    public static ClientInfo Unknown { get; } = new(null, null);
}
