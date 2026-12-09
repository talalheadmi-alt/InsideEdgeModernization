using Acuative.InsideEdge.Domain.Identity;

namespace Acuative.InsideEdge.Application.Identity;

public sealed record PasswordCheckResult(bool Matched, PasswordStatus Status, bool ClearTemporaryPassword)
{
    public static PasswordCheckResult Failed { get; } = new(false, PasswordStatus.NotApplicable, false);
}
