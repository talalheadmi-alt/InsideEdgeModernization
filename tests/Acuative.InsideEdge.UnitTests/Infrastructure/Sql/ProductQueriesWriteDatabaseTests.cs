using Acuative.InsideEdge.Application.Setup.Products.Contracts;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Products.Queries;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>
/// Every write of the Products screen and its Components and Internal Comments popups against a local copy of the legacy
/// database, compared with the outcomes and rows recorded before a change (see <see cref="ResultSnapshot"/>). Each
/// scenario runs in its own transaction, which is always rolled back.
/// </summary>
[Collection(LocalDatabaseCollection.Name)]
public sealed class ProductQueriesWriteDatabaseTests
{
    private const string ProductColumns =
        "[product_id], DATALENGTH([product_id]) AS product_id_length, [manuf_id], [product_desc], [prod_inv_type_cd], [stocking_cd], [prod_class_cd], " +
        "[serial_ind], [mfg_list_price], [last_cost], [commission_base_amt], [countable_ind], [active_ind], [comments], [web_tech_order_ind], " +
        "[tech_order_qty], [bundled_prod_ind], [last_update_userid], [last_update_dt], [curr_timestamp], [entered_by], [entered_dt], [tax_cd_type], " +
        "[maint_tax_cd_type], [prod_360_consumable_ind], [product_name]";

    private const string HistoryColumns =
        "[product_id], [manuf_id], [last_changed_dt], [old_bundled_prod_ind], [new_bundled_prod_ind], [old_prod_inv_type_cd], [new_prod_inv_type_cd], " +
        "[old_countable_ind], [new_countable_ind], [old_active_ind], [new_active_ind], [old_mfg_list_price], [new_mfg_list_price], [last_update_userid], " +
        "[last_update_dt], [merged_to_product_id], [merged_to_manuf_id], [old_serial_ind], [new_serial_ind], [old_tax_cd_type], [new_tax_cd_type], " +
        "[old_maint_tax_cd_type], [new_maint_tax_cd_type], [old_prod_360_consumable_ind], [new_prod_360_consumable_ind]";

    private static readonly byte[] StaleVersion = [0, 0, 0, 0, 0, 0, 0, 1];

    private static ProductQueries Create(LocalDatabase db) => new(db.Dapper, db.Context);

    // ---- Product save (usp_i_u_product, with the version check before an update) ----

    [LocalDatabaseFact]
    public async Task Product_saves_write_the_recorded_rows()
    {
        var snapshot = new ResultSnapshot("ProductQueriesWrites");
        var newIds = await AbsentIdsAsync("ZZPARITY", 9);

        async Task Insert(string scenario, Func<Inputs, ProductSaveValues> values, string? readId = null)
        {
            await using var db = await LocalDatabase.OpenAsync();
            var inputs = await InputsAsync(db);
            var saved = values(inputs);
            await snapshot.AddOutcomeAsync(scenario, () => Create(db).SaveAsync(saved, isNew: true, rowVersion: null, inputs.UserId));
            snapshot.Add(scenario + ": product", await ProductRowsAsync(db, readId ?? saved.ProductId, saved.ManufId));
        }

        await Insert("insert", i => New(i, newIds[0]));
        await Insert("insert with empty tax codes, no class and no comments", i => New(i, newIds[1]) with
        {
            TaxCdType = string.Empty, MaintTaxCdType = string.Empty, ProdClassCd = null, Comments = null,
        });
        await Insert("insert with empty comments and null tax codes", i => New(i, newIds[2]) with { Comments = string.Empty, TaxCdType = null, MaintTaxCdType = null });
        await Insert("insert at maximum lengths", i => New(i, (newIds[3] + new string('X', 36))[..36]) with
        {
            ProductDesc = new string('D', ProductText.ProductDescMaxLength), Comments = new string('C', ProductText.CommentsMaxLength),
            MfgListPrice = 9999999.99m, SerialInd = "Y", CountableInd = "N", ActiveInd = "N", BundledProdInd = "Y", Prod360ConsumableInd = "N",
        });
        await Insert("insert with surrounding spaces in the id", i => New(i, "  " + newIds[4] + "  "), readId: "  " + newIds[4]);
        await Insert("insert with lower case codes", i => New(i, newIds[5]) with
        {
            ProdInvTypeCd = i.InventoryType.ToLowerInvariant(), StockingCd = i.StockingCode.ToLowerInvariant(), ProdClassCd = i.ProductClass.ToLowerInvariant(),
        });
        await Insert("insert with an unknown product class", i => New(i, newIds[6]) with { ProdClassCd = "Z#Q" });
        await Insert("insert with an unknown manufacturer", i => New(i, newIds[7]) with { ManufId = i.UnknownManufacturer });
        await Insert("insert with an unknown tax code", i => New(i, newIds[7]) with { TaxCdType = "NO SUCH TAX TYPE" });
        await Insert("insert with an empty stocking code", i => New(i, newIds[8]) with { StockingCd = string.Empty });

        // Insert of an id that exists: the procedure answers 2 and writes nothing.
        await using (var db = await LocalDatabase.OpenAsync())
        {
            var inputs = await InputsAsync(db);
            var existing = await ExistingValuesAsync(db, inputs.UpdateProduct);
            await snapshot.AddOutcomeAsync("insert of an existing product", () => Create(db).SaveAsync(existing with { ProductDesc = "CHANGED" }, true, null, inputs.UserId));
            snapshot.Add("insert of an existing product: product", await ProductRowsAsync(db, existing.ProductId, existing.ManufId));
            await snapshot.AddOutcomeAsync("insert of an existing product in lower case", () => Create(db).SaveAsync(
                existing with { ProductId = existing.ProductId.ToLowerInvariant() + " " }, true, null, inputs.UserId));
        }

        async Task Update(string scenario, string productKey, Func<ProductSaveValues, Inputs, ProductSaveValues> change, Func<byte[], byte[]?>? version = null)
        {
            await using var db = await LocalDatabase.OpenAsync();
            var inputs = await InputsAsync(db);
            var (id, manufacturerId) = productKey == "update" ? inputs.UpdateProduct : inputs.UntaxedProduct;
            var existing = await ExistingValuesAsync(db, (id, manufacturerId));
            var current = await VersionAsync(db, id, manufacturerId);
            var start = await NowAsync(db);
            var values = change(existing, inputs);
            await snapshot.AddOutcomeAsync(scenario, () => Create(db).SaveAsync(values, isNew: false, (version ?? (v => v))(current), inputs.UserId));
            snapshot.Add(scenario + ": product", await ProductRowsAsync(db, id, manufacturerId));
            snapshot.Add(scenario + ": history", await db.ReadRowsAsync(
                $"SELECT {HistoryColumns} FROM [dbo].[prod_chg] WHERE [product_id] = @id AND [manuf_id] = @manufacturerId AND [last_update_dt] >= @start ORDER BY [last_changed_dt];",
                new { id, manufacturerId, start }));
        }

        await Update("update unchanged", "update", (v, _) => v);
        await Update("update of the description only", "update", (v, _) => v with { ProductDesc = "PARITY DESCRIPTION", Comments = "PARITY COMMENT" });
        await Update("update of tracked values", "update", (v, i) => v with
        {
            MfgListPrice = v.MfgListPrice + 1.25m, ActiveInd = v.ActiveInd == "Y" ? "N" : "Y", SerialInd = v.SerialInd == "Y" ? "N" : "Y",
            TaxCdType = i.TaxType, MaintTaxCdType = i.OtherTaxType, Prod360ConsumableInd = "N", CountableInd = "N", BundledProdInd = "N",
            LastCost = 999m, CommissionBaseAmt = 999m,
        });
        await Update("update clearing the tax codes", "update", (v, _) => v with { TaxCdType = string.Empty, MaintTaxCdType = string.Empty });
        await Update("update of a product without tax codes, unchanged", "untaxed", (v, _) => v);
        await Update("update of a product without tax codes, setting them", "untaxed", (v, i) => v with { TaxCdType = i.TaxType, MaintTaxCdType = i.TaxType });
        await Update("update with a stale version", "update", (v, _) => v with { ProductDesc = "STALE" }, _ => StaleVersion);
        await Update("update without a version", "update", (v, _) => v with { ProductDesc = "NO VERSION" }, _ => null);
        await Update("update with an unknown product class", "update", (v, _) => v with { ProdClassCd = "Z#Q" });

        await using (var db = await LocalDatabase.OpenAsync())
        {
            var inputs = await InputsAsync(db);
            await snapshot.AddOutcomeAsync("update of a missing product", () => Create(db).SaveAsync(New(inputs, newIds[0]), false, StaleVersion, inputs.UserId));
            snapshot.Add("update of a missing product: product", await ProductRowsAsync(db, newIds[0], inputs.ManufacturerId));
        }

        // ---- Product delete ----

        await using (var db = await LocalDatabase.OpenAsync())
        {
            var inputs = await InputsAsync(db);
            var values = New(inputs, newIds[0]);
            await Create(db).SaveAsync(values, true, null, inputs.UserId);
            var version = await VersionAsync(db, values.ProductId, values.ManufId);
            await snapshot.AddOutcomeAsync("delete with a stale version", () => Create(db).DeleteAsync(values.ProductId, values.ManufId, StaleVersion));
            snapshot.Add("delete with a stale version: product", await ProductRowsAsync(db, values.ProductId, values.ManufId));
            await snapshot.AddOutcomeAsync("delete in lower case with trailing spaces", () => Create(db).DeleteAsync(values.ProductId.ToLowerInvariant() + "  ", values.ManufId, version));
            snapshot.Add("delete in lower case with trailing spaces: product", await ProductRowsAsync(db, values.ProductId, values.ManufId));
            await snapshot.AddOutcomeAsync("delete again", () => Create(db).DeleteAsync(values.ProductId, values.ManufId, version));
        }

        await using (var db = await LocalDatabase.OpenAsync())
        {
            var inputs = await InputsAsync(db);
            var (id, manufacturerId) = inputs.ReferencedProduct;
            var version = await VersionAsync(db, id, manufacturerId);
            await snapshot.AddOutcomeAsync("delete of a product in use", () => Create(db).DeleteAsync(id, manufacturerId, version));
            snapshot.Add("delete of a product in use: product", await ProductRowsAsync(db, id, manufacturerId));
            await snapshot.AddOutcomeAsync("delete of a missing product", () => Create(db).DeleteAsync(newIds[1], manufacturerId, version));
        }

        snapshot.Verify();
    }

    // ---- Components (bundled_prod and the product comments) ----

    [LocalDatabaseFact]
    public async Task Component_saves_write_the_recorded_rows()
    {
        var snapshot = new ResultSnapshot("ProductQueriesComponentWrites");

        async Task Run(string scenario, Func<Bundle, ProductComponentPlan> plan, Func<LocalDatabase, Bundle, Task>? before = null)
        {
            await using var db = await LocalDatabase.OpenAsync();
            var inputs = await InputsAsync(db);
            var bundle = await BundleAsync(db);
            if (before is not null)
            {
                await before(db, bundle);
                bundle = await BundleAsync(db);
            }

            await snapshot.AddOutcomeAsync(scenario, () => Create(db).SaveComponentsAsync(bundle.Id, bundle.ManufacturerId, plan(bundle), inputs.UserId));
            snapshot.Add(scenario + ": components", await db.ReadRowsAsync(
                "SELECT [bundled_prod_id], [bundled_manuf_id], [product_id], [manuf_id], [qty], [last_update_userid], [last_update_dt], [curr_timestamp] " +
                "FROM [dbo].[bundled_prod] WHERE [bundled_prod_id] = @Id AND [bundled_manuf_id] = @ManufacturerId ORDER BY [product_id], [manuf_id];", new { bundle.Id, bundle.ManufacturerId, bundle.NeighbourId, bundle.NeighbourManufacturerId }));
            snapshot.Add(scenario + ": product", await db.ReadRowsAsync(
                "SELECT [comments], [last_update_userid], [last_update_dt], [curr_timestamp] FROM [dbo].[product] WHERE [product_id] = @Id AND [manuf_id] = @ManufacturerId;", new { bundle.Id, bundle.ManufacturerId }));
            snapshot.Add(scenario + ": neighbour", await db.ReadRowsAsync(
                "SELECT [bundled_prod_id], [bundled_manuf_id], [product_id], [manuf_id], [qty], [last_update_userid], [last_update_dt] FROM [dbo].[bundled_prod] " +
                "WHERE [bundled_prod_id] = @NeighbourId AND [bundled_manuf_id] = @NeighbourManufacturerId ORDER BY [product_id], [manuf_id];", new { bundle.Id, bundle.ManufacturerId, bundle.NeighbourId, bundle.NeighbourManufacturerId }));
        }

        static ProductComponentPlan Plan(
            bool commentsChanged = false, string? comments = null, byte[]? productVersion = null,
            IReadOnlyList<ProductComponentRemoval>? deletes = null, IReadOnlyList<ProductComponentChange>? updates = null, IReadOnlyList<ProductComponentChange>? inserts = null) =>
            new(commentsChanged, comments, productVersion, deletes ?? [], updates ?? [], inserts ?? []);

        static ProductComponentChange Update(Part part, string id, int manufacturerId, int quantity, byte[]? version = null) =>
            new(id, manufacturerId, quantity, part.Id, part.ManufacturerId, version ?? part.Version);

        await Run("nothing to write", _ => Plan());
        await Run("comments", b => Plan(true, "PARITY COMPONENT COMMENT", b.Version));
        await Run("comments cleared", b => Plan(true, null, b.Version));
        await Run("comments empty", b => Plan(true, string.Empty, b.Version));
        await Run("comments at maximum length", b => Plan(true, new string('C', ProductText.CommentsMaxLength), b.Version));
        await Run("comments with a stale version", _ => Plan(true, "STALE", StaleVersion));
        await Run("comments without a version", _ => Plan(true, "NO VERSION", null));
        await Run("comments not changed with a stale version", _ => Plan(false, "IGNORED", StaleVersion));
        await Run("delete a part", b => Plan(deletes: [new(b.Parts[0].Id, b.Parts[0].ManufacturerId, b.Parts[0].Version)]));
        await Run("delete a part in lower case", b => Plan(deletes: [new(b.Parts[0].Id.ToLowerInvariant(), b.Parts[0].ManufacturerId, b.Parts[0].Version)]));
        await Run("delete a part with a stale version", b => Plan(deletes: [new(b.Parts[0].Id, b.Parts[0].ManufacturerId, StaleVersion)]));
        await Run("delete every part", b => Plan(deletes: b.Parts.Select(p => new ProductComponentRemoval(p.Id, p.ManufacturerId, p.Version)).ToList()));
        await Run("change a quantity", b => Plan(updates: [Update(b.Parts[0], b.Parts[0].Id, b.Parts[0].ManufacturerId, 7)]));
        await Run("change a quantity to the maximum", b => Plan(updates: [Update(b.Parts[0], b.Parts[0].Id, b.Parts[0].ManufacturerId, ProductText.QuantityMax)]));
        await Run("change a part", b => Plan(updates: [Update(b.Parts[0], b.Candidate.Id, b.Candidate.ManufacturerId, 2)]));
        await Run("change a part to one already listed", b => Plan(updates: [Update(b.Parts[0], b.Parts[1].Id, b.Parts[1].ManufacturerId, 2)]));
        await Run("change a part to a missing product", b => Plan(updates: [Update(b.Parts[0], b.MissingId, b.ManufacturerId, 2)]));
        await Run("change a part with a stale version", b => Plan(updates: [Update(b.Parts[0], b.Parts[0].Id, b.Parts[0].ManufacturerId, 3, StaleVersion)]));
        await Run("change a part without an original id", b => Plan(updates: [new(b.Parts[0].Id, b.Parts[0].ManufacturerId, 3, null, null, b.Parts[0].Version)]));
        await Run("add a part", b => Plan(inserts: [new(b.Candidate.Id, b.Candidate.ManufacturerId, 4, null, null, null)]));
        await Run("add a part with trailing spaces", b => Plan(inserts: [new(b.Candidate.Id + "  ", b.Candidate.ManufacturerId, 4, null, null, null)]));
        await Run("add a part already listed", b => Plan(inserts: [new(b.Parts[0].Id, b.Parts[0].ManufacturerId, 4, null, null, null)]));
        await Run("add a missing product", b => Plan(inserts: [new(b.MissingId, b.ManufacturerId, 4, null, null, null)]));
        await Run("add the bundle to itself", b => Plan(inserts: [new(b.Id, b.ManufacturerId, 1, null, null, null)]));
        await Run("everything at once", b => Plan(
            true, "PARITY ALL", b.Version,
            deletes: [new(b.Parts[1].Id, b.Parts[1].ManufacturerId, b.Parts[1].Version)],
            updates: [Update(b.Parts[0], b.Parts[0].Id, b.Parts[0].ManufacturerId, 9)],
            inserts: [new(b.Candidate.Id, b.Candidate.ManufacturerId, 5, null, null, null)]));
        await Run("comments written before a stale delete", b => Plan(
            true, "PARITY PARTIAL", b.Version, deletes: [new(b.Parts[0].Id, b.Parts[0].ManufacturerId, StaleVersion)]));
        await Run("delete then re-add the same part", b => Plan(
            deletes: [new(b.Parts[0].Id, b.Parts[0].ManufacturerId, b.Parts[0].Version)],
            inserts: [new(b.Parts[0].Id, b.Parts[0].ManufacturerId, 6, null, null, null)]));
        await Run(
            "change a part changed before",
            b => Plan(updates: [Update(b.Parts[0], b.Parts[0].Id, b.Parts[0].ManufacturerId, 8, b.Parts[1].Version)]));

        snapshot.Verify();
    }

    // ---- Internal comments (prod_int_comments) ----

    [LocalDatabaseFact]
    public async Task Comment_writes_write_the_recorded_rows()
    {
        var snapshot = new ResultSnapshot("ProductQueriesCommentWrites");

        async Task Insert(string scenario, Func<Inputs, (string Id, int ManufacturerId, string Type, string Comments)> values)
        {
            await using var db = await LocalDatabase.OpenAsync();
            var inputs = await InputsAsync(db);
            var (id, manufacturerId, type, comments) = values(inputs);
            await snapshot.AddOutcomeAsync(scenario, () => Create(db).InsertCommentAsync(id, manufacturerId, type, comments, inputs.UserId));
            snapshot.Add(scenario + ": comments", await CommentRowsAsync(db, id, manufacturerId));
        }

        await Insert("insert", i => (i.CommentedProduct.Id, i.CommentedProduct.ManufacturerId, "PROD-PCK", "PARITY COMMENT"));
        await Insert("insert of the other memo code", i => (i.CommentedProduct.Id, i.CommentedProduct.ManufacturerId, "PROD-STA", "PARITY STATUS"));
        await Insert("insert on a product without comments", i => (i.UpdateProduct.Id, i.UpdateProduct.ManufacturerId, "PROD-PCK", "FIRST"));
        await Insert("insert in lower case with trailing spaces", i => (i.UpdateProduct.Id.ToLowerInvariant() + "  ", i.UpdateProduct.ManufacturerId, "prod-pck", "LOWER"));
        await Insert("insert at maximum length", i => (i.CommentedProduct.Id, i.CommentedProduct.ManufacturerId, "PROD-PCK", new string('M', ProductText.InternalCommentMaxLength)));
        await Insert("insert of an empty comment", i => (i.CommentedProduct.Id, i.CommentedProduct.ManufacturerId, "PROD-PCK", string.Empty));
        await Insert("insert of a null comment", i => (i.CommentedProduct.Id, i.CommentedProduct.ManufacturerId, "PROD-PCK", null!));
        await Insert("insert of an unknown memo code", i => (i.CommentedProduct.Id, i.CommentedProduct.ManufacturerId, "NO-SUCH", "UNKNOWN CODE"));
        await Insert("insert on a missing product", i => (i.MissingId, i.ManufacturerId, "PROD-PCK", "MISSING"));

        async Task Delete(string scenario, Func<Comment, (string Date, byte[] Version)> key, bool lowerCase = false)
        {
            await using var db = await LocalDatabase.OpenAsync();
            var comment = (await db.QueryAsync<Comment>(
                "SELECT TOP (1) RTRIM(c.[product_id]) AS Id, c.[manuf_id] AS ManufacturerId, CONVERT(varchar(23), c.[comment_dt], 121) AS Date, c.[curr_timestamp] AS Version " +
                "FROM [dbo].[prod_int_comments] c WHERE c.[comment_type_cd] IN ('PROD-PCK', 'PROD-STA') ORDER BY c.[comment_dt] DESC, c.[product_id], c.[manuf_id];")).Single();
            var (date, version) = key(comment);
            var id = lowerCase ? comment.Id.ToLowerInvariant() : comment.Id;
            await snapshot.AddOutcomeAsync(scenario, () => Create(db).DeleteCommentAsync(id, comment.ManufacturerId, date, version));
            snapshot.Add(scenario + ": comments", await CommentRowsAsync(db, comment.Id, comment.ManufacturerId));
        }

        await Delete("delete", c => (c.Date, c.Version));
        await Delete("delete in lower case", c => (c.Date, c.Version), lowerCase: true);
        await Delete("delete with a stale version", c => (c.Date, StaleVersion));
        await Delete("delete of another date", c => ("2001-01-01 00:00:00.000", c.Version));
        await Delete("delete with a date without milliseconds", c => (c.Date[..19], c.Version));
        await Delete("delete with a date that is not a date", c => ("not a date", c.Version));

        snapshot.Verify();
    }

    // ---- Lookups (plain SQL, never the code under test) ----

    private static async Task<IReadOnlyList<SortedDictionary<string, object?>>> ProductRowsAsync(LocalDatabase db, string id, int manufacturerId) =>
        await db.ReadRowsAsync($"SELECT {ProductColumns} FROM [dbo].[product] WHERE [product_id] = @id AND [manuf_id] = @manufacturerId;", new { id, manufacturerId });

    private static async Task<IReadOnlyList<SortedDictionary<string, object?>>> CommentRowsAsync(LocalDatabase db, string id, int manufacturerId) =>
        await db.ReadRowsAsync(
            "SELECT [product_id], [manuf_id], [comment_dt], [comment_type_cd], [comments], [last_update_userid], [last_update_dt], [curr_timestamp] " +
            "FROM [dbo].[prod_int_comments] WHERE [product_id] = @id AND [manuf_id] = @manufacturerId ORDER BY [comment_dt];",
            new { id, manufacturerId });

    private static async Task<byte[]> VersionAsync(LocalDatabase db, string id, int manufacturerId) =>
        (await db.QueryAsync<byte[]>("SELECT [curr_timestamp] FROM [dbo].[product] WHERE [product_id] = @id AND [manuf_id] = @manufacturerId;", new { id, manufacturerId })).Single();

    private static async Task<DateTime> NowAsync(LocalDatabase db) => (await db.QueryAsync<DateTime>("SELECT DATEADD(second, -1, GETDATE());")).Single();

    private static async Task<ProductSaveValues> ExistingValuesAsync(LocalDatabase db, (string Id, int ManufacturerId) key) =>
        (await db.QueryAsync<ProductSaveValues>(
            "SELECT RTRIM([product_id]) AS ProductId, [manuf_id] AS ManufId, [product_desc] AS ProductDesc, [prod_inv_type_cd] AS ProdInvTypeCd, " +
            "[stocking_cd] AS StockingCd, [prod_class_cd] AS ProdClassCd, [serial_ind] AS SerialInd, [mfg_list_price] AS MfgListPrice, [last_cost] AS LastCost, " +
            "[commission_base_amt] AS CommissionBaseAmt, [countable_ind] AS CountableInd, [active_ind] AS ActiveInd, [comments] AS Comments, " +
            "[bundled_prod_ind] AS BundledProdInd, [tax_cd_type] AS TaxCdType, [maint_tax_cd_type] AS MaintTaxCdType, [prod_360_consumable_ind] AS Prod360ConsumableInd " +
            "FROM [dbo].[product] WHERE [product_id] = @Id AND [manuf_id] = @ManufacturerId;",
            new { key.Id, key.ManufacturerId })).Single();

    private static async Task<IReadOnlyList<string>> AbsentIdsAsync(string prefix, int count)
    {
        await using var db = await LocalDatabase.OpenAsync();
        var ids = Enumerable.Range(1, count).Select(n => $"{prefix}{n:D2}").ToList();
        var taken = await db.QueryAsync<int>("SELECT COUNT(*) FROM [dbo].[product] WHERE [product_id] LIKE @pattern;", new { pattern = prefix + "%" });
        Assert.Equal(0, taken.Single());
        return ids;
    }

    private static async Task<Inputs> InputsAsync(LocalDatabase db)
    {
        var userId = (await db.QueryAsync<int>("SELECT TOP (1) [emp_id] FROM [dbo].[employee] WHERE [active_ind] = 'Y' ORDER BY [emp_id];")).Single();
        var manufacturerId = (await db.QueryAsync<int>("SELECT TOP (1) [manuf_id] FROM [dbo].[manufacturer] WHERE [active_ind] = 'Y' ORDER BY [manuf_id];")).Single();
        var unknownManufacturer = (await db.QueryAsync<int>("SELECT MAX([manuf_id]) + 1000 FROM [dbo].[manufacturer];")).Single();
        var inventoryType = (await db.QueryAsync<string>("SELECT TOP (1) RTRIM([prod_inv_type_cd]) FROM [dbo].[prod_inv_type] ORDER BY [prod_inv_type_cd];")).Single();
        var stockingCode = (await db.QueryAsync<string>("SELECT TOP (1) RTRIM([stocking_cd]) FROM [dbo].[stocking_status] WHERE [active_ind] = 'Y' ORDER BY [stocking_cd];")).Single();
        var productClass = (await db.QueryAsync<string>("SELECT TOP (1) RTRIM([prod_class_cd]) FROM [dbo].[prod_class] ORDER BY [prod_class_cd];")).Single();
        var taxTypes = await db.QueryAsync<string>(
            "SELECT TOP (2) RTRIM(t.[tax_cd_type]) FROM [dbo].[tax_code_type] t WHERE EXISTS (SELECT 1 FROM [dbo].[tax_code] c WHERE c.[tax_cd_type] = t.[tax_cd_type] AND c.[active_ind] = 'Y') ORDER BY t.[tax_cd_type];");
        var update = (await db.QueryAsync<(string, int)>(
            "SELECT TOP (1) RTRIM(p.[product_id]), p.[manuf_id] FROM [dbo].[product] p WHERE p.[tax_cd_type] IS NOT NULL AND p.[maint_tax_cd_type] IS NOT NULL " +
            "AND p.[countable_ind] IS NOT NULL AND p.[prod_360_consumable_ind] IS NOT NULL AND p.[prod_class_cd] IS NOT NULL AND p.[comments] IS NOT NULL " +
            "AND NOT EXISTS (SELECT 1 FROM [dbo].[prod_int_comments] c WHERE c.[product_id] = p.[product_id] AND c.[manuf_id] = p.[manuf_id]) ORDER BY p.[idty_product_id];")).Single();
        var untaxed = (await db.QueryAsync<(string, int)>(
            "SELECT TOP (1) RTRIM([product_id]), [manuf_id] FROM [dbo].[product] WHERE [tax_cd_type] IS NULL AND [maint_tax_cd_type] IS NULL " +
            "AND [prod_360_consumable_ind] IS NULL ORDER BY [idty_product_id];")).Single();
        var referenced = (await db.QueryAsync<(string, int)>(
            "SELECT TOP (1) RTRIM(p.[product_id]), p.[manuf_id] FROM [dbo].[product] p " +
            "WHERE EXISTS (SELECT 1 FROM [dbo].[prod_whse] w WHERE w.[product_id] = p.[product_id] AND w.[manuf_id] = p.[manuf_id]) ORDER BY p.[idty_product_id];")).Single();
        var commented = (await db.QueryAsync<(string, int)>(
            "SELECT TOP (1) RTRIM(c.[product_id]), c.[manuf_id] FROM [dbo].[prod_int_comments] c GROUP BY c.[product_id], c.[manuf_id] ORDER BY COUNT(*) DESC, c.[product_id], c.[manuf_id];")).Single();
        var missing = "ZZPARITY-MISSING";
        Assert.Empty(await db.QueryAsync<int>("SELECT 1 FROM [dbo].[product] WHERE [product_id] = @missing;", new { missing }));
        Assert.Equal(2, taxTypes.Count);
        return new Inputs(userId, manufacturerId, unknownManufacturer, inventoryType, stockingCode, productClass, taxTypes[0], taxTypes[1], update, untaxed, referenced, commented, missing);
    }

    private static async Task<Bundle> BundleAsync(LocalDatabase db)
    {
        // The bundle of at least two parts with the most parts, a neighbouring bundle, and an active product that is not one of its parts.
        var (id, manufacturerId, version) = (await db.QueryAsync<(string, int, byte[])>(
            "SELECT TOP (1) RTRIM(p.[product_id]), p.[manuf_id], p.[curr_timestamp] FROM [dbo].[product] p INNER JOIN [dbo].[bundled_prod] b " +
            "ON b.[bundled_prod_id] = p.[product_id] AND b.[bundled_manuf_id] = p.[manuf_id] GROUP BY p.[product_id], p.[manuf_id], p.[curr_timestamp], p.[idty_product_id] " +
            "HAVING COUNT(*) >= 2 ORDER BY COUNT(*), p.[idty_product_id];")).Single();
        var parts = (await db.QueryAsync<(string, int, byte[])>(
            "SELECT RTRIM([product_id]), [manuf_id], [curr_timestamp] FROM [dbo].[bundled_prod] WHERE [bundled_prod_id] = @id AND [bundled_manuf_id] = @manufacturerId ORDER BY [product_id], [manuf_id];",
            new { id, manufacturerId })).Select(p => new Part(p.Item1, p.Item2, p.Item3)).ToList();
        var candidate = (await db.QueryAsync<(string, int)>(
            "SELECT TOP (1) RTRIM(p.[product_id]), p.[manuf_id] FROM [dbo].[product] p WHERE p.[active_ind] = 'Y' AND NOT (p.[product_id] = @id AND p.[manuf_id] = @manufacturerId) " +
            "AND NOT EXISTS (SELECT 1 FROM [dbo].[bundled_prod] b WHERE b.[bundled_prod_id] = @id AND b.[bundled_manuf_id] = @manufacturerId AND b.[product_id] = p.[product_id] AND b.[manuf_id] = p.[manuf_id]) " +
            "ORDER BY p.[idty_product_id];", new { id, manufacturerId })).Single();
        var neighbour = (await db.QueryAsync<(string, int)>(
            "SELECT TOP (1) RTRIM([bundled_prod_id]), [bundled_manuf_id] FROM [dbo].[bundled_prod] WHERE NOT ([bundled_prod_id] = @id AND [bundled_manuf_id] = @manufacturerId) " +
            "ORDER BY [bundled_prod_id], [bundled_manuf_id];", new { id, manufacturerId })).Single();
        return new Bundle(id, manufacturerId, version, parts, new Part(candidate.Item1, candidate.Item2, []), neighbour.Item1, neighbour.Item2, "ZZPARITY-MISSING");
    }

    private static ProductSaveValues New(Inputs inputs, string id) => new(
        id, inputs.ManufacturerId, "PARITY PRODUCT " + id.Trim(), inputs.InventoryType, inputs.StockingCode, inputs.ProductClass, "N", 12.34m, 5m, 6m,
        "Y", "Y", "PARITY", "N", inputs.TaxType, inputs.OtherTaxType, "Y");

    private sealed record Inputs(
        int UserId, int ManufacturerId, int UnknownManufacturer, string InventoryType, string StockingCode, string ProductClass, string TaxType, string OtherTaxType,
        (string Id, int ManufacturerId) UpdateProduct, (string Id, int ManufacturerId) UntaxedProduct, (string Id, int ManufacturerId) ReferencedProduct,
        (string Id, int ManufacturerId) CommentedProduct, string MissingId);

    private sealed record Part(string Id, int ManufacturerId, byte[] Version);

    private sealed record Bundle(
        string Id, int ManufacturerId, byte[] Version, IReadOnlyList<Part> Parts, Part Candidate, string NeighbourId, int NeighbourManufacturerId, string MissingId);

    private sealed class Comment
    {
        public string Id { get; set; } = string.Empty;

        public int ManufacturerId { get; set; }

        public string Date { get; set; } = string.Empty;

        public byte[] Version { get; set; } = [];
    }
}
