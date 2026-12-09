using Acuative.InsideEdge.Domain.Identity;

namespace Acuative.InsideEdge.UnitTests.Domain;

public sealed class PasswordComplexityPolicyTests
{
    [Theory]
    [InlineData("Abcdefg1")]     // upper, lower, digit
    [InlineData("abcdef!1")]     // lower, other, digit
    [InlineData("Abcdefg!")]     // upper, lower, other
    [InlineData("ABCDEF!1")]     // upper, other, digit
    public void Three_of_four_classes_are_accepted(string password) =>
        Assert.True(PasswordComplexityPolicy.IsSatisfiedBy(password));

    [Theory]
    [InlineData("abcdefg1")]     // lower and digit only
    [InlineData("ABCDEFGH")]     // upper only
    [InlineData("Ab1!")]         // too short
    [InlineData("Abcdefghijklmnopqrstuvwxyz12345")] // 31 characters
    [InlineData(null)]
    public void Weak_or_wrong_length_passwords_are_rejected(string? password) =>
        Assert.False(PasswordComplexityPolicy.IsSatisfiedBy(password));
}
