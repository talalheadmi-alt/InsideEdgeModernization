using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.EntityFrameworkCore;

namespace Acuative.InsideEdge.Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public const string LegacySchema = "dbo";
    public const string AuthSchema = "auth";
    public const string LogSchema = "log";

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        RegisterLegacyFunctions(modelBuilder);
        base.OnModelCreating(modelBuilder);
    }

    // Legacy scalar functions, with their exact parameter and return store types.
    private static void RegisterLegacyFunctions(ModelBuilder modelBuilder)
    {
        var region = modelBuilder.HasDbFunction(typeof(DatabaseFunctions).GetMethod(nameof(DatabaseFunctions.GetRegion))!)
            .HasName("f_get_region").HasSchema(LegacySchema).HasStoreType("smallint");
        region.HasParameter("zip").HasStoreType("char(9)");
        region.HasParameter("countryCode").HasStoreType("char(3)");

        var dispatchZone = modelBuilder.HasDbFunction(typeof(DatabaseFunctions).GetMethod(nameof(DatabaseFunctions.GetDispatchZone))!)
            .HasName("f_get_dispatch_zone").HasSchema(LegacySchema).HasStoreType("smallint");
        dispatchZone.HasParameter("zip").HasStoreType("char(9)");
        dispatchZone.HasParameter("countryCode").HasStoreType("char(3)");

        var concat = modelBuilder.HasDbFunction(typeof(DatabaseFunctions).GetMethod(nameof(DatabaseFunctions.Concat))!)
            .HasName("f_concat").HasSchema(LegacySchema).HasStoreType("varchar(3000)");
        concat.HasParameter("first").HasStoreType("varchar(2000)");
        concat.HasParameter("separator").HasStoreType("varchar(1000)");
        concat.HasParameter("second").HasStoreType("varchar(2000)");
    }
}
