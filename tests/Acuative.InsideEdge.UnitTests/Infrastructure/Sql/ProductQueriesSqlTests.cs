using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Products.Contracts;
using Acuative.InsideEdge.Infrastructure.Persistence;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Products.Queries;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>
/// Every read and every ExecuteUpdate, ExecuteDelete and raw command of the Products screen and its popups
/// (ProductQueries), checked against Baselines/ProductQueries.sql.txt. The inserts run through SaveChanges, which the
/// recording connection cannot serve; ProductQueriesWriteDatabaseTests covers them.
/// </summary>
public sealed class ProductQueriesSqlTests
{
    private static readonly byte[] Version = [0, 0, 0, 0, 0, 0, 0, 9];

    [Fact]
    public async Task Product_sql_matches_its_baseline()
    {
        var baseline = new SqlBaseline("ProductQueries");

        await baseline.RunAsync("list: defaults", (d, c) => Queries(d, c).SearchAsync(Criteria(null, null, null)), 0);
        await baseline.RunAsync("list: product id, active only", (d, c) => Queries(d, c).SearchAsync(Criteria(ProductSearchModes.ProductId, "AB%", null) with { ActiveOnly = true }), 0);
        await baseline.RunAsync("list: product desc, by description descending", (d, c) => Queries(d, c).SearchAsync(
            Criteria(ProductSearchModes.ProductDesc, "CABLE%", "productDesc") with { SortDescending = true }), 0);
        await baseline.RunAsync("list: class, by manufacturer name", (d, c) => Queries(d, c).SearchAsync(Criteria(ProductSearchModes.ProdClassCd, "HW", "manufName")), 0);
        await baseline.RunAsync("list: contained phrase, by product id", (d, c) => Queries(d, c).SearchAsync(Criteria(ProductSearchModes.ContainedPhrase, "%X%", "productId")), 0);
        await baseline.RunAsync("list: mode without a value", (d, c) => Queries(d, c).SearchAsync(Criteria(ProductSearchModes.ProductId, null, "PRODUCTDESC")), 0);
        await baseline.RunAsync("list: unknown mode, unknown sort", (d, c) => Queries(d, c).SearchAsync(Criteria("PRODUCTID", "AB%", "nothing")), 0);
        await baseline.RunAsync("product by key", (d, c) => Queries(d, c).FindAsync(7));
        await baseline.RunAsync("product by id", (d, c) => Queries(d, c).FindByIdAsync("AB-1", 3));
        await baseline.RunAsync("product exists", (d, c) => Queries(d, c).ExistsAsync("AB-1", 3), false);
        await baseline.RunAsync("active manufacturer", (d, c) => Queries(d, c).IsActiveManufacturerAsync(3), false);
        await baseline.RunAsync("manufacturers", (d, c) => Queries(d, c).GetManufacturersAsync());
        await baseline.RunAsync("product classes", (d, c) => Queries(d, c).GetProductClassesAsync());
        await baseline.RunAsync("stocking codes", (d, c) => Queries(d, c).GetStockingCodesAsync());
        await baseline.RunAsync("inventory types", (d, c) => Queries(d, c).GetInventoryTypesAsync());
        await baseline.RunAsync("tax codes", (d, c) => Queries(d, c).GetTaxCodesAsync());
        await baseline.RunAsync("memo codes", (d, c) => Queries(d, c).GetMemoCodesAsync());
        await baseline.RunAsync("usage", (d, c) => Queries(d, c).GetUsageAsync("AB-1", 3), false, false, false, false);
        await baseline.RunAsync("history", (d, c) => Queries(d, c).GetHistoryAsync("AB-1", 3));
        await baseline.RunAsync("components", (d, c) => Queries(d, c).GetComponentsAsync("AB-1", 3));
        await baseline.RunAsync("assembly transfers", (d, c) => Queries(d, c).HasAssemblyTransfersAsync("AB-1", 3), false);
        await baseline.RunAsync("part candidates", (d, c) => Queries(d, c).FindPartCandidatesAsync("AB%", 100));
        await baseline.RunAsync("active part", (d, c) => Queries(d, c).FindActivePartAsync("AB-1", 3));
        await baseline.RunAsync("comments", (d, c) => Queries(d, c).GetCommentsAsync("AB-1", 3));

        await baseline.RunAsync("save: insert", (d, c) => Queries(d, c).SaveAsync(Values(), true, null, 15));
        await baseline.RunAsync("save: update", (d, c) => Queries(d, c).SaveAsync(Values(), false, Version, 15), 1);
        await baseline.RunAsync("save: update with a stale version", (d, c) => Queries(d, c).SaveAsync(Values(), false, Version, 15), 0);
        await baseline.RunAsync("delete", (d, c) => Queries(d, c).DeleteAsync("AB-1", 3, Version), 1);
        await baseline.RunAsync("delete: stale", (d, c) => Queries(d, c).DeleteAsync("AB-1", 3, Version), 0);
        await baseline.RunAsync("components: comments, delete and update", (d, c) => Queries(d, c).SaveComponentsAsync("AB-1", 3, Plan(), 15), 1, 1, 1);
        await baseline.RunAsync("components: stale comments", (d, c) => Queries(d, c).SaveComponentsAsync("AB-1", 3, Plan(), 15), 0);
        await baseline.RunAsync("comment delete", (d, c) => Queries(d, c).DeleteCommentAsync("AB-1", 3, "2017-03-15 10:42:42.653", Version), 1);

        baseline.Verify();
    }

    private static ProductSearchCriteria Criteria(string? mode, string? value, string? sortBy) => new(mode, value, sortBy, false, false, 50, 25);

    private static ProductSaveValues Values() => new(
        "AB-1", 3, "CABLE", "INV", "STK", "HW", "N", 12.34m, 5m, 6m, "Y", "Y", "NOTE", "N", "TAX", "MTAX", "Y");

    private static ProductComponentPlan Plan() => new(
        true,
        "NOTE",
        Version,
        [new ProductComponentRemoval("CD-2", 4, Version)],
        [new ProductComponentChange("EF-3", 5, 2, "EF-0", 5, Version)],
        []);

    private static ProductQueries Queries(IDapperContext dapper, AppDbContext context) => new(dapper, context);
}
