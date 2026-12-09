using Acuative.InsideEdge.Domain.Identity;

namespace Acuative.InsideEdge.Application.Identity.Models;

public sealed record PasswordInfo(PasswordState State, PasswordKind Kind, DateTime? ExpiresAt, int DaysUntilExpiry)
{
    public static PasswordInfo From(PasswordStatus status) =>
        new(status.State, status.Kind, status.ExpiresAt, status.DaysUntilExpiry);
}
