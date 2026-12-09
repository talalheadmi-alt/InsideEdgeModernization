using Acuative.InsideEdge.Application.Identity.Models;

namespace Acuative.InsideEdge.Application.Interfaces.Identity;

public interface ITokenService
{
    AccessToken CreateAccessToken(AuthenticatedUser user);

    IssuedRefreshToken CreateRefreshToken();

    string HashRefreshToken(string value);
}
