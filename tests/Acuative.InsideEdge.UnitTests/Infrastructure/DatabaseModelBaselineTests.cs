using System.Runtime.CompilerServices;
using System.Text;
using Acuative.InsideEdge.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Acuative.InsideEdge.UnitTests.Infrastructure;

/// <summary>
/// Preservation checks for the backend naming cleanup: renaming CLR identifiers must not change the database model.
/// 1. The EF Core model has no differences from AppDbContextModelSnapshot (so no migration would be generated).
/// 2. The mapped schema (keyed by schema.table + column, never by CLR names) equals the checked-in baseline.
/// To regenerate the baseline deliberately, set INSIDEEDGE_UPDATE_SCHEMA_BASELINE=1 and run this test.
/// </summary>
public sealed class DatabaseModelBaselineTests
{
    private const string BaselineFileName = "DatabaseSchemaBaseline.txt";

    [Fact]
    public void Model_has_no_pending_changes_against_the_snapshot()
    {
        using var context = TestModel.CreateContext();

        var migrationsAssembly = context.GetService<IMigrationsAssembly>();
        var differ = context.GetService<IMigrationsModelDiffer>();
        var initializer = context.GetService<IModelRuntimeInitializer>();

        var snapshotModel = migrationsAssembly.ModelSnapshot?.Model;
        Assert.NotNull(snapshotModel);
        if (snapshotModel is IMutableModel mutable)
        {
            snapshotModel = mutable.FinalizeModel();
        }

        snapshotModel = initializer.Initialize(snapshotModel);

        var currentModel = context.GetService<IDesignTimeModel>().Model;

        var operations = differ.GetDifferences(
            snapshotModel.GetRelationalModel(),
            currentModel.GetRelationalModel());

        Assert.True(
            operations.Count == 0,
            "The EF Core model differs from AppDbContextModelSnapshot: "
            + string.Join(", ", operations.Select(o => o.GetType().Name)));
    }

    [Fact]
    public void Mapped_schema_matches_the_rename_independent_baseline()
    {
        var actual = BuildSchemaBaseline();

        if (Environment.GetEnvironmentVariable("INSIDEEDGE_UPDATE_SCHEMA_BASELINE") == "1")
        {
            File.WriteAllText(SourceBaselinePath(), actual, new UTF8Encoding(false));
        }

        var expected = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Infrastructure", BaselineFileName));

        Assert.Equal(Normalize(expected), Normalize(actual));
    }

    [Fact]
    public void Baseline_is_keyed_by_table_and_column_not_clr_names()
    {
        var actual = BuildSchemaBaseline();

        Assert.Contains("table dbo.", actual);
        Assert.Contains("  column ", actual);
    }

    private static string BuildSchemaBaseline()
    {
        using var context = TestModel.CreateContext();
        var relational = context.GetService<IDesignTimeModel>().Model.GetRelationalModel();

        var sb = new StringBuilder();
        sb.AppendLine("# Rename-independent database schema baseline. Format: table <schema>.<table>; column <name> | <store type> | NULL/NOT NULL | [PK n].");

        var relations = relational.Tables.Cast<ITableBase>()
            .Concat(relational.Views)
            .OrderBy(t => t.Schema ?? string.Empty, StringComparer.Ordinal)
            .ThenBy(t => t.Name, StringComparer.Ordinal);

        foreach (var table in relations)
        {
            var kind = table is IView ? "view" : "table";
            sb.AppendLine($"{kind} {table.Schema ?? "(default)"}.{table.Name}");

            var keyColumns = (table as ITable)?.PrimaryKey?.Columns.Select(c => c.Name).ToList() ?? [];

            foreach (var column in table.Columns.OrderBy(c => c.Name, StringComparer.Ordinal))
            {
                var key = keyColumns.IndexOf(column.Name);
                var keyText = key >= 0 ? $" | PK {key + 1}" : string.Empty;
                sb.AppendLine($"  column {column.Name} | {column.StoreType} | {(column.IsNullable ? "NULL" : "NOT NULL")}{keyText}");
            }
        }

        return sb.ToString();
    }

    private static string Normalize(string text) => text.Replace("\r\n", "\n").TrimEnd();

    private static string SourceBaselinePath([CallerFilePath] string callerFile = "") =>
        Path.Combine(Path.GetDirectoryName(callerFile)!, BaselineFileName);
}
