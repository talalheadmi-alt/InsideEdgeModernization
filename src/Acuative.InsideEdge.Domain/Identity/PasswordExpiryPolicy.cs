namespace Acuative.InsideEdge.Domain.Identity;

public static class PasswordExpiryPolicy
{
    public static PasswordStatus Evaluate(PasswordKind kind, DateTime? expiresAt, DateTime now, int promptDays)
    {
        // Legacy treats a missing date (DateTime.MinValue) and a past date as expired.
        if (expiresAt is null || expiresAt.Value < now)
        {
            return new PasswordStatus(PasswordState.Expired, kind, expiresAt, 0);
        }

        var left = expiresAt.Value - now;

        if (left.Days > 0 && left.Days <= promptDays)
        {
            return new PasswordStatus(PasswordState.ExpiringSoon, kind, expiresAt, left.Days + 1); // T{n} / W{n}
        }

        if (left.Days == 0 && left.Hours > 0)
        {
            return new PasswordStatus(PasswordState.ExpiringSoon, kind, expiresAt, 0); // T0 / W0
        }

        if (left.Days == 0 && left.Hours == 0 && left.Minutes > 0)
        {
            return new PasswordStatus(PasswordState.ChangeRequired, kind, expiresAt, 0); // CT / CW
        }

        if (left.Days == 0 && left.Hours == 0)
        {
            return new PasswordStatus(PasswordState.Expired, kind, expiresAt, 0); // E: under a minute left
        }

        return new PasswordStatus(PasswordState.Ok, kind, expiresAt, left.Days); // N
    }
}
