using Acuative.InsideEdge.Application.Common.Exceptions;
using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Identity.Models;
using Acuative.InsideEdge.Application.Interfaces.Caching;
using Acuative.InsideEdge.Application.Interfaces.Identity;
using Acuative.InsideEdge.Application.Interfaces.Notifications;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Domain.Identity;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Acuative.InsideEdge.UnitTests.Application;

/// <summary>
/// AuthService flows: InsidEdge and Windows login with lockout, refresh-token rotation and reuse detection,
/// logout, change password, forgot password and the current user.
/// </summary>
public sealed class AuthServiceTests
{
    private const int EmployeeId = 1234;
    private const string Password = "Secret#123";
    private static readonly DateTime Now = new(2026, 12, 12, 10, 0, 0, DateTimeKind.Utc);
    private static readonly ClientInfo Client = new("10.0.0.9", "tests");

    private readonly AuthAccounts _accounts = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly AuthTokens _tokens = new();
    private readonly EmployeeRecordingEmailSender _email = new();
    private readonly DictionaryCache _cache = new();

    private List<RefreshToken> StoredTokens => _unitOfWork.Set<RefreshToken>().Items;

    [Fact]
    public async Task Login_with_the_regular_password_issues_tokens_and_records_the_login()
    {
        _accounts.AddEmployee(webPassword: "enc:" + Password, expiresAt: Now.AddDays(60));

        var result = await Service().LoginAsync(InsidEdgeLogin(" 1234 ", " " + Password + " "), Client);

        Assert.True(result.IsSuccess);
        Assert.Equal("access:1234", result.Value.AccessToken);
        Assert.Equal("refresh-1", result.Value.RefreshToken);
        Assert.Equal(AuthenticationMode.InsidEdge, result.Value.User.AuthenticationMode);
        Assert.False(result.Value.User.PasswordChangeRequired);
        Assert.Equal(PasswordState.Ok, result.Value.Password!.State);
        var stored = Assert.Single(StoredTokens);
        Assert.Equal("hash:refresh-1", stored.TokenHash);
        Assert.Equal(Client.IpAddress, stored.CreatedByIp);
        Assert.Equal(1, _unitOfWork.Saves);
        Assert.True(Assert.Single(_accounts.Activities).SuccessfulLogin);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("0")]
    [InlineData("-5")]
    [InlineData("12 34")]
    public async Task Login_with_a_user_name_that_is_not_an_employee_id_is_refused_without_a_lookup(string userName)
    {
        var result = await Service().LoginAsync(InsidEdgeLogin(userName, Password), Client);

        Assert.Equal(AuthErrors.InvalidCredentials, result.Error);
        Assert.Equal(0, _accounts.Lookups);
    }

    [Fact]
    public async Task Login_of_an_unknown_or_inactive_employee_is_refused()
    {
        var result = await Service().LoginAsync(InsidEdgeLogin("999", Password), Client);

        Assert.Equal(AuthErrors.InvalidCredentials, result.Error);
        Assert.Empty(_accounts.Activities);
    }

    [Fact]
    public async Task Login_with_an_empty_user_name_fails_validation()
    {
        var result = await Service().LoginAsync(InsidEdgeLogin("", Password), Client);

        Assert.True(result.IsFailure);
        Assert.Contains("UserName", result.Error.ValidationErrors!.Keys);
    }

    [Fact]
    public async Task Wrong_password_is_refused_and_recorded_as_a_failed_login()
    {
        _accounts.AddEmployee(webPassword: "enc:" + Password, expiresAt: Now.AddDays(60));

        var result = await Service().LoginAsync(InsidEdgeLogin("1234", "wrong"), Client);

        Assert.Equal(AuthErrors.InvalidCredentials, result.Error);
        var activity = Assert.Single(_accounts.Activities);
        Assert.False(activity.SuccessfulLogin);
        Assert.Equal(LoginActivity.InvalidCredentialsComment, activity.Comments);
        Assert.Empty(StoredTokens);
    }

    [Fact]
    public async Task Too_many_recent_failures_lock_the_account_before_the_password_is_checked()
    {
        _accounts.AddEmployee(webPassword: "enc:" + Password, expiresAt: Now.AddDays(60));
        _accounts.RecentFailures = 5;

        var result = await Service().LoginAsync(InsidEdgeLogin("1234", Password), Client);

        Assert.Equal("auth.locked_out", result.Error.Code);
        Assert.Contains("15 minutes", result.Error.Message);
        Assert.Equal(0, _accounts.CredentialReads);
        Assert.Equal(TimeSpan.FromMinutes(15), _accounts.LastFailureWindow);
    }

    [Fact]
    public async Task One_failure_below_the_limit_still_allows_the_login()
    {
        _accounts.AddEmployee(webPassword: "enc:" + Password, expiresAt: Now.AddDays(60));
        _accounts.RecentFailures = 4;

        var result = await Service().LoginAsync(InsidEdgeLogin("1234", Password), Client);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task An_expired_password_is_refused()
    {
        _accounts.AddEmployee(webPassword: "enc:" + Password, expiresAt: Now.AddDays(-1));

        var result = await Service().LoginAsync(InsidEdgeLogin("1234", Password), Client);

        Assert.Equal(AuthErrors.PasswordExpired, result.Error);
        Assert.Empty(StoredTokens);
    }

    [Fact]
    public async Task A_legacy_plain_text_password_without_expiry_must_be_reset()
    {
        _accounts.AddEmployee(webPassword: Password, expiresAt: null);

        var result = await Service().LoginAsync(InsidEdgeLogin("1234", Password), Client);

        Assert.Equal(AuthErrors.PasswordResetRequired, result.Error);
    }

    [Fact]
    public async Task The_regular_password_clears_a_pending_temporary_password()
    {
        _accounts.AddEmployee(webPassword: "enc:" + Password, expiresAt: Now.AddDays(60), temporaryPassword: "enc:TEMP-1", temporaryExpiresAt: Now.AddHours(1));

        var result = await Service().LoginAsync(InsidEdgeLogin("1234", Password), Client);

        Assert.True(result.IsSuccess);
        Assert.Equal(LegacyPasswordUpdate.ClearTemporary, Assert.Single(_accounts.PasswordUpdates).Update);
    }

    [Fact]
    public async Task A_temporary_password_with_under_an_hour_left_signs_in_with_a_required_change()
    {
        _accounts.AddEmployee(webPassword: "enc:" + Password, expiresAt: Now.AddDays(60), temporaryPassword: "enc:TEMP-1", temporaryExpiresAt: Now.AddMinutes(30));

        var result = await Service().LoginAsync(InsidEdgeLogin("1234", "TEMP-1"), Client);

        Assert.True(result.IsSuccess);
        Assert.True(result.Value.User.PasswordChangeRequired);
        Assert.Equal(PasswordKind.Temporary, result.Value.Password!.Kind);
        Assert.True(Assert.Single(StoredTokens).PasswordChangeRequired);
        Assert.Empty(_accounts.PasswordUpdates);
    }

    [Theory]
    [InlineData(@"ACUATIVE\jdoe")]
    [InlineData("jdoe@acuative.com")]
    [InlineData(" jdoe ")]
    public async Task Windows_login_looks_the_employee_up_by_the_bare_lan_id(string userName)
    {
        var result = await Service().LoginAsync(WindowsLogin(userName), Client);

        Assert.Equal(AuthErrors.InvalidCredentials, result.Error);
        Assert.Equal("jdoe", _accounts.LastLanId);
    }

    [Fact]
    public async Task Windows_login_with_a_blank_lan_id_is_refused_without_a_lookup()
    {
        var result = await Service().LoginAsync(WindowsLogin(@"ACUATIVE\"), Client);

        Assert.Equal(AuthErrors.InvalidCredentials, result.Error);
        Assert.Null(_accounts.LastLanId);
    }

    [Fact]
    public async Task Windows_login_honours_the_lockout()
    {
        _accounts.AddEmployee(webPassword: null, expiresAt: null, lanId: "jdoe");
        _accounts.RecentFailures = 9;

        var result = await Service().LoginAsync(WindowsLogin("jdoe"), Client);

        Assert.Equal("auth.locked_out", result.Error.Code);
    }

    [Fact]
    public async Task Refresh_rotates_the_token_within_the_same_family()
    {
        _accounts.AddEmployee(webPassword: "enc:" + Password, expiresAt: Now.AddDays(60));
        var old = StoreToken("old", expiresAt: Now.AddDays(1));

        var result = await Service().RefreshAsync(new RefreshTokenRequest { RefreshToken = "old" }, Client);

        Assert.True(result.IsSuccess);
        Assert.Equal("refresh-1", result.Value.RefreshToken);
        Assert.True(old.IsRevoked);
        Assert.Equal("Rotated", old.RevokedReason);
        Assert.Equal("hash:refresh-1", old.ReplacedByTokenHash);
        var next = StoredTokens.Single(t => t.TokenHash == "hash:refresh-1");
        Assert.Equal(old.FamilyId, next.FamilyId);
        Assert.Null(result.Value.Password);
    }

    [Fact]
    public async Task Refresh_with_an_unknown_token_is_refused()
    {
        var result = await Service().RefreshAsync(new RefreshTokenRequest { RefreshToken = "nope" }, Client);

        Assert.Equal(AuthErrors.InvalidRefreshToken, result.Error);
    }

    [Fact]
    public async Task Refresh_with_an_expired_token_is_refused()
    {
        _accounts.AddEmployee(webPassword: "enc:" + Password, expiresAt: Now.AddDays(60));
        StoreToken("old", expiresAt: Now.AddMinutes(-1));

        var result = await Service().RefreshAsync(new RefreshTokenRequest { RefreshToken = "old" }, Client);

        Assert.Equal(AuthErrors.InvalidRefreshToken, result.Error);
        Assert.Single(StoredTokens);
    }

    [Fact]
    public async Task Reusing_a_rotated_token_revokes_the_whole_family()
    {
        var family = Guid.NewGuid();
        var reused = StoreToken("reused", Now.AddDays(1), family);
        reused.Revoke(Now.AddMinutes(-5), "10.0.0.1", "Rotated", "hash:current");
        var current = StoreToken("current", Now.AddDays(1), family);
        var otherLogin = StoreToken("other", Now.AddDays(1));

        var result = await Service().RefreshAsync(new RefreshTokenRequest { RefreshToken = "reused" }, Client);

        Assert.Equal(AuthErrors.InvalidRefreshToken, result.Error);
        Assert.True(current.IsRevoked);
        Assert.Equal("Reuse of a revoked refresh token", current.RevokedReason);
        Assert.False(otherLogin.IsRevoked);
    }

    [Fact]
    public async Task Refresh_for_an_employee_who_is_no_longer_active_ends_the_login()
    {
        var token = StoreToken("old", Now.AddDays(1));

        var result = await Service().RefreshAsync(new RefreshTokenRequest { RefreshToken = "old" }, Client);

        Assert.Equal(AuthErrors.InvalidRefreshToken, result.Error);
        Assert.Equal("Employee is no longer active", token.RevokedReason);
    }

    [Fact]
    public async Task A_concurrent_rotation_of_the_same_token_is_refused()
    {
        _accounts.AddEmployee(webPassword: "enc:" + Password, expiresAt: Now.AddDays(60));
        StoreToken("old", Now.AddDays(1));
        _unitOfWork.SaveException = new ConcurrencyConflictException("raced");

        var result = await Service().RefreshAsync(new RefreshTokenRequest { RefreshToken = "old" }, Client);

        Assert.Equal(AuthErrors.InvalidRefreshToken, result.Error);
    }

    [Fact]
    public async Task Logout_revokes_only_the_tokens_of_that_login()
    {
        var family = Guid.NewGuid();
        var first = StoreToken("first", Now.AddDays(1), family);
        var sameLogin = StoreToken("second", Now.AddDays(1), family);
        var otherDevice = StoreToken("other", Now.AddDays(1));

        var result = await Service().LogoutAsync(new RefreshTokenRequest { RefreshToken = "first" }, Client);

        Assert.True(result.IsSuccess);
        Assert.True(first.IsRevoked);
        Assert.True(sameLogin.IsRevoked);
        Assert.False(otherDevice.IsRevoked);
        Assert.Equal("Logout", first.RevokedReason);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("unknown")]
    public async Task Logout_without_a_known_token_succeeds_quietly(string token)
    {
        var result = await Service().LogoutAsync(new RefreshTokenRequest { RefreshToken = token }, Client);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task Logout_survives_a_concurrent_revocation()
    {
        StoreToken("first", Now.AddDays(1));
        _unitOfWork.SaveException = new ConcurrencyConflictException("raced");

        var result = await Service().LogoutAsync(new RefreshTokenRequest { RefreshToken = "first" }, Client);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task Logout_all_revokes_every_session_of_the_signed_in_employee_only()
    {
        var mine1 = StoreToken("a", Now.AddDays(1));
        var mine2 = StoreToken("b", Now.AddDays(1));
        var someoneElse = StoreToken("c", Now.AddDays(1), employeeId: 99);

        var result = await Service(currentEmployee: EmployeeId).LogoutAllAsync(Client);

        Assert.True(result.IsSuccess);
        Assert.True(mine1.IsRevoked && mine2.IsRevoked);
        Assert.False(someoneElse.IsRevoked);
    }

    [Fact]
    public async Task Logout_all_needs_a_signed_in_employee()
    {
        var result = await Service().LogoutAllAsync(Client);

        Assert.Equal(AuthErrors.NotAuthenticated, result.Error);
    }

    [Fact]
    public async Task Change_password_saves_the_new_cipher_ends_other_sessions_and_signs_in_again()
    {
        _accounts.AddEmployee(webPassword: "enc:" + Password, expiresAt: Now.AddDays(60));
        var otherSession = StoreToken("other", Now.AddDays(1));

        var result = await Service(currentEmployee: EmployeeId).ChangePasswordAsync(ChangeRequest(Password, "NewPass#2026"), Client);

        Assert.True(result.IsSuccess);
        var update = Assert.Single(_accounts.PasswordUpdates);
        Assert.Equal((LegacyPasswordUpdate.Change, "enc:NewPass#2026"), (update.Update, update.Cipher));
        Assert.Equal("dd", update.Lifetime.DatePart);
        Assert.Equal(90, update.Lifetime.Value);
        Assert.Equal("enc:NewPass#2026", Assert.Single(_accounts.Activities).PasswordHistory);
        Assert.Equal("Password changed", otherSession.RevokedReason);
        Assert.False(result.Value.User.PasswordChangeRequired);
        Assert.Equal("refresh-1", result.Value.RefreshToken);
    }

    [Fact]
    public async Task Change_password_needs_a_signed_in_employee()
    {
        var result = await Service().ChangePasswordAsync(ChangeRequest(Password, "NewPass#2026"), Client);

        Assert.Equal(AuthErrors.NotAuthenticated, result.Error);
    }

    [Fact]
    public async Task Change_password_with_the_wrong_current_password_is_refused_and_recorded()
    {
        _accounts.AddEmployee(webPassword: "enc:" + Password, expiresAt: Now.AddDays(60));

        var result = await Service(currentEmployee: EmployeeId).ChangePasswordAsync(ChangeRequest("wrong", "NewPass#2026"), Client);

        Assert.Equal(AuthErrors.CurrentPasswordIncorrect, result.Error);
        Assert.Equal(LoginActivity.WrongCurrentPasswordComment, Assert.Single(_accounts.Activities).Comments);
        Assert.Empty(_accounts.PasswordUpdates);
    }

    [Theory]
    [InlineData("short1A")]
    [InlineData("alllowercaseletters")]
    [InlineData("ALLUPPER12345")]
    public async Task Change_password_refuses_a_weak_new_password(string newPassword)
    {
        _accounts.AddEmployee(webPassword: "enc:" + Password, expiresAt: Now.AddDays(60));

        var result = await Service(currentEmployee: EmployeeId).ChangePasswordAsync(ChangeRequest(Password, newPassword), Client);

        Assert.True(result.IsFailure);
        Assert.Contains("NewPassword", result.Error.ValidationErrors!.Keys);
        Assert.Empty(_accounts.PasswordUpdates);
    }

    [Fact]
    public async Task Change_password_returns_the_legacy_rule_message()
    {
        _accounts.AddEmployee(webPassword: "enc:" + Password, expiresAt: Now.AddDays(60));
        _accounts.RuleViolation = " Password was used recently. ";

        var result = await Service(currentEmployee: EmployeeId).ChangePasswordAsync(ChangeRequest(Password, "NewPass#2026"), Client);

        Assert.Equal(["Password was used recently."], result.Error.ValidationErrors!["NewPassword"]);
        Assert.Equal((PasswordRuleCheck.Change, "enc:NewPass#2026"), _accounts.LastRuleCheck);
    }

    [Fact]
    public async Task Change_password_reports_an_update_that_changed_no_row()
    {
        _accounts.AddEmployee(webPassword: "enc:" + Password, expiresAt: Now.AddDays(60));
        _accounts.UpdateSucceeds = false;

        var result = await Service(currentEmployee: EmployeeId).ChangePasswordAsync(ChangeRequest(Password, "NewPass#2026"), Client);

        Assert.Equal(AuthErrors.PasswordUpdateFailed, result.Error);
        Assert.Empty(_accounts.Activities);
    }

    [Fact]
    public async Task Forgot_password_saves_and_emails_a_temporary_password()
    {
        _accounts.AddEmployee(webPassword: "enc:" + Password, expiresAt: Now.AddDays(60));

        var result = await Service().ForgotPasswordAsync(new ForgotPasswordRequest { EmployeeId = EmployeeId }, Client);

        Assert.True(result.IsSuccess);
        var update = Assert.Single(_accounts.PasswordUpdates);
        Assert.Equal((LegacyPasswordUpdate.ForgotPassword, "enc:TEMP-PW-1"), (update.Update, update.Cipher));
        Assert.True(Assert.Single(_accounts.Activities).ForgotPassword);
        var mail = Assert.Single(_email.Sent);
        Assert.Equal("jane.doe@example.com", mail.To);
        Assert.Contains("TEMP-PW-1", mail.Body);
    }

    [Fact]
    public async Task Forgot_password_for_an_employee_without_email_does_nothing_and_reveals_nothing()
    {
        _accounts.AddEmployee(webPassword: "enc:" + Password, expiresAt: Now.AddDays(60), email: " ");

        var result = await Service().ForgotPasswordAsync(new ForgotPasswordRequest { EmployeeId = EmployeeId }, Client);

        Assert.True(result.IsSuccess);
        Assert.Empty(_accounts.PasswordUpdates);
        Assert.Empty(_email.Sent);
    }

    [Fact]
    public async Task Forgot_password_blocked_by_a_legacy_rule_does_nothing()
    {
        _accounts.AddEmployee(webPassword: "enc:" + Password, expiresAt: Now.AddDays(60));
        _accounts.RuleViolation = "Only one request per hour.";

        var result = await Service().ForgotPasswordAsync(new ForgotPasswordRequest { EmployeeId = EmployeeId }, Client);

        Assert.True(result.IsSuccess);
        Assert.Equal((PasswordRuleCheck.ForgotPassword, (string?)null), _accounts.LastRuleCheck);
        Assert.Empty(_accounts.PasswordUpdates);
        Assert.Empty(_email.Sent);
    }

    [Fact]
    public async Task Forgot_password_still_succeeds_when_the_email_cannot_be_sent()
    {
        _accounts.AddEmployee(webPassword: "enc:" + Password, expiresAt: Now.AddDays(60));
        _email.Failure = new InvalidOperationException("SMTP down");

        var result = await Service().ForgotPasswordAsync(new ForgotPasswordRequest { EmployeeId = EmployeeId }, Client);

        Assert.True(result.IsSuccess);
        Assert.Single(_accounts.PasswordUpdates);
    }

    [Fact]
    public async Task Current_user_returns_the_permissions_and_the_previous_login()
    {
        _accounts.AddEmployee(webPassword: "enc:" + Password, expiresAt: Now.AddDays(60));
        _accounts.PreviousLogin = new LoginHistoryEntry(Now.AddDays(-1), "10.1.1.1");

        var result = await Service(currentEmployee: EmployeeId, mode: AuthenticationMode.Windows).GetCurrentUserAsync();

        Assert.True(result.IsSuccess);
        Assert.Equal(AuthenticationMode.Windows, result.Value.User.AuthenticationMode);
        Assert.Equal(Now.AddDays(-1), result.Value.PreviousLoginAt);
        Assert.Equal("10.1.1.1", result.Value.PreviousLoginIpAddress);
        Assert.Equal("Maintain", Assert.Single(result.Value.Menus).MenuName);
    }

    [Fact]
    public async Task The_previous_login_is_read_once_and_then_served_from_the_cache_even_when_there_is_none()
    {
        _accounts.AddEmployee(webPassword: "enc:" + Password, expiresAt: Now.AddDays(60));
        var service = Service(currentEmployee: EmployeeId);

        await service.GetCurrentUserAsync();
        var second = await service.GetCurrentUserAsync();

        Assert.Null(second.Value.PreviousLoginAt);
        Assert.Equal(1, _accounts.PreviousLoginReads);
    }

    [Fact]
    public async Task A_successful_login_drops_the_cached_previous_login()
    {
        _accounts.AddEmployee(webPassword: "enc:" + Password, expiresAt: Now.AddDays(60));
        await Service(currentEmployee: EmployeeId).GetCurrentUserAsync();

        await Service().LoginAsync(InsidEdgeLogin("1234", Password), Client);
        _accounts.PreviousLogin = new LoginHistoryEntry(Now, "10.2.2.2");
        var afterLogin = await Service(currentEmployee: EmployeeId).GetCurrentUserAsync();

        Assert.Contains(AuthService.PreviousLoginCacheKey(EmployeeId), _cache.Removed);
        Assert.Equal("10.2.2.2", afterLogin.Value.PreviousLoginIpAddress);
        Assert.Equal(2, _accounts.PreviousLoginReads);
    }

    [Fact]
    public async Task Current_user_is_refused_when_signed_out_or_inactive()
    {
        Assert.Equal(AuthErrors.NotAuthenticated, (await Service().GetCurrentUserAsync()).Error);
        Assert.Equal(AuthErrors.NotAuthenticated, (await Service(currentEmployee: 777).GetCurrentUserAsync()).Error);
    }

    private AuthService Service(int? currentEmployee = null, AuthenticationMode mode = AuthenticationMode.InsidEdge)
    {
        var options = Options.Create(new LoginOptions());
        var cipher = new FakePasswordCipher();
        return new AuthService(
            _accounts,
            new LegacyPasswordVerifier(cipher, options),
            cipher,
            new UnusedDirectory(),
            _tokens,
            _unitOfWork,
            new AuthPermissions(),
            new EmployeeFixedPasswordGenerator(),
            _email,
            new FakeCurrentUser(currentEmployee, mode),
            _cache,
            options,
            new FixedTimeProvider(Now),
            NullLogger<AuthService>.Instance);
    }

    private RefreshToken StoreToken(string value, DateTime expiresAt, Guid? family = null, int employeeId = EmployeeId)
    {
        var token = new RefreshToken(employeeId, "hash:" + value, family ?? Guid.NewGuid(), AuthenticationMode.InsidEdge, false, Now.AddHours(-1), expiresAt, "10.0.0.1");
        StoredTokens.Add(token);
        return token;
    }

    private static LoginRequest InsidEdgeLogin(string userName, string password) =>
        new() { Mode = AuthenticationMode.InsidEdge, UserName = userName, Password = password };

    private static LoginRequest WindowsLogin(string userName) =>
        new() { Mode = AuthenticationMode.Windows, UserName = userName, Password = "irrelevant" };

    private static ChangePasswordRequest ChangeRequest(string current, string next) =>
        new() { CurrentPassword = current, NewPassword = next, ConfirmNewPassword = next };

    private sealed class AuthAccounts : IEmployeeAccountRepository
    {
        private readonly Dictionary<int, (EmployeeAccount Account, EmployeeCredentials Credentials)> _employees = new();

        public List<LoginActivity> Activities { get; } = [];

        public List<(LegacyPasswordUpdate Update, string? Cipher, PasswordLifetime Lifetime)> PasswordUpdates { get; } = [];

        public int RecentFailures { get; set; }

        public TimeSpan? LastFailureWindow { get; private set; }

        public int Lookups { get; private set; }

        public int CredentialReads { get; private set; }

        public string? LastLanId { get; private set; }

        public string? RuleViolation { get; set; }

        public (PasswordRuleCheck Check, string? Cipher)? LastRuleCheck { get; private set; }

        public bool UpdateSucceeds { get; set; } = true;

        public LoginHistoryEntry? PreviousLogin { get; set; }

        public void AddEmployee(
            string? webPassword, DateTime? expiresAt, string? temporaryPassword = null, DateTime? temporaryExpiresAt = null,
            string? lanId = null, string? email = "jane.doe@example.com") =>
            _employees[EmployeeId] = (
                new EmployeeAccount(EmployeeId, lanId, "Doe, Jane", "Jane Doe", "IT", null, email),
                new EmployeeCredentials(EmployeeId, email, webPassword, temporaryPassword, expiresAt, temporaryExpiresAt));

        public Task<EmployeeAccount?> FindActiveByIdAsync(int employeeId, CancellationToken ct = default)
        {
            Lookups++;
            return Task.FromResult(_employees.TryGetValue(employeeId, out var e) ? e.Account : null);
        }

        public Task<EmployeeAccount?> FindActiveByLanIdAsync(string lanId, CancellationToken ct = default)
        {
            LastLanId = lanId;
            return Task.FromResult(_employees.Values.Select(e => e.Account).FirstOrDefault(a => a.LanId == lanId));
        }

        public Task<EmployeeCredentials?> GetCredentialsAsync(int employeeId, CancellationToken ct = default)
        {
            CredentialReads++;
            return Task.FromResult(_employees.TryGetValue(employeeId, out var e) ? e.Credentials : null);
        }

        public Task<DateTime> GetDatabaseTimeAsync(CancellationToken ct = default) => Task.FromResult(Now);

        public Task<bool> UpdatePasswordAsync(LegacyPasswordUpdate update, int employeeId, string? newPasswordCipher, PasswordLifetime lifetime, CancellationToken ct = default)
        {
            PasswordUpdates.Add((update, newPasswordCipher, lifetime));
            return Task.FromResult(UpdateSucceeds);
        }

        public Task<string?> CheckPasswordRulesAsync(PasswordRuleCheck check, int employeeId, string? newPasswordCipher, CancellationToken ct = default)
        {
            LastRuleCheck = (check, newPasswordCipher);
            return Task.FromResult(RuleViolation);
        }

        public Task AddLoginActivityAsync(LoginActivity activity, CancellationToken ct = default)
        {
            Activities.Add(activity);
            return Task.CompletedTask;
        }

        public Task<int> CountRecentFailedLoginsAsync(int employeeId, TimeSpan window, CancellationToken ct = default)
        {
            LastFailureWindow = window;
            return Task.FromResult(RecentFailures);
        }

        public int PreviousLoginReads { get; private set; }

        public Task<LoginHistoryEntry?> GetPreviousLoginAsync(int employeeId, CancellationToken ct = default)
        {
            PreviousLoginReads++;
            return Task.FromResult(PreviousLogin);
        }
    }

    private sealed class AuthTokens : ITokenService
    {
        private int _issued;

        public AccessToken CreateAccessToken(AuthenticatedUser user) => new("access:" + user.EmployeeId, Now.AddMinutes(15));

        public IssuedRefreshToken CreateRefreshToken()
        {
            var value = "refresh-" + ++_issued;
            return new IssuedRefreshToken(value, HashRefreshToken(value), Now.AddDays(7));
        }

        public string HashRefreshToken(string value) => "hash:" + value;
    }

    private sealed class AuthPermissions : IPermissionService
    {
        public Task<UserPermissions> GetAsync(int employeeId, CancellationToken ct = default) =>
            Task.FromResult(new UserPermissions([new MenuPermission(1, 0, "Maintain", "Maintain", PermissionLevel.Update)], []));

        public Task<PermissionLevel> GetFormLevelAsync(int employeeId, string menuName, CancellationToken ct = default) => throw new NotSupportedException();

        public Task<PermissionLevel> GetOperationLevelAsync(int employeeId, string menuName, string operationName, CancellationToken ct = default) =>
            throw new NotSupportedException();
    }

    private sealed class DictionaryCache : ICacheService
    {
        private readonly Dictionary<string, object?> _items = new();

        public List<string> Removed { get; } = [];

        public async Task<T> GetOrCreateAsync<T>(string key, Func<CancellationToken, Task<T>> factory, TimeSpan? expiration = null, IReadOnlyCollection<string>? tags = null, CancellationToken ct = default)
        {
            if (_items.TryGetValue(key, out var cached))
            {
                return (T)cached!;
            }

            var value = await factory(ct);
            _items[key] = value;
            return value;
        }

        public Task SetAsync<T>(string key, T value, TimeSpan? expiration = null, IReadOnlyCollection<string>? tags = null, CancellationToken ct = default)
        {
            _items[key] = value;
            return Task.CompletedTask;
        }

        public Task RemoveAsync(string key, CancellationToken ct = default)
        {
            Removed.Add(key);
            _items.Remove(key);
            return Task.CompletedTask;
        }

        public Task RemoveByTagAsync(string tag, CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class UnusedDirectory : IActiveDirectoryAuthenticator
    {
        public Task<DirectoryAuthenticationResult> AuthenticateAsync(string lanId, string password, CancellationToken ct = default) =>
            throw new NotSupportedException();
    }
}
