namespace Acuative.InsideEdge.Application.Identity.Models;

public sealed record AccessToken(string Value, DateTime ExpiresAtUtc);
