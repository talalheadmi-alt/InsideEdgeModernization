using Acuative.InsideEdge.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Acuative.InsideEdge.UnitTests.Infrastructure;

/// <summary>An AppDbContext whose model can be inspected without a database (nothing connects).</summary>
internal static class TestModel
{
    public static AppDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer("Server=unused;Database=unused;Integrated Security=true;TrustServerCertificate=true")
            .Options);
}
