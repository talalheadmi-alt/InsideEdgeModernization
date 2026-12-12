using Acuative.InsideEdge.Application.Interfaces.Persistence;

namespace Acuative.InsideEdge.Worker.Jobs;

/// <summary>
/// Runs a job on a fixed interval. Each run gets its own DI scope and runs only while this process holds the job's
/// database lock, so two copies of the Worker never run the same job at once. A failed run is logged and the job runs
/// again at the next tick; a run never overlaps the previous one.
/// </summary>
public abstract class PeriodicJob(
    IServiceScopeFactory scopeFactory,
    IDistributedLock jobLock,
    TimeProvider time,
    ILogger logger) : BackgroundService
{
    protected ILogger Logger { get; } = logger;

    protected string Name => GetType().Name;

    protected abstract TimeSpan Interval { get; }

    /// <summary>Read at every tick, so a configuration change takes effect without a restart.</summary>
    protected virtual bool Enabled => true;

    protected abstract Task RunOnceAsync(IServiceProvider services, CancellationToken ct);

    /// <summary>One run, as a tick does it: skipped when disabled or when another Worker holds the job.</summary>
    public async Task<JobRunOutcome> RunNowAsync(CancellationToken ct)
    {
        if (!Enabled)
        {
            return JobRunOutcome.Disabled;
        }

        var started = time.GetTimestamp();
        try
        {
            await using var held = await jobLock.TryAcquireAsync("Worker:" + Name, ct);
            if (held is null)
            {
                Logger.LogInformation("{Job} skipped: another Worker is running it.", Name);
                return JobRunOutcome.Busy;
            }

            await using var scope = scopeFactory.CreateAsyncScope();
            await RunOnceAsync(scope.ServiceProvider, ct);

            var elapsed = time.GetElapsedTime(started);
            if (elapsed > Interval)
            {
                Logger.LogWarning("{Job} took {Elapsed}, longer than its interval of {Interval}; the next run starts late.", Name, elapsed, Interval);
            }
            else
            {
                Logger.LogInformation("{Job} completed in {Elapsed}.", Name, elapsed);
            }

            return JobRunOutcome.Completed;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "{Job} failed after {Elapsed}; it runs again in {Interval}.", Name, time.GetElapsedTime(started), Interval);
            return JobRunOutcome.Failed;
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        Logger.LogInformation("{Job} started; it runs every {Interval}.", Name, Interval);
        using var timer = new PeriodicTimer(Interval, time);

        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                await RunNowAsync(stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }

        Logger.LogInformation("{Job} stopped.", Name);
    }
}

public enum JobRunOutcome
{
    Completed,
    Failed,
    Disabled,
    Busy,
}
