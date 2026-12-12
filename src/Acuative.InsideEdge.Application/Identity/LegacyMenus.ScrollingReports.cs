namespace Acuative.InsideEdge.Application.Identity;

/// <summary>Legacy menu_name values (permission keys) and operations of the Scrolling Reports menu (menu 98).</summary>
public static partial class LegacyMenus
{
    /// <summary>Critical Shipments (legacy form ScrollingReport\CriticalShipments).</summary>
    public const string CriticalShipments = "CriticalShipments";

    /// <summary>Operation of "CriticalShipments": Update enables Stop Automatic Refresh (legacy GetSubFormPermission).</summary>
    public const string CriticalShipmentsRefreshOperation = "tchkRefreshCritical";

    /// <summary>Open Staging Tickets (legacy form ScrollingReport\OpenStagingTickets, class StagingTickets).</summary>
    public const string OpenStagingTickets = "Staging Tickets";

    /// <summary>Operation of "Staging Tickets": Update enables Stop Automatic Refresh.</summary>
    public const string OpenStagingTicketsRefreshOperation = "tchkRefreshStaging";

    /// <summary>Pending Cabinet Assemblies (legacy form ScrollingReport\PendingCabinetAssemblies).</summary>
    public const string PendingCabinetAssemblies = "PendingCabinetAssemblies";

    /// <summary>Operation of "PendingCabinetAssemblies": Update enables Stop Automatic Refresh.</summary>
    public const string PendingCabinetAssembliesRefreshOperation = "tchkRefreshPCA";

    /// <summary>Released Product Tickets (legacy form ScrollingReport\ReleasedProductTickets).</summary>
    public const string ReleasedProductTickets = "Released Product Tickets";

    /// <summary>Operation of "Released Product Tickets": Update enables Stop Automatic Refresh.</summary>
    public const string ReleasedProductTicketsRefreshOperation = "tchkRefreshReleased";
}
