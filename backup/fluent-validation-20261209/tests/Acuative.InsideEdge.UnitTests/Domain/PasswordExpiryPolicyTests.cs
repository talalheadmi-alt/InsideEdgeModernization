using Acuative.InsideEdge.Domain.Identity;

namespace Acuative.InsideEdge.UnitTests.Domain;

public sealed class PasswordExpiryPolicyTests
{
    private static readonly DateTime Now = new(2025, 3, 10, 10, 0, 0);

    [Fact]
    public void Missing_expiry_date_is_expired() =>
        Assert.Equal(PasswordState.Expired, Evaluate(null).State);

    [Fact]
    public void Past_expiry_date_is_expired() =>
        Assert.Equal(PasswordState.Expired, Evaluate(Now.AddMinutes(-1)).State);

    [Fact]
    public void Inside_the_prompt_window_warns_with_days_left_plus_one()
    {
        var status = Evaluate(Now.AddDays(5).AddHours(2));

        Assert.Equal(PasswordState.ExpiringSoon, status.State);
        Assert.Equal(6, status.DaysUntilExpiry); // legacy "W6"
    }

    [Fact]
    public void Beyond_the_prompt_window_is_ok()
    {
        var status = Evaluate(Now.AddDays(20));

        Assert.Equal(PasswordState.Ok, status.State);
        Assert.Equal(20, status.DaysUntilExpiry);
    }

    [Fact]
    public void Less_than_a_day_left_warns_with_zero_days() // legacy "W0"
    {
        var status = Evaluate(Now.AddHours(5));

        Assert.Equal(PasswordState.ExpiringSoon, status.State);
        Assert.Equal(0, status.DaysUntilExpiry);
    }

    [Fact]
    public void Less_than_an_hour_left_forces_a_change() => // legacy "CW"
        Assert.Equal(PasswordState.ChangeRequired, Evaluate(Now.AddMinutes(30)).State);

    [Fact]
    public void Less_than_a_minute_left_is_expired() =>
        Assert.Equal(PasswordState.Expired, Evaluate(Now.AddSeconds(30)).State);

    [Fact]
    public void Kind_is_reported() =>
        Assert.Equal(PasswordKind.Temporary,
            PasswordExpiryPolicy.Evaluate(PasswordKind.Temporary, Now.AddDays(2), Now, promptDays: 6).Kind);

    private static PasswordStatus Evaluate(DateTime? expiresAt) =>
        PasswordExpiryPolicy.Evaluate(PasswordKind.Regular, expiresAt, Now, promptDays: 13);
}
