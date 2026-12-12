using Acuative.InsideEdge.Infrastructure;
using Acuative.InsideEdge.Infrastructure.Persistence;
using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Acuative.InsideEdge.UnitTests.Infrastructure;

/// <summary>
/// The InsidEdge database runs at compatibility level 120, which has no OPENJSON. EF Core must translate a list
/// filter without it, or a large list (over ~2,100 ids, e.g. an employee page of 5,000) fails with SQL error 102.
/// </summary>
public sealed class DatabaseCompatibilityTests
{
    [Fact]
    public void Default_compatibility_level_matches_the_legacy_database() =>
        Assert.Equal(120, new DatabaseOptions().CompatibilityLevel);

    [Fact]
    public void Registered_context_translates_a_large_id_list_without_openjson()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = "Server=unused;Database=unused;Integrated Security=true;TrustServerCertificate=true",
            })
            .Build();
        var services = new ServiceCollection().AddLogging().AddSingleton<IConfiguration>(configuration);
        services.AddInfrastructure(configuration);
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var ids = Enumerable.Range(1, 3000).ToList();
        var sql = context.Set<Employee>().Where(e => ids.Contains(e.EmployeeId)).ToQueryString();

        Assert.DoesNotContain("OPENJSON", sql, StringComparison.OrdinalIgnoreCase);
    }
}
