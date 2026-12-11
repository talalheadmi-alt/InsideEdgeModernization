using Acuative.InsideEdge.Infrastructure.Persistence;
using Acuative.InsideEdge.UnitTests.Infrastructure.Sql;
using Microsoft.EntityFrameworkCore;

namespace Acuative.InsideEdge.UnitTests.Infrastructure;

/// <summary>An AppDbContext whose model can be inspected without a database (nothing connects).</summary>
internal static class TestModel
{
    public static AppDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer("Server=unused;Database=unused;Integrated Security=true;TrustServerCertificate=true")
            .Options);

    /// <summary>
    /// An AppDbContext whose LINQ queries return the given results in order (see <see cref="RecordingDapperContext"/>):
    /// a table of rows, with its columns in the order of the query's projection, or a single value.
    /// </summary>
    public static AppDbContext WithRows(params object?[] results) => new RecordingDapperContext(results).CreateContext();

    /// <summary>The name of employee 7, as the LINQ name lookup of the setup lists reads it (id, last name, first name).</summary>
    public static System.Data.DataTable EmployeeSeven() => SqlBaseline.Rows(new { EmpId = 7, LastName = "Doe", FirstName = "John" });
}
