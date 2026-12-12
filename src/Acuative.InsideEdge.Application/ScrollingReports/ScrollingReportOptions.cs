namespace Acuative.InsideEdge.Application.ScrollingReports;

/// <summary>
/// Settings of the Scrolling Reports screens (section "ScrollingReports"): the automatic refresh interval of each screen,
/// in seconds. Legacy appSettings CriticalShipmentTktTimer, OpenStagingTimer and ReleasedTktTimer (milliseconds) and
/// PendingCabinetAssembliesTimer (seconds).
/// </summary>
public sealed class ScrollingReportOptions
{
    public const string SectionName = "ScrollingReports";

    public int CriticalShipmentsRefreshSeconds { get; set; } = 60;

    public int OpenStagingTicketsRefreshSeconds { get; set; } = 60;

    public int PendingCabinetAssembliesRefreshSeconds { get; set; } = 60;

    public int ReleasedProductTicketsRefreshSeconds { get; set; } = 60;
}
