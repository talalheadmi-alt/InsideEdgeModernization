using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Labor.Contracts;
using Acuative.InsideEdge.Infrastructure.Persistence;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Labor.Queries;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>Every command of the Labor Codes screen, for each search, sort and value shape, checked against Baselines/LaborCodeQueries.sql.txt.</summary>
public sealed class LaborCodeQueriesSqlTests
{
    [Fact]
    public async Task Labor_code_sql_matches_its_baseline()
    {
        var baseline = new SqlBaseline("LaborCodeQueries");
        var rows = SqlBaseline.Rows(Row("INST", "INSTALL", "Y", 99, new DateTime(2026, 1, 2)), Row("REM", "REMOVE", "N", 98, new DateTime(2026, 1, 3)));

        await baseline.RunAsync("search: defaults", (d, c) => Queries(d, c).SearchAsync(new LaborCodeSearch()), 0);
        await baseline.RunAsync("search: defaults, with rows", (d, c) => Queries(d, c).SearchAsync(new LaborCodeSearch()), 2, rows);
        await baseline.RunAsync("search: code with LIKE characters", (d, c) => Queries(d, c).SearchAsync(new LaborCodeSearch { Text = " O'Br_%[x\\ " }), 0);
        await baseline.RunAsync(
            "search: description, active only, page 3 of 25",
            (d, c) => Queries(d, c).SearchAsync(new LaborCodeSearch { SearchBy = LaborCodeText.SearchByDescription, Text = "Install", ActiveOnly = true, Page = 3, PageSize = 25 }), 0);
        await baseline.RunAsync("search: description without text", (d, c) => Queries(d, c).SearchAsync(new LaborCodeSearch { SearchBy = LaborCodeText.SearchByDescription, Text = "  " }), 0);
        await baseline.RunAsync("search: class", (d, c) => Queries(d, c).SearchAsync(new LaborCodeSearch { SearchBy = LaborCodeText.SearchByClass, LaborClassCd = " IN " }), 0);
        await baseline.RunAsync("search: class without a class", (d, c) => Queries(d, c).SearchAsync(new LaborCodeSearch { SearchBy = LaborCodeText.SearchByClass, Text = "IN" }), 0);
        foreach (var key in LaborCodeQueries.SortFields.Append("notAColumn"))
        {
            await baseline.RunAsync($"search: sorted by {key} descending", (d, c) => Queries(d, c).SearchAsync(new LaborCodeSearch { SortBy = key, Descending = true }), 0);
        }

        await baseline.RunAsync("search: sorted by laborDesc ascending", (d, c) => Queries(d, c).SearchAsync(new LaborCodeSearch { SortBy = "laborDesc" }), 0);
        await baseline.RunAsync("exists", (d, c) => Queries(d, c).ExistsAsync("INST"), false);
        await baseline.RunAsync("active labor types", (d, c) => Queries(d, c).GetActiveLaborTypesAsync());
        await baseline.RunAsync("active labor classes", (d, c) => Queries(d, c).GetActiveLaborClassesAsync());
        await baseline.RunAsync("active tax codes", (d, c) => Queries(d, c).GetActiveTaxCodesAsync());
        await baseline.RunAsync("labor type names", (d, c) => Queries(d, c).GetLaborTypeNamesAsync());
        await baseline.RunAsync("labor class names", (d, c) => Queries(d, c).GetLaborClassNamesAsync());
        await baseline.RunAsync("tax code type names", (d, c) => Queries(d, c).GetTaxCodeTypeNamesAsync());

        baseline.Verify();
    }

    /// <summary>A row of the list query, its columns in the order of the LINQ projection.</summary>
    private static object Row(string code, string description, string active, int userId, DateTime updated) => new
    {
        LaborCd = code,
        LaborDesc = description,
        LaborTypeCd = "LAB",
        LaborTypeDesc = (string?)"LABOR",
        LaborClassCd = (string?)null,
        LaborClassDesc = (string?)null,
        TaxCdType = (string?)null,
        ListPrice = (decimal?)10m,
        Etc = (decimal?)null,
        NumOfTrips = (short?)1,
        ActiveInd = active,
        CommonInd = (string?)"N",
        RestrictedInd = (string?)null,
        LastUpdateUserId = userId,
        LastUpdateDt = updated,
    };

    private static LaborCodeQueries Queries(IDapperContext dapper, AppDbContext context) => new(context);
}
