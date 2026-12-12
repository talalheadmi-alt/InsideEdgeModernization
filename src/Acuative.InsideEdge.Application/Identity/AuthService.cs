using System.ComponentModel;
using System.Globalization;
using Acuative.InsideEdge.Application.Common.Exceptions;
using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Identity.Models;
using Acuative.InsideEdge.Application.Interfaces.Caching;
using Acuative.InsideEdge.Application.Interfaces.Identity;
using Acuative.InsideEdge.Application.Interfaces.Notifications;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.SharedKernel.Results;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Acuative.InsideEdge.Application.Identity;

public sealed class AuthService(
    IEmployeeAccountRepository accounts,
    LegacyPasswordVerifier passwordVerifier,
    IPasswordCipher passwordCipher,
    IActiveDirectoryAuthenticator activeDirectory,
    ITokenService tokens,
    IUnitOfWork unitOfWork,
    IPermissionService permissions,
    IPasswordGenerator passwordGenerator,
    IEmailSender emailSender,
    ICurrentUser currentUser,
    ICacheService cache,
    IOptions<LoginOptions> options,
    TimeProvider timeProvider,
    ILogger<AuthService> logger) : IAuthService
{
    /// <summary>
    /// How long the previous login shown for /api/me is kept. Legacy reads it once at sign-in; without the cache every
    /// call sorts all of the employee's emp_login_activity rows (thousands for frequent users).
    /// </summary>
    public static readonly TimeSpan PreviousLoginCacheDuration = TimeSpan.FromMinutes(5);

    private readonly LoginOptions _options = options.Value;

    private IGenericRepository<RefreshToken> RefreshTokens => unitOfWork.Repository<RefreshToken>();

    public async Task<Result<AuthResponse>> LoginAsync(LoginRequest request, ClientInfo client, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (ObjectValidator.Validate(request) is { } invalid)
        {
            return invalid;
        }

        return request.Mode switch
        {
            AuthenticationMode.InsidEdge => await LoginWithInsidEdgePasswordAsync(request, client, ct),
            AuthenticationMode.Windows => await LoginWithWindowsAsync(request, client, ct),
            _ => AuthErrors.InvalidCredentials
        };
    }

    public async Task<Result<AuthResponse>> RefreshAsync(RefreshTokenRequest request, ClientInfo client, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (ObjectValidator.Validate(request) is { } invalid)
        {
            return invalid;
        }

        var now = UtcNow;
        var hash = tokens.HashRefreshToken(request.RefreshToken);
        var stored = await RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == hash, ct);
        if (stored is null)
        {
            return AuthErrors.InvalidRefreshToken;
        }

        var familyId = stored.FamilyId;
        if (stored.IsRevoked)
        {
            // A rotated token was used again: it may have been stolen, so end the whole login.
            logger.LogWarning("Reuse of a revoked refresh token for employee {EmployeeId}; revoking token family {FamilyId}.", stored.EmployeeId, familyId);
            await RevokeAsync(t => t.FamilyId == familyId && t.RevokedAtUtc == null, client, "Reuse of a revoked refresh token", ct);
            return AuthErrors.InvalidRefreshToken;
        }

        if (!stored.IsActive(now))
        {
            return AuthErrors.InvalidRefreshToken;
        }

        var account = await accounts.FindActiveByIdAsync(stored.EmployeeId, ct);
        if (account is null)
        {
            await RevokeAsync(t => t.FamilyId == familyId && t.RevokedAtUtc == null, client, "Employee is no longer active", ct);
            return AuthErrors.InvalidRefreshToken;
        }

        var user = ToUser(account, stored.AuthenticationMode, stored.PasswordChangeRequired);
        var next = tokens.CreateRefreshToken();
        stored.Revoke(now, client.IpAddress, "Rotated", next.Hash);
        await RefreshTokens.AddAsync(NewRefreshToken(user, next, stored.FamilyId, client, now), ct);

        try
        {
            await unitOfWork.SaveChangesAsync(ct);
        }
        catch (ConcurrencyConflictException)
        {
            // Another request rotated the same token first.
            return AuthErrors.InvalidRefreshToken;
        }

        var access = tokens.CreateAccessToken(user);
        return new AuthResponse(access.Value, access.ExpiresAtUtc, next.Value, next.ExpiresAtUtc, user, Password: null);
    }

    public async Task<Result> LogoutAsync(RefreshTokenRequest request, ClientInfo client, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            return Result.Success();
        }

        var hash = tokens.HashRefreshToken(request.RefreshToken);
        var stored = await RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == hash, ct);
        if (stored is not null)
        {
            var familyId = stored.FamilyId;
            await RevokeAsync(t => t.FamilyId == familyId && t.RevokedAtUtc == null, client, "Logout", ct);
        }

        return Result.Success();
    }

    public async Task<Result> LogoutAllAsync(ClientInfo client, CancellationToken ct = default)
    {
        if (currentUser.EmployeeId is not { } employeeId)
        {
            return AuthErrors.NotAuthenticated;
        }

        await RevokeAsync(t => t.EmployeeId == employeeId && t.RevokedAtUtc == null, client, "Logout all", ct);
        logger.LogInformation("Employee {EmployeeId} signed out of all devices.", employeeId);
        return Result.Success();
    }

    public async Task<Result<AuthResponse>> ChangePasswordAsync(ChangePasswordRequest request, ClientInfo client, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (currentUser.EmployeeId is not { } employeeId)
        {
            return AuthErrors.NotAuthenticated;
        }

        if (ObjectValidator.Validate(request) is { } invalid)
        {
            return invalid;
        }

        var account = await accounts.FindActiveByIdAsync(employeeId, ct);
        var credentials = account is null ? null : await accounts.GetCredentialsAsync(employeeId, ct);
        if (account is null || credentials is null)
        {
            return AuthErrors.NotAuthenticated;
        }

        var now = await accounts.GetDatabaseTimeAsync(ct);
        var check = passwordVerifier.Check(request.CurrentPassword.Trim(), credentials, now);
        if (!check.Matched)
        {
            await accounts.AddLoginActivityAsync(
                LoginActivity.PasswordChangeFailed(employeeId, client.IpAddress, LoginActivity.WrongCurrentPasswordComment), ct);
            return AuthErrors.CurrentPasswordIncorrect;
        }

        var newPassword = request.NewPassword.Trim();
        if (!PasswordComplexityPolicy.IsSatisfiedBy(newPassword))
        {
            return AuthErrors.PasswordTooWeak;
        }

        var newCipher = passwordCipher.Encrypt(newPassword);
        var ruleViolation = await accounts.CheckPasswordRulesAsync(PasswordRuleCheck.Change, employeeId, newCipher, ct);
        if (!string.IsNullOrWhiteSpace(ruleViolation))
        {
            return AuthErrors.PasswordRule(ruleViolation.Trim());
        }

        var updated = false;
        await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            updated = await accounts.UpdatePasswordAsync(LegacyPasswordUpdate.Change, employeeId, newCipher, _options.ChangedPasswordLifetime, token);
            if (updated)
            {
                await accounts.AddLoginActivityAsync(LoginActivity.PasswordChanged(employeeId, client.IpAddress, newCipher), token);
            }
        }, ct: ct);

        if (!updated)
        {
            return AuthErrors.PasswordUpdateFailed;
        }

        logger.LogInformation("Employee {EmployeeId} changed the password.", employeeId);

        // End every other session, then continue with a normal (unrestricted) login.
        await RevokeAsync(t => t.EmployeeId == employeeId && t.RevokedAtUtc == null, client, "Password changed", ct);

        var refreshed = await accounts.GetCredentialsAsync(employeeId, ct);
        var status = PasswordExpiryPolicy.Evaluate(
            PasswordKind.Regular, refreshed?.PasswordExpiresAt, await accounts.GetDatabaseTimeAsync(ct), _options.RegularPasswordPromptDays);

        var mode = currentUser.AuthenticationMode ?? AuthenticationMode.InsidEdge;
        return await IssueTokensAsync(ToUser(account, mode, passwordChangeRequired: false), status, client, ct);
    }

    public async Task<Result> ForgotPasswordAsync(ForgotPasswordRequest request, ClientInfo client, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (ObjectValidator.Validate(request) is { } invalid)
        {
            return invalid;
        }

        var employeeId = request.EmployeeId;
        var account = await accounts.FindActiveByIdAsync(employeeId, ct);
        if (account is null || string.IsNullOrWhiteSpace(account.Email))
        {
            logger.LogInformation("Forgot password ignored for employee {EmployeeId}: no active account with an email address.", employeeId);
            return Result.Success();
        }

        var ruleViolation = await accounts.CheckPasswordRulesAsync(PasswordRuleCheck.ForgotPassword, employeeId, null, ct);
        if (!string.IsNullOrWhiteSpace(ruleViolation))
        {
            logger.LogInformation("Forgot password ignored for employee {EmployeeId}: {Reason}", employeeId, ruleViolation.Trim());
            return Result.Success();
        }

        var temporaryPassword = passwordGenerator.GenerateTemporaryPassword();
        var temporaryCipher = passwordCipher.Encrypt(temporaryPassword);

        var updated = false;
        await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            updated = await accounts.UpdatePasswordAsync(LegacyPasswordUpdate.ForgotPassword, employeeId, temporaryCipher, _options.TemporaryPasswordLifetime, token);
            if (updated)
            {
                await accounts.AddLoginActivityAsync(LoginActivity.ForgotPasswordRequested(employeeId, client.IpAddress), token);
            }
        }, ct: ct);

        if (!updated)
        {
            return Result.Success();
        }

        try
        {
            await emailSender.SendAsync(TemporaryPasswordEmail.Build(account.Email, account.DisplayName, temporaryPassword, _options.TemporaryPasswordLifetime), ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // The temporary password is saved but could not be delivered; the regular password still works.
            logger.LogError(ex, "The temporary password email for employee {EmployeeId} could not be sent.", employeeId);
        }

        return Result.Success();
    }

    public async Task<Result<CurrentUserResponse>> GetCurrentUserAsync(CancellationToken ct = default)
    {
        if (currentUser.EmployeeId is not { } employeeId)
        {
            return AuthErrors.NotAuthenticated;
        }

        var account = await accounts.FindActiveByIdAsync(employeeId, ct);
        if (account is null)
        {
            return AuthErrors.NotAuthenticated;
        }

        var userPermissions = await permissions.GetAsync(employeeId, ct);
        var previousLogin = (await cache.GetOrCreateAsync(
            PreviousLoginCacheKey(employeeId),
            async token => new CachedPreviousLogin(await accounts.GetPreviousLoginAsync(employeeId, token)),
            PreviousLoginCacheDuration,
            ct: ct)).Entry;
        var user = ToUser(account, currentUser.AuthenticationMode ?? AuthenticationMode.InsidEdge, passwordChangeRequired: false);

        return new CurrentUserResponse(user, previousLogin?.LoggedInAt, previousLogin?.IpAddress, userPermissions.Menus, userPermissions.Operations);
    }

    private async Task<Result<AuthResponse>> LoginWithInsidEdgePasswordAsync(LoginRequest request, ClientInfo client, CancellationToken ct)
    {
        if (!int.TryParse(request.UserName.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var employeeId) || employeeId <= 0)
        {
            return AuthErrors.InvalidCredentials;
        }

        var account = await accounts.FindActiveByIdAsync(employeeId, ct);
        if (account is null)
        {
            return AuthErrors.InvalidCredentials;
        }

        if (await IsLockedOutAsync(employeeId, ct))
        {
            return AuthErrors.LockedOut(_options.LockoutMinutes);
        }

        var credentials = await accounts.GetCredentialsAsync(employeeId, ct);
        if (credentials is null)
        {
            return AuthErrors.InvalidCredentials;
        }

        var now = await accounts.GetDatabaseTimeAsync(ct);
        var check = passwordVerifier.Check(request.Password.Trim(), credentials, now);
        if (!check.Matched)
        {
            await RecordFailedLoginAsync(employeeId, client, ct);
            return AuthErrors.InvalidCredentials;
        }

        if (check.ClearTemporaryPassword)
        {
            await accounts.UpdatePasswordAsync(LegacyPasswordUpdate.ClearTemporary, employeeId, null, _options.ChangedPasswordLifetime, ct);
        }

        switch (check.Status.State)
        {
            case PasswordState.Expired:
                return AuthErrors.PasswordExpired;
            case PasswordState.ResetRequired:
                return AuthErrors.PasswordResetRequired;
        }

        return await CompleteLoginAsync(account, AuthenticationMode.InsidEdge, check.Status, client, ct);
    }

    private async Task<Result<AuthResponse>> LoginWithWindowsAsync(LoginRequest request, ClientInfo client, CancellationToken ct)
    {
        var lanId = NormalizeLanId(request.UserName);
        if (lanId is null)
        {
            return AuthErrors.InvalidCredentials;
        }

        var account = await accounts.FindActiveByLanIdAsync(lanId, ct);
        if (account is null)
        {
            return AuthErrors.InvalidCredentials;
        }

        if (await IsLockedOutAsync(account.EmployeeId, ct))
        {
            return AuthErrors.LockedOut(_options.LockoutMinutes);
        }

        //switch (await activeDirectory.AuthenticateAsync(lanId, request.Password, ct))
        //{
        //    case DirectoryAuthenticationResult.Unavailable:
        //        return AuthErrors.DirectoryUnavailable;
        //    case DirectoryAuthenticationResult.InvalidCredentials:
        //        await RecordFailedLoginAsync(account.EmployeeId, client, ct);
        //        return AuthErrors.InvalidCredentials;
        //}

        return await CompleteLoginAsync(account, AuthenticationMode.Windows, status: null, client, ct);
    }

    private async Task<Result<AuthResponse>> CompleteLoginAsync(
        EmployeeAccount account, AuthenticationMode mode, PasswordStatus? status, ClientInfo client, CancellationToken ct)
    {
        await accounts.AddLoginActivityAsync(LoginActivity.LoginSucceeded(account.EmployeeId, client.IpAddress), ct);
        await cache.RemoveAsync(PreviousLoginCacheKey(account.EmployeeId), ct);

        var changeRequired = status?.State == PasswordState.ChangeRequired;
        logger.LogInformation("Employee {EmployeeId} signed in ({Mode}).", account.EmployeeId, mode);

        return await IssueTokensAsync(ToUser(account, mode, changeRequired), status, client, ct);
    }

    private async Task<AuthResponse> IssueTokensAsync(AuthenticatedUser user, PasswordStatus? status, ClientInfo client, CancellationToken ct)
    {
        var refresh = tokens.CreateRefreshToken();
        await RefreshTokens.AddAsync(NewRefreshToken(user, refresh, Guid.NewGuid(), client, UtcNow), ct);
        await unitOfWork.SaveChangesAsync(ct);

        var access = tokens.CreateAccessToken(user);
        return new AuthResponse(
            access.Value,
            access.ExpiresAtUtc,
            refresh.Value,
            refresh.ExpiresAtUtc,
            user,
            status is null ? null : PasswordInfo.From(status));
    }

    private async Task<bool> IsLockedOutAsync(int employeeId, CancellationToken ct)
    {
        var failures = await accounts.CountRecentFailedLoginsAsync(employeeId, TimeSpan.FromMinutes(_options.LockoutMinutes), ct);
        if (failures < _options.MaxFailedAttempts)
        {
            return false;
        }

        logger.LogWarning("Login refused for employee {EmployeeId}: {Failures} failed attempts in {Minutes} minutes.", employeeId, failures, _options.LockoutMinutes);
        return true;
    }

    private async Task RecordFailedLoginAsync(int employeeId, ClientInfo client, CancellationToken ct)
    {
        logger.LogWarning("Failed login for employee {EmployeeId} from {IpAddress}.", employeeId, client.IpAddress);
        await accounts.AddLoginActivityAsync(LoginActivity.LoginFailed(employeeId, client.IpAddress), ct);
    }

    private async Task RevokeAsync(System.Linq.Expressions.Expression<Func<RefreshToken, bool>> filter, ClientInfo client, string reason, CancellationToken ct)
    {
        var now = UtcNow;
        var active = await RefreshTokens.ListAsync(filter, ct);
        foreach (var token in active.Where(t => !t.IsRevoked))
        {
            token.Revoke(now, client.IpAddress, reason);
        }

        try
        {
            await unitOfWork.SaveChangesAsync(ct);
        }
        catch (ConcurrencyConflictException)
        {
            // A concurrent refresh or logout already changed one of the tokens; revoking is best effort.
            logger.LogInformation("Refresh token revocation raced with another request ({Reason}).", reason);
        }
    }

    private static RefreshToken NewRefreshToken(AuthenticatedUser user, IssuedRefreshToken token, Guid familyId, ClientInfo client, DateTime now) =>
        new(user.EmployeeId, token.Hash, familyId, user.AuthenticationMode, user.PasswordChangeRequired, now, token.ExpiresAtUtc, client.IpAddress);

    private static AuthenticatedUser ToUser(EmployeeAccount account, AuthenticationMode mode, bool passwordChangeRequired) =>
        new(account.EmployeeId, account.FullName, account.DisplayName, account.Email, account.DepartmentId, mode, passwordChangeRequired);

    private static string? NormalizeLanId(string userName)
    {
        var value = userName.Trim();
        var backslash = value.LastIndexOf('\\');
        if (backslash >= 0)
        {
            value = value[(backslash + 1)..];
        }

        var at = value.IndexOf('@', StringComparison.Ordinal);
        if (at >= 0)
        {
            value = value[..at];
        }

        return value.Length is > 0 and <= 50 ? value : null;
    }

    public static string PreviousLoginCacheKey(int employeeId) => "previous-login:" + employeeId.ToString(CultureInfo.InvariantCulture);

    private DateTime UtcNow => timeProvider.GetUtcNow().UtcDateTime;

    /// <summary>Cache entry: also holds "no previous login", so a first-time user is not looked up on every call.</summary>
    [ImmutableObject(true)]
    private sealed record CachedPreviousLogin(LoginHistoryEntry? Entry);
}
