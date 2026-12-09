using System.Buffers.Text;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Identity.Models;
using Acuative.InsideEdge.Application.Interfaces.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Acuative.InsideEdge.Infrastructure.Identity;

public sealed class JwtTokenService(IOptions<JwtOptions> options, TimeProvider timeProvider) : ITokenService
{
    private static readonly JsonWebTokenHandler Handler = new();

    public AccessToken CreateAccessToken(AuthenticatedUser user)
    {
        ArgumentNullException.ThrowIfNull(user);

        var settings = options.Value;
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var expires = now.AddMinutes(settings.AccessTokenMinutes);

        var claims = new Dictionary<string, object>
        {
            [JwtRegisteredClaimNames.Sub] = user.EmployeeId.ToString(CultureInfo.InvariantCulture),
            [JwtRegisteredClaimNames.Name] = user.DisplayName,
            [JwtRegisteredClaimNames.Jti] = Guid.NewGuid().ToString("N"),
            [InsideEdgeClaimTypes.AuthenticationMode] = user.AuthenticationMode.ToString()
        };

        if (!string.IsNullOrWhiteSpace(user.Email))
        {
            claims[JwtRegisteredClaimNames.Email] = user.Email;
        }

        if (user.PasswordChangeRequired)
        {
            claims[InsideEdgeClaimTypes.PasswordChangeRequired] = "true";
        }

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = settings.Issuer,
            Audience = settings.Audience,
            IssuedAt = now,
            NotBefore = now,
            Expires = expires,
            Claims = claims,
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.SigningKey)), SecurityAlgorithms.HmacSha256)
        };

        return new AccessToken(Handler.CreateToken(descriptor), expires);
    }

    public IssuedRefreshToken CreateRefreshToken()
    {
        var value = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(64));
        var expires = timeProvider.GetUtcNow().UtcDateTime.AddHours(options.Value.RefreshTokenHours);
        return new IssuedRefreshToken(value, HashRefreshToken(value), expires);
    }

    public string HashRefreshToken(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
    }
}
