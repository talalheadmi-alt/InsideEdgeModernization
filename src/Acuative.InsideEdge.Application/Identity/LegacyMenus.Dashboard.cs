namespace Acuative.InsideEdge.Application.Identity;

public static partial class LegacyMenus
{
    /// <summary>
    /// Permission-only menu (display_ind N) of the portal home dashboard; added by docs/sql/add-dashboard-menu.sql.
    /// View opens the dashboard; each section also needs View on the screen its figures come from.
    /// </summary>
    public const string Dashboard = "Dashboard";

    /// <summary>Programs > Client Profile: the dashboard's client figures.</summary>
    public const string ClientProfile = "Client Profile";

    /// <summary>Programs > Order Entry: the dashboard's order and ticket figures.</summary>
    public const string OrderEntry = "Order Entry1";
}
