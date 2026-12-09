using Acuative.InsideEdge.Application.Identity.Models;

namespace Acuative.InsideEdge.Application.Interfaces.Identity;

public interface IActiveDirectoryAuthenticator
{
    Task<DirectoryAuthenticationResult> AuthenticateAsync(string lanId, string password, CancellationToken ct = default);
}
