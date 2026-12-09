namespace Acuative.InsideEdge.Worker.Jobs;

public sealed class ShipmentTrackingJob(IServiceScopeFactory scopeFactory, ILogger<ShipmentTrackingJob> logger)
    : PeriodicJob(scopeFactory, logger)
{
    protected override TimeSpan Interval => TimeSpan.FromHours(1);

    protected override Task RunOnceAsync(IServiceProvider services, CancellationToken ct)
    {
        Logger.LogInformation("Shipment tracking run started.");
        // TODO: load open shipments, resolve the keyed IShipmentTracker per carrier, save the status.
        return Task.CompletedTask;
    }
}
