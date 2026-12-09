namespace Acuative.InsideEdge.Worker.Jobs;

public sealed class B2BStatusPushJob(IServiceScopeFactory scopeFactory, ILogger<B2BStatusPushJob> logger)
    : PeriodicJob(scopeFactory, logger)
{
    protected override TimeSpan Interval => TimeSpan.FromMinutes(1);

    protected override Task RunOnceAsync(IServiceProvider services, CancellationToken ct)
    {
        Logger.LogInformation("B2B status push run started.");
        // TODO: IB2BGateway.GetPendingStatusUpdatesAsync per profile, send to the partner, mark as sent.
        return Task.CompletedTask;
    }
}
