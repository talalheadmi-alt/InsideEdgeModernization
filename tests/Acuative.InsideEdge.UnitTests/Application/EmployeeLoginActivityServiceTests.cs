using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Identity.Models;
using Acuative.InsideEdge.Application.Interfaces.Identity;
using Acuative.InsideEdge.Application.Interfaces.Notifications;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Catalog;
using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using Acuative.InsideEdge.Application.Setup.Employees.Persistence;
using Acuative.InsideEdge.Application.Setup.Employees.Services;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.SharedKernel.Results;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Acuative.InsideEdge.UnitTests.Application;

/// <summary>Legacy EmpLoginActivity: the activity search (bounded and paged) and the reset password button.</summary>
public sealed class EmployeeLoginActivityServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 10, 9, 30, 0, TimeSpan.Zero);

    private readonly FakeActivityQueries _queries = new();
    private readonly FakeActivityStore _store = new();
    private readonly FakeAccounts _accounts = new();
    private readonly RecordingEmailSender _email = new();
    private readonly MultiUnitOfWork _unitOfWork = new();

    private EmployeeLoginActivityService Create(int? administratorId = 1) =>
        new(
            _unitOfWork,
            _queries,
            _store,
            new FakeSearch(),
            _accounts,
            new FixedPasswordGenerator(),
            new FakePasswordCipher(),
            _email,
            new FakeCurrentUser(administratorId),
            Options.Create(new LoginOptions()),
            new FixedTimeProvider(Now),
            NullLogger<EmployeeLoginActivityService>.Instance);

    [Fact]
    public async Task A_search_of_all_employees_defaults_to_the_last_30_days_and_to_all_activity_types()
    {
        var result = await Create().SearchAsync(null, null, null, null, 0, 5000);

        Assert.True(result.IsSuccess);
        Assert.Equal(new LoginActivityFilter(null, "ALL", new DateTime(2026, 11, 11), new DateTime(2026, 12, 10)), _queries.LastFilter);
        Assert.Equal((1, EmployeeLoginActivityService.MaxPageSize), (_queries.LastPage, _queries.LastPageSize));
    }

    [Fact]
    public async Task A_search_of_one_employee_may_have_no_dates()
    {
        var result = await Create().SearchAsync(7, "fl", null, null, 2, 25);

        Assert.True(result.IsSuccess);
        Assert.Equal(new LoginActivityFilter(7, "FL", null, null), _queries.LastFilter);
        Assert.Equal((2, 25), (_queries.LastPage, _queries.LastPageSize));
    }

    [Fact]
    public async Task The_dates_are_a_pair_in_order_and_a_range_of_all_employees_is_bounded()
    {
        var service = Create();

        var noStart = await service.SearchAsync(null, null, null, new DateTime(2026, 5, 1), 1, 50);
        Assert.Equal(["Invalid Start Date"], noStart.Error.ValidationErrors!["StartDate"]);

        var noEnd = await service.SearchAsync(null, null, new DateTime(2026, 5, 1), null, 1, 50);
        Assert.Equal(["Invalid End Date"], noEnd.Error.ValidationErrors!["EndDate"]);

        var reversed = await service.SearchAsync(null, null, new DateTime(2026, 5, 2), new DateTime(2026, 5, 1), 1, 50);
        Assert.Equal(["Start Date cannot be greater than End Date."], reversed.Error.ValidationErrors!["StartDate"]);

        var tooLong = await service.SearchAsync(null, null, new DateTime(2025, 1, 1), new DateTime(2026, 1, 31), 1, 50);
        Assert.Equal(["Choose an employee or a date range of at most 366 days."], tooLong.Error.ValidationErrors!["StartDate"]);

        var longForOne = await service.SearchAsync(7, null, new DateTime(2020, 1, 1), new DateTime(2026, 1, 31), 1, 50);
        Assert.True(longForOne.IsSuccess);
    }

    [Fact]
    public async Task The_employee_id_and_the_activity_type_are_checked()
    {
        var result = await Create().SearchAsync(0, "XX", null, null, 1, 50);

        Assert.Equal(["Please enter a valid Employee Id."], result.Error.ValidationErrors!["EmployeeId"]);
        Assert.Equal(["Select a value from the list."], result.Error.ValidationErrors!["ActivityType"]);
        Assert.Equal(
            ["ALL", "CP", "FP", "SL", "FL", "RP"],
            Create().GetActivityTypes().Select(t => t.Code));
    }

    [Fact]
    public async Task Reset_password_marks_todays_change_and_mails_the_temporary_password_without_returning_it()
    {
        _store.TodaysChangeMarked = true;

        var result = await Create().ResetPasswordAsync(7);

        Assert.True(result.IsSuccess);
        Assert.Equal(new ResetPasswordResultDto(7, "jdoe@acuative.com"), result.Value);
        Assert.DoesNotContain("TEMP-PW-1", System.Text.Json.JsonSerializer.Serialize(result.Value));
        Assert.Equal((LegacyPasswordUpdate.ForgotPassword, 7, "enc:TEMP-PW-1"), _accounts.PasswordUpdates.Single());
        Assert.Equal((7, 1), _store.Marked.Single());
        Assert.Empty(_store.Added);
        var message = _email.Sent.Single();
        Assert.Equal("jdoe@acuative.com", message.To);
        Assert.Contains("TEMP-PW-1", message.Body);
        Assert.Equal(1, _unitOfWork.Transactions);
    }

    [Fact]
    public async Task Reset_password_adds_the_administrator_row_when_there_was_no_change_to_mark()
    {
        var result = await Create().ResetPasswordAsync(7);

        Assert.True(result.IsSuccess);
        var added = Assert.Single(_store.Added);
        Assert.Equal((7, "10.0.0.1", 1, "Reset password by system admin."), added);
    }

    [Fact]
    public async Task Reset_password_refuses_unknown_employees_and_employees_without_email_before_changing_anything()
    {
        var unknown = await Create().ResetPasswordAsync(99);
        Assert.Equal(
            ["Employee Id is not valid, or the employee does not have valid email address in the system."],
            unknown.Error.ValidationErrors!["EmployeeId"]);

        var noEmail = await Create().ResetPasswordAsync(8);
        Assert.Equal(
            ["Employee does not have a valid email address in the system. Unable to reset the password."],
            noEmail.Error.ValidationErrors!["EmployeeId"]);

        Assert.Empty(_accounts.PasswordUpdates);
        Assert.Empty(_email.Sent);
    }

    [Fact]
    public async Task Reset_password_needs_a_signed_in_administrator()
    {
        var result = await Create(administratorId: null).ResetPasswordAsync(7);

        Assert.Equal(AuthErrors.NotAuthenticated, result.Error);
        Assert.Empty(_accounts.PasswordUpdates);
    }

    [Fact]
    public async Task A_mail_failure_is_reported_and_the_password_is_not_in_the_error()
    {
        _email.Failure = new InvalidOperationException("smtp down TEMP-PW-1");

        var result = await Create().ResetPasswordAsync(7);

        Assert.Equal(ErrorType.Unavailable, result.Error.Type);
        Assert.DoesNotContain("TEMP-PW-1", result.Error.Message);
        Assert.Single(_accounts.PasswordUpdates);
    }

    [Fact]
    public async Task The_reset_employee_view_reports_an_unknown_id()
    {
        Assert.True((await Create().GetEmployeeAsync(7)).IsSuccess);
        Assert.Equal("validation.failed", (await Create().GetEmployeeAsync(99)).Error.Code);
    }

    [Fact]
    public void The_menu_opens_the_employee_login_activity_screen()
    {
        Assert.Equal("employee-login-activity", SetupCatalog.RouteForMenu("EmpLoginActivity"));
        Assert.Null(SetupCatalog.FindByMenuName("EmpLoginActivity"));
    }

    private sealed class FakeActivityQueries : ILoginActivityQueries
    {
        public LoginActivityFilter? LastFilter { get; private set; }

        public int LastPage { get; private set; }

        public int LastPageSize { get; private set; }

        public Task<PagedResult<LoginActivityRowDto>> SearchAsync(LoginActivityFilter filter, int page, int pageSize, CancellationToken ct = default)
        {
            (LastFilter, LastPage, LastPageSize) = (filter, page, pageSize);
            return Task.FromResult(new PagedResult<LoginActivityRowDto>([], page, pageSize, 0));
        }

        public Task<LoginActivityEmployeeDto?> FindEmployeeAsync(int employeeId, CancellationToken ct = default) =>
            Task.FromResult<LoginActivityEmployeeDto?>(
                employeeId == 7 ? new LoginActivityEmployeeDto(7, "DOE, JOHN", "jdoe@acuative.com", "Y", new DateTime(2026, 1, 1), 1, "ADMIN, SYS") : null);
    }

    private sealed class FakeActivityStore : ILoginActivityStore
    {
        public bool TodaysChangeMarked { get; set; }

        public List<(int EmployeeId, int AdministratorId)> Marked { get; } = [];

        public List<(int EmployeeId, string? Ip, int AdministratorId, string Comments)> Added { get; } = [];

        public Task<bool> MarkTodaysPasswordChangeAsResetAsync(int employeeId, int administratorId, CancellationToken ct = default)
        {
            Marked.Add((employeeId, administratorId));
            return Task.FromResult(TodaysChangeMarked);
        }

        public Task AddAdministratorResetAsync(int employeeId, string? ipAddress, int administratorId, string comments, CancellationToken ct = default)
        {
            Added.Add((employeeId, ipAddress, administratorId, comments));
            return Task.CompletedTask;
        }
    }

    private sealed class FakeAccounts : IEmployeeAccountRepository
    {
        public List<(LegacyPasswordUpdate Update, int EmployeeId, string? Cipher)> PasswordUpdates { get; } = [];

        public Task<EmployeeAccount?> FindActiveByIdAsync(int employeeId, CancellationToken ct = default) =>
            Task.FromResult<EmployeeAccount?>(employeeId switch
            {
                7 => new EmployeeAccount(7, "jdoe", "Doe, John", "John Doe", "IT", null, " jdoe@acuative.com "),
                8 => new EmployeeAccount(8, "asmith", "Smith, Ann", "Ann Smith", "IT", null, null),
                _ => null
            });

        public Task<EmployeeAccount?> FindActiveByLanIdAsync(string lanId, CancellationToken ct = default) => throw new NotSupportedException();

        public Task<EmployeeCredentials?> GetCredentialsAsync(int employeeId, CancellationToken ct = default) => throw new NotSupportedException();

        public Task<DateTime> GetDatabaseTimeAsync(CancellationToken ct = default) => throw new NotSupportedException();

        public Task<bool> UpdatePasswordAsync(LegacyPasswordUpdate update, int employeeId, string? newPasswordCipher, PasswordLifetime lifetime, CancellationToken ct = default)
        {
            PasswordUpdates.Add((update, employeeId, newPasswordCipher));
            return Task.FromResult(true);
        }

        public Task<string?> CheckPasswordRulesAsync(PasswordRuleCheck check, int employeeId, string? newPasswordCipher, CancellationToken ct = default) => throw new NotSupportedException();

        public Task AddLoginActivityAsync(LoginActivity activity, CancellationToken ct = default) => throw new NotSupportedException();

        public Task<int> CountRecentFailedLoginsAsync(int employeeId, TimeSpan window, CancellationToken ct = default) => throw new NotSupportedException();

        public Task<LoginHistoryEntry?> GetPreviousLoginAsync(int employeeId, CancellationToken ct = default) => throw new NotSupportedException();
    }

    private sealed class FixedPasswordGenerator : IPasswordGenerator
    {
        public string GenerateTemporaryPassword() => "TEMP-PW-1";
    }

    private sealed class RecordingEmailSender : IEmailSender
    {
        public List<EmailMessage> Sent { get; } = [];

        public Exception? Failure { get; set; }

        public Task SendAsync(EmailMessage message, CancellationToken ct = default)
        {
            if (Failure is not null)
            {
                throw Failure;
            }

            Sent.Add(message);
            return Task.CompletedTask;
        }
    }

    private sealed class FakeSearch : IEmployeeSearchQueries
    {
        public Task<IReadOnlyList<EmployeeSearchResult>> SearchByLastNameAsync(string lastNamePrefix, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<EmployeeSearchResult>>([]);

        public Task<IReadOnlyList<EmployeeTypeOption>> GetEmployeeTypesAsync(CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<EmployeeTypeOption>>([]);

        public Task<IReadOnlyList<RegionOption>> GetRegionsAsync(CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<RegionOption>>([]);

        public Task<IReadOnlyList<DispatchZoneOption>> GetDispatchZonesAsync(CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<DispatchZoneOption>>([]);
    }
}
