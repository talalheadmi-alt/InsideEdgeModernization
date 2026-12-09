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

    builder.Services.AddHostedService<ShipmentTrackingJob>();
    builder.Services.AddHostedService<InvoiceTaxJob>();
    builder.Services.AddHostedService<B2BStatusPushJob>();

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
