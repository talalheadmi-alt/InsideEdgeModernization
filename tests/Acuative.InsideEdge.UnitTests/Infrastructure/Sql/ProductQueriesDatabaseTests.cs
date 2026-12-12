using Acuative.InsideEdge.Application.Setup.Products.Contracts;
using Acuative.InsideEdge.Application.Setup.Products.Services;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Products.Queries;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>
/// Every read of the Products screen and its popups against a local copy of the legacy database, compared with the rows
/// the same reads returned before a change (see <see cref="ResultSnapshot"/>). Inputs are picked from the data by plain
/// lookups that do not use the code under test. Reads only, inside a transaction that is rolled back.
/// </summary>
[Collection(LocalDatabaseCollection.Name)]
public sealed class ProductQueriesDatabaseTests
{
    private const int PageSize = 50;

    private static ProductQueries Create(LocalDatabase db) => new(db.Dapper, db.Context);

    [LocalDatabaseFact]
    public async Task Product_reads_return_the_recorded_rows()
    {
        await using var db = await LocalDatabase.OpenAsync();
        var queries = Create(db);
        var snapshot = new ResultSnapshot("ProductQueries");

        // Products of every kind: the first ones, bundles, components, with history, with comments, inactive, with trailing
        // spaces stored in the id, in use by each checked table, with assembly transfers, of an inactive manufacturer.
        var products = await db.QueryAsync<ProductKey>(
            "SELECT p.[idty_product_id] AS ProductKeyValue, p.[product_id] AS StoredId, p.[manuf_id] AS ManufacturerId FROM [dbo].[product] p WHERE p.[idty_product_id] IN (" +
            "SELECT TOP (8) [idty_product_id] FROM [dbo].[product] ORDER BY [idty_product_id] " +
            "UNION SELECT [idty_product_id] FROM (SELECT TOP (5) x.[idty_product_id] FROM [dbo].[product] x INNER JOIN [dbo].[bundled_prod] b ON b.[bundled_prod_id] = x.[product_id] AND b.[bundled_manuf_id] = x.[manuf_id] GROUP BY x.[idty_product_id] ORDER BY COUNT(*) DESC, x.[idty_product_id]) a " +
            "UNION SELECT [idty_product_id] FROM (SELECT TOP (5) x.[idty_product_id] FROM [dbo].[product] x INNER JOIN [dbo].[bundled_prod] b ON b.[product_id] = x.[product_id] AND b.[manuf_id] = x.[manuf_id] GROUP BY x.[idty_product_id] ORDER BY COUNT(*) DESC, x.[idty_product_id]) b " +
            "UNION SELECT [idty_product_id] FROM (SELECT TOP (5) x.[idty_product_id] FROM [dbo].[product] x INNER JOIN [dbo].[prod_chg] h ON h.[product_id] = x.[product_id] AND h.[manuf_id] = x.[manuf_id] GROUP BY x.[idty_product_id] ORDER BY COUNT(*) DESC, x.[idty_product_id]) c " +
            "UNION SELECT [idty_product_id] FROM (SELECT TOP (5) x.[idty_product_id] FROM [dbo].[product] x INNER JOIN [dbo].[prod_int_comments] n ON n.[product_id] = x.[product_id] AND n.[manuf_id] = x.[manuf_id] GROUP BY x.[idty_product_id] ORDER BY COUNT(*) DESC, x.[idty_product_id]) d " +
            "UNION SELECT [idty_product_id] FROM (SELECT TOP (3) [idty_product_id] FROM [dbo].[product] WHERE [active_ind] <> 'Y' ORDER BY [idty_product_id]) e " +
            "UNION SELECT [idty_product_id] FROM (SELECT TOP (3) [idty_product_id] FROM [dbo].[product] WHERE DATALENGTH([product_id]) > LEN([product_id]) ORDER BY [idty_product_id]) f " +
            "UNION SELECT [idty_product_id] FROM (SELECT TOP (2) x.[idty_product_id] FROM [dbo].[product] x WHERE EXISTS (SELECT 1 FROM [dbo].[emp_rma_seg] r WHERE r.[product_id] = x.[product_id] AND r.[manuf_id] = x.[manuf_id]) ORDER BY x.[idty_product_id]) g " +
            "UNION SELECT [idty_product_id] FROM (SELECT TOP (2) x.[idty_product_id] FROM [dbo].[product] x WHERE EXISTS (SELECT 1 FROM [dbo].[prod_vndr] r WHERE r.[product_id] = x.[product_id] AND r.[manuf_id] = x.[manuf_id]) ORDER BY x.[idty_product_id]) h " +
            "UNION SELECT [idty_product_id] FROM (SELECT TOP (2) x.[idty_product_id] FROM [dbo].[product] x WHERE EXISTS (SELECT 1 FROM [dbo].[prod_whse] r WHERE r.[product_id] = x.[product_id] AND r.[manuf_id] = x.[manuf_id]) ORDER BY x.[idty_product_id] DESC) i " +
            "UNION SELECT [idty_product_id] FROM (SELECT TOP (2) x.[idty_product_id] FROM (SELECT TOP (50) o.[ops_tkt_num] FROM [dbo].[order_product] o WHERE o.[status_cd] NOT IN ('C', 'X') " +
            "AND EXISTS (SELECT 1 FROM [dbo].[order_prod_seg_ser] s WHERE s.[ops_tkt_num] = o.[ops_tkt_num]) ORDER BY o.[ops_tkt_num]) t INNER JOIN [dbo].[order_prod_seg_ser] s ON s.[ops_tkt_num] = t.[ops_tkt_num] " +
            "INNER JOIN [dbo].[product] x ON x.[product_id] = s.[product_id] AND x.[manuf_id] = s.[manuf_id] GROUP BY x.[idty_product_id] ORDER BY x.[idty_product_id]) j " +
            "UNION SELECT [idty_product_id] FROM (SELECT TOP (2) x.[idty_product_id] FROM [dbo].[product] x WHERE EXISTS (SELECT 1 FROM [dbo].[prod_xfer_seg] s WHERE s.[product_id] = x.[product_id] AND s.[manuf_id] = x.[manuf_id] AND s.[reason_cd_type] IN ('ASM', 'DIS')) ORDER BY x.[idty_product_id]) k " +
            "UNION SELECT [idty_product_id] FROM (SELECT TOP (2) x.[idty_product_id] FROM [dbo].[product] x INNER JOIN [dbo].[manufacturer] m ON m.[manuf_id] = x.[manuf_id] WHERE m.[active_ind] <> 'Y' ORDER BY x.[idty_product_id]) l" +
            ") ORDER BY p.[idty_product_id];");
        Assert.True(products.Count > 20);

        var manufacturers = await db.QueryAsync<int>(
            "SELECT [manuf_id] FROM (SELECT TOP (3) [manuf_id] FROM [dbo].[manufacturer] WHERE [active_ind] = 'Y' ORDER BY [manuf_id]) a " +
            "UNION SELECT [manuf_id] FROM (SELECT TOP (3) [manuf_id] FROM [dbo].[manufacturer] WHERE [active_ind] <> 'Y' ORDER BY [manuf_id]) b ORDER BY [manuf_id];");
        var unknownManufacturer = (await db.QueryAsync<int>("SELECT ISNULL(MAX([manuf_id]), 0) + 1000 FROM [dbo].[manufacturer];")).Single();
        var classes = await db.QueryAsync<string>(
            "SELECT TOP (3) RTRIM([prod_class_cd]) FROM [dbo].[product] WHERE [prod_class_cd] IS NOT NULL GROUP BY [prod_class_cd] ORDER BY COUNT(*) DESC, [prod_class_cd];");
        var idPrefixes = await db.QueryAsync<string>(
            "SELECT TOP (3) LEFT([product_id], 2) FROM [dbo].[product] WHERE LEN([product_id]) >= 4 GROUP BY LEFT([product_id], 2) ORDER BY COUNT(*) DESC, LEFT([product_id], 2);");
        var descriptionPrefixes = await db.QueryAsync<string>(
            "SELECT TOP (3) LEFT([product_desc], 3) FROM [dbo].[product] WHERE LEN([product_desc]) >= 5 GROUP BY LEFT([product_desc], 3) ORDER BY COUNT(*) DESC, LEFT([product_desc], 3);");
        var phrases = await db.QueryAsync<string>(
            "SELECT TOP (2) SUBSTRING([product_desc], 3, 5) FROM [dbo].[product] WHERE LEN([product_desc]) >= 10 ORDER BY [idty_product_id];");
        var underscoreId = (await db.QueryAsync<string>(
            "SELECT TOP (1) LEFT([product_id], CHARINDEX('_', [product_id])) FROM [dbo].[product] WHERE CHARINDEX('_', [product_id]) > 1 ORDER BY [idty_product_id];")).SingleOrDefault() ?? "A_";
        var total = (await db.QueryAsync<int>("SELECT COUNT(*) FROM [dbo].[product];")).Single();
        Assert.NotEmpty(classes);
        Assert.NotEmpty(idPrefixes);

        // ---- List ----
        await snapshot.AddAsync("list: defaults", () => queries.SearchAsync(Criteria()));
        await snapshot.AddAsync("list: active only", () => queries.SearchAsync(Criteria() with { ActiveOnly = true }));
        await snapshot.AddAsync("list: page 2", () => queries.SearchAsync(Criteria() with { Skip = PageSize }));
        await snapshot.AddAsync("list: last partial page", () => queries.SearchAsync(Criteria() with { Skip = total - 7 }));
        await snapshot.AddAsync("list: past the end", () => queries.SearchAsync(Criteria() with { Skip = total + 100 }));
        await snapshot.AddAsync("list: one row", () => queries.SearchAsync(Criteria() with { Take = 1, Skip = 3 }));
        foreach (var key in ProductText.SortFields.Append("PRODUCTDESC").Append("notAColumn"))
        {
            await snapshot.AddAsync($"list: by {key}", () => queries.SearchAsync(Criteria() with { SortBy = key }));
            await snapshot.AddAsync($"list: by {key} descending", () => queries.SearchAsync(Criteria() with { SortBy = key, SortDescending = true, Skip = PageSize }));
        }

        foreach (var prefix in idPrefixes.Concat([underscoreId, "?1", "%", "[", "ZZQX"]))
        {
            var pattern = ProductService.LikePattern(prefix, contains: false);
            await snapshot.AddAsync($"list: id '{prefix}'", () => queries.SearchAsync(Criteria(ProductSearchModes.ProductId, pattern)));
            snapshot.Add($"list: id '{prefix}' active by description", await queries.SearchAsync(
                Criteria(ProductSearchModes.ProductId, pattern) with { ActiveOnly = true, SortBy = "productDesc" }));
        }

        await snapshot.AddAsync("list: raw id pattern", () => queries.SearchAsync(Criteria(ProductSearchModes.ProductId, idPrefixes[0] + "%")));
        foreach (var prefix in descriptionPrefixes.Concat(["%%%", "zzq"]))
        {
            await snapshot.AddAsync($"list: description '{prefix}'", () => queries.SearchAsync(Criteria(ProductSearchModes.ProductDesc, ProductService.LikePattern(prefix, contains: false))));
        }

        foreach (var code in classes.Concat([classes[0].ToLowerInvariant(), classes[0] + " ", "ZZZ", string.Empty]))
        {
            await snapshot.AddAsync($"list: class '{code}'", () => queries.SearchAsync(Criteria(ProductSearchModes.ProdClassCd, code)));
            await snapshot.AddAsync($"list: class '{code}' active", () => queries.SearchAsync(Criteria(ProductSearchModes.ProdClassCd, code) with { ActiveOnly = true }));
        }

        foreach (var phrase in phrases.Concat([idPrefixes[0], "_", "[x", "nothing!!"]))
        {
            await snapshot.AddAsync($"list: phrase '{phrase}'", () => queries.SearchAsync(Criteria(ProductSearchModes.ContainedPhrase, ProductService.LikePattern(phrase, contains: true))));
        }

        await snapshot.AddAsync("list: unrecognised mode", () => queries.SearchAsync(Criteria("other", "AB%")));
        await snapshot.AddAsync("list: mode in other case", () => queries.SearchAsync(Criteria("PRODUCTID", "AB%")));

        // ---- Products ----
        foreach (var product in products)
        {
            var id = product.StoredId.TrimEnd();
            var manufacturerId = product.ManufacturerId;
            var label = $"{id}|{manufacturerId}";
            snapshot.Add($"find {label}", await queries.FindAsync(product.ProductKeyValue));
            snapshot.Add($"find by id {label}", await queries.FindByIdAsync(id, manufacturerId));
            snapshot.Add($"exists {label}", await queries.ExistsAsync(id, manufacturerId));
            snapshot.Add($"usage {label}", await queries.GetUsageAsync(id, manufacturerId));
            snapshot.Add($"history {label}", await queries.GetHistoryAsync(id, manufacturerId));
            snapshot.Add($"components {label}", await queries.GetComponentsAsync(id, manufacturerId));
            snapshot.Add($"assembly transfers {label}", await queries.HasAssemblyTransfersAsync(id, manufacturerId));
            snapshot.Add($"active part {label}", await queries.FindActivePartAsync(id, manufacturerId));
            snapshot.Add($"comments {label}", await queries.GetCommentsAsync(id, manufacturerId));
        }

        // Stored ids with trailing spaces, lower case and an unknown manufacturer.
        foreach (var product in products.Where(p => p.StoredId.Length > p.StoredId.TrimEnd().Length).Take(2))
        {
            var label = $"{product.StoredId.TrimEnd()}|{product.ManufacturerId}";
            snapshot.Add($"find by stored id {label}", await queries.FindByIdAsync(product.StoredId, product.ManufacturerId));
            snapshot.Add($"exists stored id {label}", await queries.ExistsAsync(product.StoredId, product.ManufacturerId));
            snapshot.Add($"comments stored id {label}", await queries.GetCommentsAsync(product.StoredId, product.ManufacturerId));
        }

        var first = products[0];
        var firstId = first.StoredId.TrimEnd();
        snapshot.Add("find by id in lower case", await queries.FindByIdAsync(firstId.ToLowerInvariant(), first.ManufacturerId));
        snapshot.Add("exists in lower case", await queries.ExistsAsync(firstId.ToLowerInvariant(), first.ManufacturerId));
        snapshot.Add("find by id with a trailing space", await queries.FindByIdAsync(firstId + " ", first.ManufacturerId));
        snapshot.Add("find by id of another manufacturer", await queries.FindByIdAsync(firstId, unknownManufacturer));
        foreach (var key in new[] { 0, -1, int.MaxValue })
        {
            snapshot.Add($"find {key}", await queries.FindAsync(key));
        }

        foreach (var id in new[] { "NO SUCH PRODUCT ZZQ", string.Empty, "%" })
        {
            snapshot.Add($"find by id '{id}'", await queries.FindByIdAsync(id, first.ManufacturerId));
            snapshot.Add($"exists '{id}'", await queries.ExistsAsync(id, first.ManufacturerId));
            snapshot.Add($"usage '{id}'", await queries.GetUsageAsync(id, first.ManufacturerId));
            snapshot.Add($"history '{id}'", await queries.GetHistoryAsync(id, first.ManufacturerId));
            snapshot.Add($"components '{id}'", await queries.GetComponentsAsync(id, first.ManufacturerId));
            snapshot.Add($"assembly transfers '{id}'", await queries.HasAssemblyTransfersAsync(id, first.ManufacturerId));
            snapshot.Add($"active part '{id}'", await queries.FindActivePartAsync(id, first.ManufacturerId));
            snapshot.Add($"comments '{id}'", await queries.GetCommentsAsync(id, first.ManufacturerId));
        }

        // ---- Manufacturers and dropdowns ----
        foreach (var manufacturerId in manufacturers.Append(unknownManufacturer).Append(0))
        {
            snapshot.Add($"active manufacturer {manufacturerId}", await queries.IsActiveManufacturerAsync(manufacturerId));
        }

        snapshot.Add("manufacturers", await queries.GetManufacturersAsync());
        snapshot.Add("product classes", await queries.GetProductClassesAsync());
        snapshot.Add("stocking codes", await queries.GetStockingCodesAsync());
        snapshot.Add("inventory types", await queries.GetInventoryTypesAsync());
        snapshot.Add("tax codes", await queries.GetTaxCodesAsync());
        snapshot.Add("memo codes", await queries.GetMemoCodesAsync());

        // ---- Component part search ----
        foreach (var prefix in idPrefixes.Concat([underscoreId, "?1", "%", "[", "ZZQX"]))
        {
            var pattern = ProductService.LikePattern(prefix, contains: false);
            snapshot.Add($"parts '{prefix}'", await queries.FindPartCandidatesAsync(pattern, ProductText.PartSearchLimit));
            snapshot.Add($"parts '{prefix}' take 3", await queries.FindPartCandidatesAsync(pattern, 3));
        }

        snapshot.Verify();
    }

    private static ProductSearchCriteria Criteria(string? mode = null, string? value = null) => new(mode, value, null, false, false, 0, PageSize);

    private sealed record ProductKey(int ProductKeyValue, string StoredId, int ManufacturerId);
}
