using Acuative.InsideEdge.Domain.Identity;

namespace Acuative.InsideEdge.UnitTests.Domain;

public sealed class LegacyPermissionCodeTests
{
    [Theory]
    [InlineData("U", PermissionLevel.Update)]
    [InlineData("v", PermissionLevel.View)]
    [InlineData("N", PermissionLevel.None)]
    [InlineData("X", PermissionLevel.None)]
    [InlineData(null, PermissionLevel.None)]
    public void Converts_legacy_codes(string? code, PermissionLevel expected) =>
        Assert.Equal(expected, LegacyPermissionCode.ToLevel(code));
}
