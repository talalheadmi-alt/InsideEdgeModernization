using Acuative.InsideEdge.Domain.Common;

namespace Acuative.InsideEdge.Domain.Identity;

public sealed class RefreshToken : Entity<long>, IRowVersioned
{
    private RefreshToken()
    {
    }

    public RefreshToken(
        int employeeId,
        string tokenHash,
        Guid familyId,
        AuthenticationMode authenticationMode,
        bool passwordChangeRequired,
        DateTime createdAtUtc,
        DateTime expiresAtUtc,
        string? createdByIp)
    {
        EmployeeId = employeeId;
        TokenHash = tokenHash;
        FamilyId = familyId;
        AuthenticationMode = authenticationMode;
        PasswordChangeRequired = passwordChangeRequired;
        CreatedAtUtc = createdAtUtc;
        ExpiresAtUtc = expiresAtUtc;
        CreatedByIp = createdByIp;
    }

    public int EmployeeId { get; private set; }
    public string TokenHash { get; private set; } = string.Empty;
    public Guid FamilyId { get; private set; }
    public AuthenticationMode AuthenticationMode { get; private set; }
    public bool PasswordChangeRequired { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }
    public DateTime ExpiresAtUtc { get; private set; }
    public string? CreatedByIp { get; private set; }
    public DateTime? RevokedAtUtc { get; private set; }
    public string? RevokedByIp { get; private set; }
    public string? RevokedReason { get; private set; }
    public string? ReplacedByTokenHash { get; private set; }
    public byte[] RowVersion { get; set; } = [];

    public bool IsRevoked => RevokedAtUtc is not null;

    public bool IsActive(DateTime utcNow) => !IsRevoked && utcNow < ExpiresAtUtc;

    public void Revoke(DateTime utcNow, string? ip, string reason, string? replacedByTokenHash = null)
    {
        if (IsRevoked)
        {
            return;
        }

        RevokedAtUtc = utcNow;
        RevokedByIp = ip;
        RevokedReason = reason;
        ReplacedByTokenHash = replacedByTokenHash;
    }
}
