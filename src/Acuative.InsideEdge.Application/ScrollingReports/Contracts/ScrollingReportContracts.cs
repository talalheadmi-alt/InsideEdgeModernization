using Acuative.InsideEdge.Application.Setup.Inventory.Contracts;

namespace Acuative.InsideEdge.Application.ScrollingReports.Contracts;

/// <summary>
/// What a Scrolling Reports screen needs before its first Retrieve: the warehouse list (legacy multi-column combo),
/// the automatic refresh interval in seconds (0 = no automatic refresh) and whether the signed-in user may tick
/// "Stop Automatic Refresh" (Update level of the screen's tchkRefresh operation).
/// </summary>
public sealed record ScrollingReportOptionsDto(int RefreshSeconds, bool CanStopRefresh, IReadOnlyList<ParentWarehouseOption> Warehouses);

/// <summary>The rows of a Retrieve and the server time they were read at (legacy lblTime / last_update_dt).</summary>
public sealed record ScrollingReportRows<T>(DateTime RetrievedAt, IReadOnlyList<T> Rows);
