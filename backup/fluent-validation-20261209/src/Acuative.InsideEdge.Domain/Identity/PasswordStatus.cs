namespace Acuative.InsideEdge.Domain.Identity;

public sealed record PasswordStatus(PasswordState State, PasswordKind Kind, DateTime? ExpiresAt, int DaysUntilExpiry)
{
    public bool AllowsLogin => State is PasswordState.Ok or PasswordState.ExpiringSoon or PasswordState.ChangeRequired;

    public static PasswordStatus NotApplicable { get; } = new(PasswordState.Ok, PasswordKind.Regular, null, 0);
}
