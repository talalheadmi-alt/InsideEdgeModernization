using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Identity.Models;
using Acuative.InsideEdge.Domain.Identity;
using Microsoft.Extensions.Options;

namespace Acuative.InsideEdge.UnitTests.Application;

public sealed class LegacyPasswordVerifierTests
{
    private static readonly DateTime Now = new(2025, 3, 10, 10, 0, 0);
    private readonly LegacyPasswordVerifier _verifier = new(new FakePasswordCipher(), Options.Create(new LoginOptions()));

    [Fact]
    public void Regular_password_matches()
    {
        var result = _verifier.Check("Secret1!", Credentials(web: "enc:Secret1!", webExpires: Now.AddDays(60)), Now);

        Assert.True(result.Matched);
        Assert.Equal(PasswordKind.Regular, result.Status.Kind);
        Assert.Equal(PasswordState.Ok, result.Status.State);
        Assert.False(result.ClearTemporaryPassword);
    }

    [Fact]
    public void Wrong_password_fails() =>
        Assert.False(_verifier.Check("Wrong1!", Credentials(web: "enc:Secret1!", webExpires: Now.AddDays(60)), Now).Matched);

    [Fact]
    public void Temporary_password_matches_and_is_reported_as_temporary()
    {
        var result = _verifier.Check("Temp123!", Credentials(web: "enc:Secret1!", webExpires: Now.AddDays(60), temp: "enc:Temp123!", tempExpires: Now.AddMinutes(50)), Now);

        Assert.True(result.Matched);
        Assert.Equal(PasswordKind.Temporary, result.Status.Kind);
        Assert.Equal(PasswordState.ChangeRequired, result.Status.State); // legacy "CT"
    }

    [Fact]
    public void Regular_password_with_a_pending_temporary_password_clears_it() // legacy flag 'O'
    {
        var result = _verifier.Check("Secret1!", Credentials(web: "enc:Secret1!", webExpires: Now.AddDays(60), temp: "enc:Temp123!", tempExpires: Now.AddMinutes(50)), Now);

        Assert.True(result.Matched);
        Assert.Equal(PasswordKind.Regular, result.Status.Kind);
        Assert.True(result.ClearTemporaryPassword);
    }

    [Fact]
    public void Plain_text_legacy_password_requires_a_reset() // legacy "NE"
    {
        var result = _verifier.Check("oldplain", Credentials(web: "oldplain", webExpires: null), Now);

        Assert.True(result.Matched);
        Assert.Equal(PasswordState.ResetRequired, result.Status.State);
    }

    [Fact]
    public void Encrypted_password_without_an_expiry_date_is_expired() // legacy "E"
    {
        var result = _verifier.Check("Secret1!", Credentials(web: "enc:Secret1!", webExpires: null), Now);

        Assert.True(result.Matched);
        Assert.Equal(PasswordState.Expired, result.Status.State);
    }

    [Fact]
    public void Wrong_password_with_a_temporary_password_pending_fails() =>
        Assert.False(_verifier.Check("Wrong1!", Credentials(web: "enc:Secret1!", webExpires: Now.AddDays(60), temp: "enc:Temp123!", tempExpires: Now.AddMinutes(50)), Now).Matched);

    private static EmployeeCredentials Credentials(string web, DateTime? webExpires, string? temp = null, DateTime? tempExpires = null) =>
        new(42, "user@example.com", web, temp, webExpires, tempExpires);
}
