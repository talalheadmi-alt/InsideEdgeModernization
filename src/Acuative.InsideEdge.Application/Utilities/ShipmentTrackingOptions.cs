namespace Acuative.InsideEdge.Application.Utilities;

/// <summary>Settings of Shipment Tracking (section "ShipmentTracking"; legacy Acuative.Shipment.TrackService App.config).</summary>
public sealed class ShipmentTrackingOptions
{
    public const string SectionName = "ShipmentTracking";

    /// <summary>The employee the replies are saved as (legacy TrackService saved every reply as 11005).</summary>
    public int UserId { get; set; } = 11005;

    /// <summary>The automatic run tracks airbills shipped in the last days (legacy DayDiff).</summary>
    public int AutomaticDays { get; set; } = 30;

    /// <summary>The worker runs the automatic mode for FedEx and UPS (legacy scheduled "Auto" and "Auto UPS" runs).</summary>
    public bool AutomaticEnabled { get; set; }

    /// <summary>Minutes between automatic runs (legacy TrackIntervalMins).</summary>
    public int AutomaticIntervalMinutes { get; set; } = 30;

    /// <summary>Carrier calls made at the same time (the legacy screen started one task per airbill).</summary>
    public int MaxParallelRequests { get; set; } = 4;
}
