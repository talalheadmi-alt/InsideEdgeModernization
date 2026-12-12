using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Utilities;
using Acuative.InsideEdge.Application.Utilities.Services;
using Microsoft.Extensions.Options;

namespace Acuative.InsideEdge.Worker.Jobs;

/// <summary>
/// The legacy scheduled Acuative.Shipment.TrackService runs "Auto" (FedEx) and "Auto UPS": every trackable airbill shipped
/// in the last ShipmentTracking:AutomaticDays days is tracked and saved. Off unless ShipmentTracking:AutomaticEnabled;
/// a carrier whose integration is not configured is skipped.
/// </summary>
public sealed class ShipmentTrackingJob(
    IServiceScopeFactory scopeFactory,
    IDistributedLock jobLock,
    TimeProvider time,
    IOptionsMonitor<ShipmentTrackingOptions> options,
    ILogger<ShipmentTrackingJob> logger)
    : PeriodicJob(scopeFactory, jobLock, time, logger)
{
    protected override TimeSpan Interval { get; } = TimeSpan.FromMinutes(Math.Max(1, options.CurrentValue.AutomaticIntervalMinutes));

    protected override bool Enabled => options.CurrentValue.AutomaticEnabled;

    protected override async Task RunOnceAsync(IServiceProvider services, CancellationToken ct)
    {
        var tracking = services.GetRequiredService<IShipmentTrackingService>();
        foreach (var carrier in new[] { ShipmentTrackingService.FedEx, ShipmentTrackingService.Ups })
        {
            try
            {
                await tracking.RunAutomaticAsync(carrier, ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Legacy SendErrorEmail("Error From FedEx Tracking"); the error log alerts instead. The other carrier still runs.
                Logger.LogError(ex, "Automatic shipment tracking for {Carrier} failed.", carrier);
            }
        }
    }
}
