using Acuative.InsideEdge.Application.Identity.Models;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.Application.Identity;

public interface IAuthService
{
    Task<Result<AuthResponse>> LoginAsync(LoginRequest request, ClientInfo client, CancellationToken ct = default);

    Task<Result<AuthResponse>> RefreshAsync(RefreshTokenRequest request, ClientInfo client, CancellationToken ct = default);

    Task<Result> LogoutAsync(RefreshTokenRequest request, ClientInfo client, CancellationToken ct = default);

    /// <summary>Ends every login of the signed-in employee (all browsers and devices).</summary>
    Task<Result> LogoutAllAsync(ClientInfo client, CancellationToken ct = default);

    Task<Result<AuthResponse>> ChangePasswordAsync(ChangePasswordRequest request, ClientInfo client, CancellationToken ct = default);

    Task<Result> ForgotPasswordAsync(ForgotPasswordRequest request, ClientInfo client, CancellationToken ct = default);

    Task<Result<CurrentUserResponse>> GetCurrentUserAsync(CancellationToken ct = default);
}
