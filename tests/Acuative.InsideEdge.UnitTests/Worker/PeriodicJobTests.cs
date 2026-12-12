using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Utilities;
using Acuative.InsideEdge.Application.Utilities.Contracts;
using Acuative.InsideEdge.Application.Utilities.Services;
using Acuative.InsideEdge.SharedKernel.Results;
using Acuative.InsideEdge.Worker.Jobs;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Acuative.InsideEdge.UnitTests.Worker;

public sealed class PeriodicJobTests
{
    [Fact]
    public async Task A_disabled_job_neither_takes_the_lock_nor_runs()
    {
        var jobLock = new FakeLock();
        var job = new TestJob(jobLock, enabled: false);

        Assert.Equal(JobRunOutcome.Disabled, await job.RunNowAsync(CancellationToken.None));
        Assert.Equal(0, job.Runs);
        Assert.Empty(jobLock.Requested);
    }

    [Fact]
    public async Task A_job_held_by_another_worker_is_skipped()
    {
        var jobLock = new FakeLock { Busy = true };
        var job = new TestJob(jobLock);

        Assert.Equal(JobRunOutcome.Busy, await job.RunNowAsync(CancellationToken.None));
        Assert.Equal(0, job.Runs);
    }

    [Fact]
    public async Task A_run_holds_its_own_lock_and_scope_and_releases_the_lock()
    {
        var jobLock = new FakeLock();
        var job = new TestJob(jobLock);

        Assert.Equal(JobRunOutcome.Completed, await job.RunNowAsync(CancellationToken.None));
        Assert.Equal(JobRunOutcome.Completed, await job.RunNowAsync(CancellationToken.None));

        Assert.Equal(2, job.Runs);
        Assert.Equal(["Worker:TestJob", "Worker:TestJob"], jobLock.Requested);
        Assert.Equal(0, jobLock.Held);
        Assert.True(job.HeldDuringRun);
        Assert.NotSame(job.Scopes[0], job.Scopes[1]);
    }

    [Fact]
    public async Task A_failed_run_is_reported_and_still_releases_the_lock()
    {
        var jobLock = new FakeLock();
        var job = new TestJob(jobLock) { Failure = new InvalidOperationException("boom") };

        Assert.Equal(JobRunOutcome.Failed, await job.RunNowAsync(CancellationToken.None));
        Assert.Equal(0, jobLock.Held);
    }

    [Fact]
    public async Task A_lock_that_cannot_be_reached_fails_the_run_without_stopping_the_worker()
    {
        var job = new TestJob(new FakeLock { Failure = new TimeoutException("database down") });

        Assert.Equal(JobRunOutcome.Failed, await job.RunNowAsync(CancellationToken.None));
        Assert.Equal(0, job.Runs);
    }

    [Fact]
    public async Task Shutdown_cancels_the_run_instead_of_logging_a_failure()
    {
        using var cts = new CancellationTokenSource();
        var jobLock = new FakeLock();
        var job = new TestJob(jobLock) { OnRun = cts.Cancel };

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => job.RunNowAsync(cts.Token));
        Assert.Equal(0, jobLock.Held);
    }

    [Fact]
    public async Task Shipment_tracking_runs_both_carriers_even_when_the_first_fails()
    {
        var tracking = new FakeTracking { FailingCarrier = ShipmentTrackingService.FedEx };
        var job = ShipmentJob(tracking, new ShipmentTrackingOptions { AutomaticEnabled = true });

        Assert.Equal(JobRunOutcome.Completed, await job.RunNowAsync(CancellationToken.None));
        Assert.Equal([ShipmentTrackingService.FedEx, ShipmentTrackingService.Ups], tracking.Carriers);
    }

    [Fact]
    public async Task Shipment_tracking_is_off_unless_automatic_tracking_is_enabled()
    {
        var tracking = new FakeTracking();
        var job = ShipmentJob(tracking, new ShipmentTrackingOptions { AutomaticEnabled = false });

        Assert.Equal(JobRunOutcome.Disabled, await job.RunNowAsync(CancellationToken.None));
        Assert.Empty(tracking.Carriers);
    }

    private static ShipmentTrackingJob ShipmentJob(FakeTracking tracking, ShipmentTrackingOptions options)
    {
        var services = new ServiceCollection().AddScoped<IShipmentTrackingService>(_ => tracking).BuildServiceProvider();
        return new ShipmentTrackingJob(
            services.GetRequiredService<IServiceScopeFactory>(),
            new FakeLock(),
            TimeProvider.System,
            new StaticOptions<ShipmentTrackingOptions>(options),
            NullLogger<ShipmentTrackingJob>.Instance);
    }

    private sealed class TestJob(FakeLock jobLock, bool enabled = true)
        : PeriodicJob(new ServiceCollection().BuildServiceProvider().GetRequiredService<IServiceScopeFactory>(), jobLock, TimeProvider.System, NullLogger.Instance)
    {
        public int Runs { get; private set; }
        public bool HeldDuringRun { get; private set; }
        public List<IServiceProvider> Scopes { get; } = [];
        public Exception? Failure { get; init; }
        public Action? OnRun { get; init; }

        protected override TimeSpan Interval => TimeSpan.FromMinutes(1);
        protected override bool Enabled => enabled;

        protected override Task RunOnceAsync(IServiceProvider services, CancellationToken ct)
        {
            Runs++;
            Scopes.Add(services);
            HeldDuringRun = jobLock.Held == 1;
            OnRun?.Invoke();
            ct.ThrowIfCancellationRequested();
            return Failure is null ? Task.CompletedTask : Task.FromException(Failure);
        }
    }

    private sealed class FakeLock : IDistributedLock
    {
        public bool Busy { get; init; }
        public Exception? Failure { get; init; }
        public List<string> Requested { get; } = [];
        public int Held { get; private set; }

        public Task<IAsyncDisposable?> TryAcquireAsync(string name, CancellationToken ct = default)
        {
            if (Failure is not null)
            {
                return Task.FromException<IAsyncDisposable?>(Failure);
            }

            Requested.Add(name);
            if (Busy)
            {
                return Task.FromResult<IAsyncDisposable?>(null);
            }

            Held++;
            return Task.FromResult<IAsyncDisposable?>(new Release(() => Held--));
        }

        private sealed class Release(Action release) : IAsyncDisposable
        {
            public ValueTask DisposeAsync()
            {
                release();
                return ValueTask.CompletedTask;
            }
        }
    }

    private sealed class FakeTracking : IShipmentTrackingService
    {
        public string? FailingCarrier { get; init; }
        public List<string> Carriers { get; } = [];

        public Task<AutomaticTrackingSummary> RunAutomaticAsync(string carrier, CancellationToken ct = default)
        {
            Carriers.Add(carrier);
            return carrier == FailingCarrier
                ? Task.FromException<AutomaticTrackingSummary>(new HttpRequestException("carrier down"))
                : Task.FromResult<AutomaticTrackingSummary>(null!);
        }

        public Task<Result<IReadOnlyList<ShipmentTrackingRowDto>>> SearchAsync(ShipmentTrackingSearch search, CancellationToken ct = default) =>
            throw new NotSupportedException();

        public Task<Result<UpdateTrackingResult>> UpdateTrackingAsync(UpdateTrackingRequest request, CancellationToken ct = default) =>
            throw new NotSupportedException();
    }

    private sealed class StaticOptions<T>(T value) : IOptionsMonitor<T>
    {
        public T CurrentValue => value;
        public T Get(string? name) => value;
        public IDisposable? OnChange(Action<T, string?> listener) => null;
    }
}
