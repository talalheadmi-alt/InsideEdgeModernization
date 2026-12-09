using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Acuative.InsideEdge.Infrastructure.Persistence;

public sealed class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    private const string LocalDevelopmentDatabase =
        @"Server=(localdb)\MSSQLLocalDB;Database=InsideEdge_Dev;Trusted_Connection=True;TrustServerCertificate=True";

    public AppDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("INSIDEEDGE_CONNECTION_STRING") is { Length: > 0 } configured
            ? configured
            : LocalDevelopmentDatabase;

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(connectionString, sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", AppDbContext.AuthSchema))
            .Options;

        return new AppDbContext(options);
    }
}
