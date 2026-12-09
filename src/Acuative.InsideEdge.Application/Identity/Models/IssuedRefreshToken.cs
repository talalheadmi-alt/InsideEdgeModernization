namespace Acuative.InsideEdge.Application.Identity.Models;

public sealed record IssuedRefreshToken(string Value, string Hash, DateTime ExpiresAtUtc);
