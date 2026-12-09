using Acuative.InsideEdge.Application.Common.Exceptions;
using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Identity.Models;
using Acuative.InsideEdge.Application.Identity.Profile;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.UnitTests.Application;

public sealed class ProfileServiceTests
{
    private static readonly byte[] Version = [0, 0, 0, 0, 0, 0, 7, 209];

    private sealed class FakeProfiles : IProfileRepository
    {
        public Dictionary<int, EmployeeProfile> Profiles { get; } = new();

        public List<(int EmployeeId, IReadOnlyList<PhoneChange> Changes)> Staged { get; } = [];

        public Task<EmployeeProfile?> GetAsync(int employeeId, CancellationToken ct = default) =>
            Task.FromResult(Profiles.GetValueOrDefault(employeeId));

        public Task<bool> StagePhoneChangesAsync(int employeeId, IReadOnlyList<PhoneChange> changes, CancellationToken ct = default)
        {
            var own = Profiles.GetValueOrDefault(employeeId)?.Phones.Select(p => p.PhoneId).ToHashSet() ?? [];
            if (!changes.All(c => own.Contains(c.PhoneId)))
            {
                return Task.FromResult(false);
            }

            Staged.Add((employeeId, changes));
            return Task.FromResult(true);
        }
    }

    private sealed class FakeAccounts : IEmployeeAccountRepository
    {
        public Task<EmployeeAccount?> FindActiveByIdAsync(int employeeId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<EmployeeAccount?> FindActiveByLanIdAsync(string lanId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<EmployeeCredentials?> GetCredentialsAsync(int employeeId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<DateTime> GetDatabaseTimeAsync(CancellationToken ct = default) => throw new NotSupportedException();
        public Task<bool> UpdatePasswordAsync(LegacyPasswordUpdate update, int employeeId, string? newPasswordCipher, PasswordLifetime lifetime, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<string?> CheckPasswordRulesAsync(PasswordRuleCheck check, int employeeId, string? newPasswordCipher, CancellationToken ct = default) => throw new NotSupportedException();
        public Task AddLoginActivityAsync(LoginActivity activity, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<int> CountRecentFailedLoginsAsync(int employeeId, TimeSpan window, CancellationToken ct = default) => throw new NotSupportedException();

        public Task<LoginHistoryEntry?> GetPreviousLoginAsync(int employeeId, CancellationToken ct = default) =>
            Task.FromResult<LoginHistoryEntry?>(new LoginHistoryEntry(new DateTime(2026, 12, 7, 8, 30, 0), "10.0.0.15"));
    }

    private static (ProfileService Service, FakeProfiles Profiles, FakeUnitOfWork UnitOfWork) Create(int? employeeId = 7)
    {
        var profiles = new FakeProfiles();
        profiles.Profiles[7] = new EmployeeProfile(
            7, "JOHN", "doe", "jdoe", "jdoe@acuative.com", "MGR", "Manager", "IT", "Information Technology",
            new ProfileAddress("1 Main St", null, "Dallas", "TX", "75001", "USA"),
            [new EmployeePhone(11, "WRK", "Work", "555-1000", null, Version), new EmployeePhone(12, "CEL", "Cell", "555-2000", "12", Version)]);
        profiles.Profiles[8] = profiles.Profiles[7] with { EmployeeId = 8, Phones = [new EmployeePhone(21, "WRK", "Work", "555-3000", null, Version)] };
        var unitOfWork = new FakeUnitOfWork();
        return (new ProfileService(profiles, new FakeAccounts(), unitOfWork, new FakeCurrentUser(employeeId)), profiles, unitOfWork);
    }

    private static UpdateProfileRequest Request(params UpdatePhoneRequest[] phones) => new() { Phones = [.. phones] };

    [Fact]
    public async Task Returns_the_callers_profile_with_lookup_names_and_previous_login()
    {
        var (service, _, _) = Create();

        var result = await service.GetAsync();

        Assert.True(result.IsSuccess);
        Assert.Equal("John", result.Value.FirstName);
        Assert.Equal("Doe, John", result.Value.FullName);
        Assert.Equal("Manager", result.Value.TitleName);
        Assert.Equal("Information Technology", result.Value.DepartmentName);
        Assert.Null(result.Value.Address.Line2);
        Assert.Equal(2, result.Value.Phones.Count);
        Assert.Equal("10.0.0.15", result.Value.PreviousLoginIpAddress);
    }

    [Fact]
    public async Task Updates_only_the_callers_own_phones()
    {
        var (service, profiles, unitOfWork) = Create();

        var result = await service.UpdatePhonesAsync(Request(new UpdatePhoneRequest { PhoneId = 11, Number = " 555-9999 ", Extension = " ", RowVersion = Version }));

        Assert.True(result.IsSuccess);
        var (employeeId, changes) = Assert.Single(profiles.Staged);
        Assert.Equal(7, employeeId);
        Assert.Equal(new PhoneChange(11, "555-9999", null, Version), Assert.Single(changes));
        Assert.Equal(1, unitOfWork.Saves);
    }

    [Fact]
    public async Task A_phone_of_another_employee_is_not_found()
    {
        var (service, profiles, unitOfWork) = Create();

        var result = await service.UpdatePhonesAsync(Request(new UpdatePhoneRequest { PhoneId = 21, Number = "1", RowVersion = Version }));

        Assert.Equal(ErrorType.NotFound, result.Error.Type);
        Assert.Empty(profiles.Staged);
        Assert.Equal(0, unitOfWork.Saves);
    }

    [Fact]
    public async Task Rejects_blank_and_too_long_values()
    {
        var (service, profiles, _) = Create();

        var result = await service.UpdatePhonesAsync(Request(
            new UpdatePhoneRequest { PhoneId = 11, Number = "  ", RowVersion = Version },
            new UpdatePhoneRequest { PhoneId = 12, Number = new string('9', 21), Extension = new string('1', 11), RowVersion = Version }));

        Assert.Equal(ErrorType.Validation, result.Error.Type);
        Assert.Equal(["Phones[0].Number", "Phones[1].Extension", "Phones[1].Number"], result.Error.ValidationErrors!.Keys.Order(StringComparer.Ordinal).ToArray());
        Assert.Empty(profiles.Staged);
    }

    [Fact]
    public async Task A_stale_row_version_is_a_conflict()
    {
        var (service, _, unitOfWork) = Create();
        unitOfWork.SaveException = new ConcurrencyConflictException("stale", new InvalidOperationException());

        var result = await service.UpdatePhonesAsync(Request(new UpdatePhoneRequest { PhoneId = 11, Number = "555", RowVersion = Version }));

        Assert.Equal("record.concurrency_conflict", result.Error.Code);
    }

    [Fact]
    public async Task Requires_a_signed_in_employee()
    {
        var (service, _, _) = Create(employeeId: null);
        var result = await service.GetAsync();
        Assert.Equal(AuthErrors.NotAuthenticated, result.Error);
    }
}
