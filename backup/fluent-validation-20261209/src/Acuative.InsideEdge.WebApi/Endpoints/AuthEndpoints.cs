using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Identity.Models;
using Acuative.InsideEdge.WebApi.Authorization;
using Acuative.InsideEdge.WebApi.Configuration;
using Acuative.InsideEdge.WebApi.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Acuative.InsideEdge.WebApi.Endpoints;

internal sealed class AuthEndpoints : IEndpointGroup
{
    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auth")
            .WithTags("Authentication");

        group.MapPost("login", LoginAsync)
            .WithName("Login")
            .WithSummary("Sign in with an employee id (InsidEdge mode) or a LAN id (Windows mode).")
            .AllowAnonymous()
            .RequireRateLimiting(ApiServiceCollectionExtensions.AuthenticationRateLimit)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        group.MapPost("refresh", RefreshAsync)
            .WithName("RefreshToken")
            .WithSummary("Exchange a refresh token for new tokens. Each refresh token works once.")
            .AllowAnonymous()
            .RequireRateLimiting(ApiServiceCollectionExtensions.AuthenticationRateLimit)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapPost("logout", LogoutAsync)
            .WithName("Logout")
            .WithSummary("End the session that the refresh token belongs to.")
            .AllowAnonymous();

        group.MapPost("logout-all", LogoutAllAsync)
            .WithName("LogoutAll")
            .WithSummary("End every login of the signed-in user (all browsers). Access tokens already issued expire within 15 minutes.")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapPost("change-password", ChangePasswordAsync)
            .WithName("ChangePassword")
            .WithSummary("Change the signed-in user's password. Allowed while a password change is pending.")
            .RequireAuthorization(AuthorizationPolicies.PasswordChange)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapPost("forgot-password", ForgotPasswordAsync)
            .WithName("ForgotPassword")
            .WithSummary("Email a temporary password. The response is the same whether or not the employee exists.")
            .AllowAnonymous()
            .RequireRateLimiting(ApiServiceCollectionExtensions.AuthenticationRateLimit)
            .ProducesValidationProblem();
    }

    private static async Task<Results<Ok<AuthResponse>, ProblemHttpResult>> LoginAsync(
        LoginRequest request, HttpContext httpContext, IAuthService authService, CancellationToken ct) =>
        (await authService.LoginAsync(request, httpContext.ToClientInfo(), ct)).ToOk();

    private static async Task<Results<Ok<AuthResponse>, ProblemHttpResult>> RefreshAsync(
        RefreshTokenRequest request, HttpContext httpContext, IAuthService authService, CancellationToken ct) =>
        (await authService.RefreshAsync(request, httpContext.ToClientInfo(), ct)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> LogoutAsync(
        RefreshTokenRequest request, HttpContext httpContext, IAuthService authService, CancellationToken ct) =>
        (await authService.LogoutAsync(request, httpContext.ToClientInfo(), ct)).ToNoContent();

    private static async Task<Results<NoContent, ProblemHttpResult>> LogoutAllAsync(
        HttpContext httpContext, IAuthService authService, CancellationToken ct) =>
        (await authService.LogoutAllAsync(httpContext.ToClientInfo(), ct)).ToNoContent();

    private static async Task<Results<Ok<AuthResponse>, ProblemHttpResult>> ChangePasswordAsync(
        ChangePasswordRequest request, HttpContext httpContext, IAuthService authService, CancellationToken ct) =>
        (await authService.ChangePasswordAsync(request, httpContext.ToClientInfo(), ct)).ToOk();

    private static async Task<Results<Accepted, ProblemHttpResult>> ForgotPasswordAsync(
        ForgotPasswordRequest request, HttpContext httpContext, IAuthService authService, CancellationToken ct) =>
        (await authService.ForgotPasswordAsync(request, httpContext.ToClientInfo(), ct)).ToAccepted();
}
