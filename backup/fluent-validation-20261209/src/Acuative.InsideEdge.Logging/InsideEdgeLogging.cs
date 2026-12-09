using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;
using Serilog.Events;
using Serilog.Sinks.MSSqlServer;

namespace Acuative.InsideEdge.Logging;

public static class InsideEdgeLogging
{
    private const string OutputTemplate =
        "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {SourceContext} {RequestId}: {Message:lj}{NewLine}{Exception}";

    public static void CreateBootstrapLogger() =>
        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Information()
            .WriteTo.Console()
            .CreateBootstrapLogger();

    public static IHostApplicationBuilder AddInsideEdgeLogging(this IHostApplicationBuilder builder, string applicationName)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrWhiteSpace(applicationName);

        var contentRoot = builder.Environment.ContentRootPath;
        var environmentName = builder.Environment.EnvironmentName;

        builder.Services.AddSerilog((services, logger) =>
        {
            var configuration = services.GetRequiredService<IConfiguration>();
            var sinks = configuration.GetSection(LogSinkOptions.SectionName).Get<LogSinkOptions>() ?? new LogSinkOptions();

            logger.ReadFrom.Configuration(configuration)
                .ReadFrom.Services(services)
                .Enrich.FromLogContext()
                .Enrich.WithMachineName()
                .Enrich.WithProperty("Application", applicationName)
                .Enrich.WithProperty("EnvironmentName", environmentName);

            if (sinks.File.Enabled)
            {
                var path = Path.IsPathRooted(sinks.File.Path) ? sinks.File.Path : Path.Combine(contentRoot, sinks.File.Path);
                logger.WriteTo.File(
                    path,
                    outputTemplate: OutputTemplate,
                    fileSizeLimitBytes: Math.Max(1, sinks.File.FileSizeLimitMegabytes) * 1024L * 1024L,
                    shared: true,
                    rollingInterval: RollingInterval.Day,
                    rollOnFileSizeLimit: true,
                    retainedFileCountLimit: Math.Max(1, sinks.File.RetainedFileCountLimit));
            }

            if (sinks.Console.Enabled)
            {
                logger.WriteTo.Console(outputTemplate: OutputTemplate);
            }

            if (sinks.Database.Enabled
                && configuration.GetConnectionString(sinks.Database.ConnectionStringName) is { Length: > 0 } connectionString)
            {
                var columns = new ColumnOptions();
                columns.Store.Remove(StandardColumn.Properties);
                columns.Store.Add(StandardColumn.LogEvent);
                columns.TimeStamp.ConvertToUtc = true;
                columns.LogEvent.ExcludeAdditionalProperties = true;

                logger.WriteTo.MSSqlServer(
                    connectionString,
                    sinkOptions: new MSSqlServerSinkOptions
                    {
                        SchemaName = sinks.Database.Schema,
                        TableName = sinks.Database.Table,
                        AutoCreateSqlTable = false
                    },
                    restrictedToMinimumLevel: sinks.Database.MinimumLevel,
                    columnOptions: columns);
            }

            if (sinks.Seq.Enabled)
            {
                logger.WriteTo.Seq(sinks.Seq.ServerUrl, apiKey: string.IsNullOrWhiteSpace(sinks.Seq.ApiKey) ? null : sinks.Seq.ApiKey);
            }
        });

        return builder;
    }

    public static IApplicationBuilder UseInsideEdgeRequestLogging(this IApplicationBuilder app) =>
        app.UseSerilogRequestLogging(options =>
        {
            options.GetLevel = (http, _, exception) =>
                exception is not null || http.Response.StatusCode >= StatusCodes.Status500InternalServerError
                    ? LogEventLevel.Error
                    : http.Request.Path.StartsWithSegments("/health")
                        ? LogEventLevel.Verbose
                        : LogEventLevel.Information;

            options.EnrichDiagnosticContext = (diagnostics, http) =>
            {
                if (http.User.FindFirst("sub")?.Value is { Length: > 0 } employeeId)
                {
                    diagnostics.Set("EmployeeId", employeeId);
                }
            };
        });
}
