using Acuative.InsideEdge.Application;
using Acuative.InsideEdge.Application.Interfaces.Identity;
using Acuative.InsideEdge.Infrastructure;
using Acuative.InsideEdge.Logging;
using Acuative.InsideEdge.WebApi.Authentication;
using Acuative.InsideEdge.WebApi.Configuration;
using Acuative.InsideEdge.WebApi.Endpoints;
using Acuative.InsideEdge.WebApi.Health;
using Acuative.InsideEdge.WebApi.Hosting;
using Acuative.InsideEdge.WebApi.OpenApi;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Serilog;

InsideEdgeLogging.CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);
    builder.AddInsideEdgeLogging("Acuative.InsideEdge.WebApi");

    builder.Services.AddHttpContextAccessor();
    builder.Services.AddScoped<ICurrentUser, HttpCurrentUser>();

    builder.Services.AddApplication();
    builder.Services.AddInfrastructure(builder.Configuration);

    builder.Services.AddApiAuthentication();
    builder.Services.AddApiAuthorization();
    builder.Services.AddApiRateLimiting();
    builder.Services.AddApiErrorHandling();
    builder.Services.AddApiEndpoints();
    builder.Services.AddOpenApi(options => options.AddDocumentTransformer<BearerSecuritySchemeTransformer>());

    var app = builder.Build();

    app.UseInsideEdgeRequestLogging();
    app.UseExceptionHandler();
    app.UseStatusCodePages();
    if (!app.Environment.IsDevelopment())
    {
        app.UseHsts();
    }

    app.UseSecurityHeaders();

    if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("Swagger:Enabled"))
    {
        app.MapOpenApi().AllowAnonymous();
        app.UseSwaggerUI(options =>
        {
            options.SwaggerEndpoint("/openapi/v1.json", "InsideEdge API v1");
            options.RoutePrefix = "swagger";
            options.EnablePersistAuthorization();
        });
    }

    app.UseHttpsRedirection();

    // The portal (wwwroot) is public and served before routing, so no endpoint or authorization policy applies to it.
    app.UsePortalFiles();
    app.UseRouting();
    app.UseAuthentication();
    app.UseAuthorization();
    app.UseRateLimiter();

    app.MapHealthChecks("/health", new HealthCheckOptions { ResponseWriter = HealthResponseWriter.WriteAsync }).AllowAnonymous();
    app.MapEndpointGroups();
    app.MapPortal();

    await app.RunAsync();
    return 0;
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "Acuative.InsideEdge.WebApi stopped because of an unhandled exception.");
    return 1;
}
finally
{
    await Log.CloseAndFlushAsync();
}

public partial class Program;
