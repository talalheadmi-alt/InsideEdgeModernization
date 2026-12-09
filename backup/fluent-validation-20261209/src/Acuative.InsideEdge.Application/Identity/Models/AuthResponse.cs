namespace Acuative.InsideEdge.Application.Identity.Models;

public sealed record AuthResponse(
    string AccessToken,
    DateTime AccessTokenExpiresAtUtc,
    string RefreshToken,
    DateTime RefreshTokenExpiresAtUtc,
    AuthenticatedUser User,
    PasswordInfo? Password);
