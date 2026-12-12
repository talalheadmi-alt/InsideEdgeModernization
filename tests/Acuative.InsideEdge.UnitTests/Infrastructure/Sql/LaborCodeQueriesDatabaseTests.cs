using Acuative.InsideEdge.Application.Setup.Labor.Contracts;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Labor.Queries;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>Every read of the Labor Codes screen against a local copy of the legacy database (see <see cref="ResultSnapshot"/>).</summary>
[Collection(LocalDatabaseCollection.Name)]
public sealed class LaborCodeQueriesDatabaseTests
{
    [LocalDatabaseFact]
    public async Task Labor_code_reads_return_the_recorded_rows()
    {
        await using var db = await LocalDatabase.OpenAsync();
        var queries = new LaborCodeQueries(db.Context);
        var snapshot = new ResultSnapshot("LaborCodeQueries");

        var codes = await db.QueryAsync<string>("SELECT TOP (6) RTRIM([labor_cd]) FROM [dbo].[labor] ORDER BY [last_update_dt] DESC, [labor_cd];");
        var classes = await db.QueryAsync<string>("SELECT DISTINCT RTRIM([labor_class_cd]) FROM [dbo].[labor] WHERE [labor_class_cd] IS NOT NULL ORDER BY 1;");
        Assert.NotEmpty(codes);
        Assert.NotEmpty(classes);

        snapshot.Add("defaults", await queries.SearchAsync(new LaborCodeSearch()));
        snapshot.Add("page 4 of 25, active only", await queries.SearchAsync(new LaborCodeSearch { Page = 4, PageSize = 25, ActiveOnly = true }));
        foreach (var key in LaborCodeQueries.SortFields.Append("notAColumn"))
        {
            snapshot.Add($"by {key}", await queries.SearchAsync(new LaborCodeSearch { SortBy = key }));
            snapshot.Add($"by {key} descending", await queries.SearchAsync(new LaborCodeSearch { SortBy = key, Descending = true, Page = 2 }));
        }

        foreach (var text in new[] { "A", "IN", "1", "%", "_", "zz" }.Concat(codes.Select(c => c[..Math.Min(3, c.Length)])).Distinct(StringComparer.Ordinal))
        {
            snapshot.Add($"code '{text}'", await queries.SearchAsync(new LaborCodeSearch { Text = text }));
            snapshot.Add($"description '{text}'", await queries.SearchAsync(new LaborCodeSearch { SearchBy = LaborCodeText.SearchByDescription, Text = text }));
        }

        foreach (var classCd in classes.Append("ZZ"))
        {
            snapshot.Add($"class {classCd}", await queries.SearchAsync(new LaborCodeSearch { SearchBy = LaborCodeText.SearchByClass, LaborClassCd = classCd, PageSize = 200 }));
        }

        foreach (var code in codes.Append("NO SUCH"))
        {
            snapshot.Add($"{code} exists", await queries.ExistsAsync(code));
        }

        snapshot.Add("labor types", await queries.GetActiveLaborTypesAsync());
        snapshot.Add("labor classes", await queries.GetActiveLaborClassesAsync());
        snapshot.Add("tax codes", await queries.GetActiveTaxCodesAsync());
        snapshot.Add("labor type names", await queries.GetLaborTypeNamesAsync());
        snapshot.Add("labor class names", await queries.GetLaborClassNamesAsync());
        snapshot.Add("tax code type names", await queries.GetTaxCodeTypeNamesAsync());

        snapshot.Verify();
    }
}
