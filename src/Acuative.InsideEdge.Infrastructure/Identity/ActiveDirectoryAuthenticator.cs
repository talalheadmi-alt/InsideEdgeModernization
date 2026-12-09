using System.DirectoryServices.Protocols;
using System.Net;
using Acuative.InsideEdge.Application.Identity.Models;
using Acuative.InsideEdge.Application.Interfaces.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Acuative.InsideEdge.Infrastructure.Identity;

public sealed class ActiveDirectoryAuthenticator(IOptions<ActiveDirectoryOptions> options, ILogger<ActiveDirectoryAuthenticator> logger)
    : IActiveDirectoryAuthenticator
{
    private const int InvalidCredentials = 49;

    public Task<DirectoryAuthenticationResult> AuthenticateAsync(string lanId, string password, CancellationToken ct = default)
    {
        var settings = options.Value;
        if (!settings.Enabled)
        {
            return Task.FromResult(DirectoryAuthenticationResult.Unavailable);
        }

        // An empty password would be an anonymous bind, which "succeeds" without checking anything.
        if (string.IsNullOrWhiteSpace(lanId) || string.IsNullOrEmpty(password))
        {
            return Task.FromResult(DirectoryAuthenticationResult.InvalidCredentials);
        }

        return Task.Run(() => Bind(settings, lanId, password), ct);
    }

    private DirectoryAuthenticationResult Bind(ActiveDirectoryOptions settings, string lanId, string password)
    {
        try
        {
            var server = string.IsNullOrWhiteSpace(settings.Server) ? settings.Domain : settings.Server;
            using var connection = new LdapConnection(
                new LdapDirectoryIdentifier(server, settings.Port),
                new NetworkCredential(lanId, password, settings.Domain),
                AuthType.Negotiate)
            {
                Timeout = TimeSpan.FromSeconds(settings.TimeoutSeconds)
            };

            connection.SessionOptions.ProtocolVersion = 3;
            if (settings.UseSsl)
            {
                connection.SessionOptions.SecureSocketLayer = true;
            }
            else if (OperatingSystem.IsWindows())
            {
                connection.SessionOptions.Signing = true;
                connection.SessionOptions.Sealing = true;
            }

            connection.Bind();
            return DirectoryAuthenticationResult.Success;
        }
        catch (LdapException ex) when (ex.ErrorCode == InvalidCredentials)
        {
            return DirectoryAuthenticationResult.InvalidCredentials;
        }
        catch (Exception ex) when (ex is LdapException or DirectoryException or PlatformNotSupportedException)
        {
            logger.LogError(ex, "Active Directory bind failed for a reason other than the credentials.");
            return DirectoryAuthenticationResult.Unavailable;
        }
    }
}
