using Acuative.InsideEdge.Application.Identity.Models;
using Acuative.InsideEdge.Domain.Identity;

namespace Acuative.InsideEdge.UnitTests.Application;

public sealed class UserPermissionsTests
{
    private static readonly UserPermissions Permissions = new(
        [],
        [
            new OperationPermission(1, 128, "Zone", "Zone", PermissionLevel.View),
            new OperationPermission(1, 128, "Zone", "Zone", PermissionLevel.Update),
            new OperationPermission(2, 32, "Country Codes", "Country Codes", PermissionLevel.None),
            new OperationPermission(3, 32, "Country Codes", "Export", PermissionLevel.View)
        ]);

    [Fact]
    public void Most_permissive_level_wins() =>
        Assert.Equal(PermissionLevel.Update, Permissions.GetFormLevel("Zone"));

    [Fact]
    public void Names_are_case_insensitive() =>
        Assert.Equal(PermissionLevel.Update, Permissions.GetFormLevel("zone"));

    [Fact]
    public void Form_level_uses_the_operation_named_like_the_menu() =>
        Assert.Equal(PermissionLevel.None, Permissions.GetFormLevel("Country Codes"));

    [Fact]
    public void Operation_level_is_separate_from_the_form_level() =>
        Assert.Equal(PermissionLevel.View, Permissions.GetOperationLevel("Country Codes", "Export"));

    [Fact]
    public void Unknown_menu_is_none() =>
        Assert.Equal(PermissionLevel.None, Permissions.GetFormLevel("Holiday"));
}
