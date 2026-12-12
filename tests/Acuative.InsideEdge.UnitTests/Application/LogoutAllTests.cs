using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Identity.Models;
using Acuative.InsideEdge.Domain.Identity;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Acuative.InsideEdge.UnitTests.Application;

public sealed class LogoutAllTests
{
    private static RefreshToken Token(int employeeId) =>
        new(employeeId, Guid.NewGuid().ToString("N"), Guid.NewGuid(), AuthenticationMode.InsidEdge, false,
            DateTime.UtcNow, DateTime.UtcNow.AddHours(10), "10.0.0.1");

    private static AuthService Create(FakeUnitOfWork unitOfWork, int? employeeId) =>
        new(
            accounts: null!,
            passwordVerifier: null!,
            passwordCipher: null!,
            activeDirectory: null!,
            tokens: null!,
            unitOfWork: unitOfWork,
            permissions: null!,
            passwordGenerator: null!,
            emailSender: null!,
            currentUser: new FakeCurrentUser(employeeId),
            cache: null!,
            options: Options.Create(new LoginOptions()),
            timeProvider: TimeProvider.System,
            logger: NullLogger<AuthService>.Instance);

    [Fact]
    public async Task Revokes_every_active_token_of_the_caller_and_no_others()
    {
        var unitOfWork = new FakeUnitOfWork();
        var tokens = unitOfWork.Set<RefreshToken>();
        var mine = new[] { Token(7), Token(7) };
        var theirs = Token(8);
        tokens.Items.AddRange([.. mine, theirs]);

        var result = await Create(unitOfWork, 7).LogoutAllAsync(ClientInfo.Unknown);

        Assert.True(result.IsSuccess);
        Assert.All(mine, token => Assert.True(token.IsRevoked));
        Assert.Equal("Logout all", mine[0].RevokedReason);
        Assert.False(theirs.IsRevoked);
        Assert.Equal(1, unitOfWork.Saves);
    }

    [Fact]
    public async Task Requires_a_signed_in_employee()
    {
        var result = await Create(new FakeUnitOfWork(), null).LogoutAllAsync(ClientInfo.Unknown);
        Assert.Equal(AuthErrors.NotAuthenticated, result.Error);
    }
}
