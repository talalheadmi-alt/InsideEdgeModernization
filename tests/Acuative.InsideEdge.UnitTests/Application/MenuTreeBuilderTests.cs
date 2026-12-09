using Acuative.InsideEdge.Application.Identity.Menus;
using Acuative.InsideEdge.Domain.Identity;

namespace Acuative.InsideEdge.UnitTests.Application;

public sealed class MenuTreeBuilderTests
{
    private static MenuEntry Menu(int id, int? parent, string name, bool active = true, bool displayed = true) =>
        new(id, parent, name, name, active, displayed);

    private static IReadOnlyList<MenuNode> Build(IReadOnlyCollection<MenuEntry> menus, params (int Id, PermissionLevel Level)[] permitted) =>
        MenuTreeBuilder.Build(
            menus,
            permitted.ToDictionary(p => p.Id, p => p.Level),
            name => name == "Country Codes" ? "countries" : null);

    [Fact]
    public void Folders_above_a_permitted_item_are_shown_without_their_own_permission()
    {
        var tree = Build([Menu(1, null, "Setup"), Menu(2, 1, "Codes"), Menu(3, 2, "Country Codes")], (3, PermissionLevel.Update));

        var setup = Assert.Single(tree);
        Assert.Equal(PermissionLevel.None, setup.Level);
        var codes = Assert.Single(setup.Children);
        var country = Assert.Single(codes.Children);
        Assert.Equal(PermissionLevel.Update, country.Level);
        Assert.Equal("countries", country.SetupRoute);
    }

    [Fact]
    public void Items_without_permission_are_left_out()
    {
        var tree = Build([Menu(1, null, "Setup"), Menu(2, 1, "Holiday"), Menu(3, 1, "Zone")], (3, PermissionLevel.View), (2, PermissionLevel.None));
        Assert.Equal(["Zone"], Assert.Single(tree).Children.Select(c => c.MenuName));
    }

    [Fact]
    public void An_inactive_or_hidden_folder_removes_its_branch()
    {
        var menus = new[]
        {
            Menu(1, null, "Hidden", displayed: false), Menu(2, 1, "Zone"),
            Menu(3, null, "Inactive", active: false), Menu(4, 3, "Bin"),
            Menu(5, null, "Setup"), Menu(6, 5, "Inactive item", active: false)
        };

        var tree = Build(menus, (2, PermissionLevel.View), (4, PermissionLevel.View), (6, PermissionLevel.View));

        Assert.Empty(tree);
    }

    [Fact]
    public void Children_are_sorted_by_display_name_then_id()
    {
        var tree = Build(
            [Menu(1, null, "Setup"), Menu(4, 1, "beta"), Menu(3, 1, "Alpha"), Menu(2, 1, "Alpha")],
            (2, PermissionLevel.View), (3, PermissionLevel.View), (4, PermissionLevel.View));

        Assert.Equal([2, 3, 4], Assert.Single(tree).Children.Select(c => c.MenuId));
    }

    [Fact]
    public void An_item_with_a_missing_parent_goes_to_the_top_level()
    {
        var tree = Build([Menu(5, 99, "Country Codes")], (5, PermissionLevel.View));
        Assert.Equal(5, Assert.Single(tree).MenuId);
    }

    [Fact]
    public void Parent_loops_are_dropped()
    {
        var tree = Build([Menu(1, 2, "A"), Menu(2, 1, "B"), Menu(3, 3, "Self")], (1, PermissionLevel.View), (3, PermissionLevel.View));
        Assert.Empty(tree);
    }

    [Fact]
    public void Root_items_use_zero_or_null_parents()
    {
        var tree = Build([Menu(1, 0, "Zero"), Menu(2, null, "Null")], (1, PermissionLevel.View), (2, PermissionLevel.View));
        Assert.Equal(["Null", "Zero"], tree.Select(n => n.MenuName));
    }
}
