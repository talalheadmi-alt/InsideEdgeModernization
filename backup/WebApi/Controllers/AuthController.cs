using InsideEdge.Application.Identity;
using InsideEdge.Application.Identity.Models;
using InsideEdge.WebApi.Authorization;
using InsideEdge.WebApi.Configuration;
using InsideEdge.WebApi.Http;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace InsideEdge.WebApi.Controllers;

[Route("api/auth")]
[Tags("Authentication")]
public sealed class AuthController(IAuthService authService) : ApiControllerBase
{
    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting(ApiServiceCollectionExtensions.AuthenticationRateLimit)]
    [EndpointSummary("Sign in with an employee id (InsidEdge mode) or a LAN id (Windows mode).")]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable, ProblemJson)]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken ct) =>
        ToActionResult(await authService.LoginAsync(request, HttpContext.ToClientInfo(), ct));

    [HttpPost("refresh")]
    [AllowAnonymous]
    [EnableRateLimiting(ApiServiceCollectionExtensions.AuthenticationRateLimit)]
    [EndpointSummary("Exchange a refresh token for new tokens. Each refresh token works once.")]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
    public async Task<IActionResult> Refresh(RefreshTokenRequest request, CancellationToken ct) =>
        ToActionResult(await authService.RefreshAsync(request, HttpContext.ToClientInfo(), ct));

    [HttpPost("logout")]
    [AllowAnonymous]
    [EndpointSummary("End the session that the refresh token belongs to.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout(RefreshTokenRequest request, CancellationToken ct) =>
        ToNoContentResult(await authService.LogoutAsync(request, HttpContext.ToClientInfo(), ct));

    [HttpPost("change-password")]
    [Authorize(Policy = AuthorizationPolicies.PasswordChange)]
    [EndpointSummary("Change the signed-in user's password. Allowed while a password change is pending.")]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request, CancellationToken ct) =>
        ToActionResult(await authService.ChangePasswordAsync(request, HttpContext.ToClientInfo(), ct));

    [HttpPost("forgot-password")]
    [AllowAnonymous]
    [EnableRateLimiting(ApiServiceCollectionExtensions.AuthenticationRateLimit)]
    [EndpointSummary("Email a temporary password. The response is the same whether or not the employee exists.")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordRequest request, CancellationToken ct)
    {
        var result = await authService.ForgotPasswordAsync(request, HttpContext.ToClientInfo(), ct);
        return result.IsSuccess ? Accepted() : ErrorResult(result.Error);
    }
}
