namespace Acuative.InsideEdge.Worker.Jobs;

public sealed class InvoiceTaxJob(IServiceScopeFactory scopeFactory, ILogger<InvoiceTaxJob> logger)
    : PeriodicJob(scopeFactory, logger)
{
    protected override TimeSpan Interval => TimeSpan.FromMinutes(5);

    protected override Task RunOnceAsync(IServiceProvider services, CancellationToken ct)
    {
        Logger.LogInformation("Invoice tax run started.");
        // TODO: pick queued invoices, validate pretax, apply tax through the keyed ITaxCalculator, set the status.
        return Task.CompletedTask;
    }
}
