using Acuative.InsideEdge.Application;
using Acuative.InsideEdge.Infrastructure;
using Acuative.InsideEdge.Logging;
using Acuative.InsideEdge.Worker.Jobs;
using Serilog;

InsideEdgeLogging.CreateBootstrapLogger();

try
{
    var builder = Host.CreateApplicationBuilder(args);
    builder.AddInsideEdgeLogging("Acuative.InsideEdge.Worker");

    builder.Services.AddApplication();
    builder.Services.AddInfrastructure(builder.Configuration);

    // Legacy runs invoice tax on demand from Approve Invoice (not on a timer), and has no B2B status pusher (partners
    // pull their status rows), so the Worker has only the scheduled shipment tracking.
    builder.Services.AddHostedService<ShipmentTrackingJob>();

    await builder.Build().RunAsync();
    return 0;
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "Acuative.InsideEdge.Worker stopped because of an unhandled exception.");
    return 1;
}
finally
{
    await Log.CloseAndFlushAsync();
}
