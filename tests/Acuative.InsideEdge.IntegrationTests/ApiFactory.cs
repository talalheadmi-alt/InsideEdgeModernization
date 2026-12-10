using System.Net.Http.Headers;
using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Identity.Models;
using Acuative.InsideEdge.Application.Interfaces.Identity;
using Acuative.InsideEdge.Domain.Identity;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Acuative.InsideEdge.IntegrationTests;

/// <summary>
/// Hosts the real WebApi in memory with test settings. Nothing touches SQL Server at startup; tests that need
/// data replace the services involved. One instance is shared by all tests (the Serilog bootstrap logger can be frozen once).
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    public const string SigningKey = "integration-tests-signing-key-0123456789-abcdefghij";

    /// <summary>A hashed bundle name, as Angular output hashing produces it.</summary>
    public const string PortalBundle = "main-ABCD1234.js";

    public FakePermissionService Permissions { get; } = new();

    /// <summary>Stand-in for the published portal (wwwroot): an index.html and one bundle.</summary>
    public string WebRoot { get; } = CreateWebRoot();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseWebRoot(WebRoot);
        builder.UseSetting("Authentication:Jwt:SigningKey", SigningKey);
        builder.UseSetting("Authentication:LegacyPassword:Passphrase", "integration-tests");
        builder.UseSetting("Authentication:LegacyPassword:InitializationVector", Convert.ToBase64String(new byte[8]));
        builder.UseSetting("ConnectionStrings:DefaultConnection", "Server=unused;Database=unused;Integrated Security=true;TrustServerCertificate=true");
        builder.UseSetting("BusinessData:FilePath", Path.Combine(Path.GetTempPath(), "insideedge-business-data-" + Guid.NewGuid().ToString("N") + ".xml"));
        builder.UseSetting("LogSinks:File:Enabled", "false");
        builder.UseSetting("LogSinks:Console:Enabled", "false");

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IPermissionService>();
            services.AddSingleton<IPermissionService>(Permissions);
        });
    }

    public string CreateAccessToken(int employeeId = 7, bool passwordChangeRequired = false)
    {
        var tokens = Services.GetRequiredService<ITokenService>();
        var user = new AuthenticatedUser(employeeId, "Doe, John", "John Doe", "jdoe@acuative.com", "IT", AuthenticationMode.InsidEdge, passwordChangeRequired);
        return tokens.CreateAccessToken(user).Value;
    }

    public HttpClient CreateClientFor(int employeeId = 7, bool passwordChangeRequired = false)
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateAccessToken(employeeId, passwordChangeRequired));
        return client;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing && Directory.Exists(WebRoot))
        {
            try
            {
                Directory.Delete(WebRoot, recursive: true);
            }
            catch (IOException)
            {
                // A file is still open; the temp folder is cleaned up by the OS.
            }
        }
    }

    private static string CreateWebRoot()
    {
        var path = Path.Combine(Path.GetTempPath(), "insideedge-portal-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        File.WriteAllText(Path.Combine(path, "index.html"), "<!doctype html><html><head><title>InsidEdge</title></head><body><app-root></app-root></body></html>");
        File.WriteAllText(Path.Combine(path, PortalBundle), "console.log('portal');");
        return path;
    }
}

[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<ApiFactory>
{
    public const string Name = "api";
}

/// <summary>Grants the same level on every menu (settable per test).</summary>
public sealed class FakePermissionService : IPermissionService
{
    public PermissionLevel Level { get; set; } = PermissionLevel.Update;

    public UserPermissions Permissions { get; set; } = UserPermissions.Empty;

    public Task<UserPermissions> GetAsync(int employeeId, CancellationToken ct = default) => Task.FromResult(Permissions);

    public Task<PermissionLevel> GetFormLevelAsync(int employeeId, string menuName, CancellationToken ct = default) => Task.FromResult(Level);

    public Task<PermissionLevel> GetOperationLevelAsync(int employeeId, string menuName, string operationName, CancellationToken ct = default) =>
        Task.FromResult(Level);
}
