using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Identity.Models;

namespace Acuative.InsideEdge.Application.Interfaces.Persistence;

public interface IEmployeeAccountRepository
{
    Task<EmployeeAccount?> FindActiveByIdAsync(int employeeId, CancellationToken ct = default);

    Task<EmployeeAccount?> FindActiveByLanIdAsync(string lanId, CancellationToken ct = default);

    Task<EmployeeCredentials?> GetCredentialsAsync(int employeeId, CancellationToken ct = default);

    Task<DateTime> GetDatabaseTimeAsync(CancellationToken ct = default);

    Task<bool> UpdatePasswordAsync(LegacyPasswordUpdate update, int employeeId, string? newPasswordCipher, PasswordLifetime lifetime, CancellationToken ct = default);

    Task<string?> CheckPasswordRulesAsync(PasswordRuleCheck check, int employeeId, string? newPasswordCipher, CancellationToken ct = default);

    Task AddLoginActivityAsync(LoginActivity activity, CancellationToken ct = default);

    Task<int> CountRecentFailedLoginsAsync(int employeeId, TimeSpan window, CancellationToken ct = default);

    Task<LoginHistoryEntry?> GetPreviousLoginAsync(int employeeId, CancellationToken ct = default);
}
