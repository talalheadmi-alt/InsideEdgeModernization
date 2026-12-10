using System.Data;
using Acuative.InsideEdge.Application.Common.Exceptions;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Dapper;
using Microsoft.Data.SqlClient;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Repositories.Setup;

/// <summary>
/// Parameterized SQL of the Products screen and its Components, Internal Comments and Product History popups over the
/// legacy product, manufacturer, prod_class, stocking_status, prod_inv_type, tax_code, bundled_prod, prod_chg,
/// prod_int_comments and comment_type tables (shared with the running WinForms application; no schema change). The
/// product save runs the legacy usp_i_u_product, so the product row and its change history (prod_chg) are written
/// exactly as the WinForms screen writes them; the other writes are the statements of usp_i_u_bundled_product,
/// usp_i_product_comments and the legacy delete, matching curr_timestamp. The in-use checks are the ones of
/// usp_check_product.
/// </summary>
public sealed class ProductQueries(IDapperContext dapper) : IProductQueries, IProductStore
{
    /// <summary>Length of the LIKE pattern parameters (escaped search text plus the wildcards).</summary>
    private const int PatternLength = 400;

    private static readonly Dictionary<string, string> SortColumns = new(StringComparer.OrdinalIgnoreCase)
    {
        ["productId"] = "p.[product_id]",
        ["productDesc"] = "p.[product_desc]",
        ["manufName"] = "m.[manuf_name]",
        ["manufShortName"] = "m.[manuf_short_name]",
        ["prodClassCd"] = "p.[prod_class_cd]",
        ["stockingCd"] = "p.[stocking_cd]",
        ["prodInvTypeCd"] = "p.[prod_inv_type_cd]",
        ["serialInd"] = "p.[serial_ind]",
        ["countableInd"] = "p.[countable_ind]",
        ["bundledProdInd"] = "p.[bundled_prod_ind]",
        ["activeInd"] = "p.[active_ind]",
        ["mfgListPrice"] = "p.[mfg_list_price]",
        ["lastUpdateDt"] = "p.[last_update_dt]",
    };

    private const string UserName =
        "ISNULL((SELECT CONVERT(varchar(11), u.[emp_id]) + ' - ' + RTRIM(u.[emp_last_name]) + ', ' + RTRIM(u.[emp_first_name]) " +
        "FROM [dbo].[employee] u WHERE u.[emp_id] = {0}), CONVERT(varchar(11), {0}))";

    private static readonly string ProductSelect =
        "SELECT p.[idty_product_id] AS ProductKey, RTRIM(p.[product_id]) AS ProductId, p.[manuf_id] AS ManufId, RTRIM(p.[product_desc]) AS ProductDesc, " +
        "RTRIM(p.[prod_inv_type_cd]) AS ProdInvTypeCd, RTRIM(p.[stocking_cd]) AS StockingCd, RTRIM(p.[prod_class_cd]) AS ProdClassCd, " +
        "p.[serial_ind] AS SerialInd, p.[mfg_list_price] AS MfgListPrice, p.[last_cost] AS LastCost, p.[commission_base_amt] AS CommissionBaseAmt, " +
        "CASE WHEN p.[countable_ind] = 'Y' THEN 'Y' ELSE 'N' END AS CountableInd, p.[active_ind] AS ActiveInd, p.[comments] AS Comments, " +
        "p.[bundled_prod_ind] AS BundledProdInd, RTRIM(p.[tax_cd_type]) AS TaxCdType, RTRIM(p.[maint_tax_cd_type]) AS MaintTaxCdType, " +
        "CASE WHEN p.[prod_360_consumable_ind] = 'Y' THEN 'Y' ELSE 'N' END AS Prod360ConsumableInd, " +
        "p.[entered_by] AS EnteredBy, p.[entered_dt] AS EnteredDt, p.[last_update_userid] AS LastUpdateUserId, p.[last_update_dt] AS LastUpdateDt, " +
        "p.[curr_timestamp] AS RowVersion, RTRIM(m.[manuf_name]) AS ManufName, RTRIM(m.[manuf_short_name]) AS ManufShortName, " +
        "RTRIM(c.[prod_class_desc]) AS ProdClassDesc, RTRIM(s.[stocking_desc]) AS StockingDesc, RTRIM(i.[prod_inv_type_desc]) AS ProdInvTypeDesc, " +
        string.Format(System.Globalization.CultureInfo.InvariantCulture, UserName, "p.[entered_by]") + " AS EnteredByName, " +
        string.Format(System.Globalization.CultureInfo.InvariantCulture, UserName, "p.[last_update_userid]") + " AS LastUpdateUserName, " +
        "CAST(CASE WHEN EXISTS (SELECT 1 FROM [dbo].[bundled_prod] b WHERE b.[bundled_prod_id] = p.[product_id] AND b.[bundled_manuf_id] = p.[manuf_id]) " +
        "THEN 1 ELSE 0 END AS bit) AS HasComponents " +
        "FROM [dbo].[product] p " +
        "LEFT JOIN [dbo].[manufacturer] m ON m.[manuf_id] = p.[manuf_id] " +
        "LEFT JOIN [dbo].[prod_class] c ON c.[prod_class_cd] = p.[prod_class_cd] " +
        "LEFT JOIN [dbo].[stocking_status] s ON s.[stocking_cd] = p.[stocking_cd] " +
        "LEFT JOIN [dbo].[prod_inv_type] i ON i.[prod_inv_type_cd] = p.[prod_inv_type_cd] ";

    // ---- Product list and form ----

    public async Task<ProductSearchResult> SearchAsync(ProductSearchCriteria criteria, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(criteria);
        var parameters = new DynamicParameters();
        var conditions = new List<string>();
        switch (criteria.Mode)
        {
            case ProductSearchModes.ProductId:
                conditions.Add("p.[product_id] LIKE @value");
                break;
            case ProductSearchModes.ProductDesc:
                conditions.Add("p.[product_desc] LIKE @value");
                break;
            case ProductSearchModes.ProdClassCd:
                conditions.Add("p.[prod_class_cd] = @value");
                break;
            case ProductSearchModes.ContainedPhrase:
                conditions.Add("(p.[product_id] LIKE @value OR p.[product_desc] LIKE @value)");
                break;
        }

        if (criteria.Mode is not null)
        {
            parameters.Add("value", Ansi(criteria.Value, PatternLength));
        }

        if (criteria.ActiveOnly)
        {
            conditions.Add("p.[active_ind] = 'Y'");
        }

        var orderBy = new List<string>();
        if (criteria.SortBy is { } sortBy && SortColumns.TryGetValue(sortBy, out var column))
        {
            orderBy.Add(column + (criteria.SortDescending ? " DESC" : " ASC"));
        }

        orderBy.Add("p.[product_id] ASC");
        orderBy.Add("p.[manuf_id] ASC");
        var where = conditions.Count == 0 ? string.Empty : " WHERE " + string.Join(" AND ", conditions);
        parameters.Add("skip", criteria.Skip);
        parameters.Add("take", criteria.Take);

        var total = await dapper.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM [dbo].[product] p" + where + ";", parameters, ct: ct);
        var items = await dapper.QueryAsync<ProductListItem>(
            "SELECT p.[idty_product_id] AS ProductKey, RTRIM(p.[product_id]) AS ProductId, p.[manuf_id] AS ManufId, RTRIM(p.[product_desc]) AS ProductDesc, " +
            "RTRIM(m.[manuf_name]) AS ManufName, RTRIM(m.[manuf_short_name]) AS ManufShortName, RTRIM(p.[prod_class_cd]) AS ProdClassCd, " +
            "RTRIM(p.[stocking_cd]) AS StockingCd, RTRIM(p.[prod_inv_type_cd]) AS ProdInvTypeCd, p.[serial_ind] AS SerialInd, p.[countable_ind] AS CountableInd, " +
            "p.[bundled_prod_ind] AS BundledProdInd, p.[active_ind] AS ActiveInd, p.[mfg_list_price] AS MfgListPrice, p.[last_update_dt] AS LastUpdateDt " +
            "FROM [dbo].[product] p LEFT JOIN [dbo].[manufacturer] m ON m.[manuf_id] = p.[manuf_id]" + where +
            " ORDER BY " + string.Join(", ", orderBy) + " OFFSET @skip ROWS FETCH NEXT @take ROWS ONLY;",
            parameters,
            ct: ct);
        return new ProductSearchResult(items, total);
    }

    public async Task<ProductDto?> FindAsync(int productKey, CancellationToken ct = default) =>
        (await dapper.QueryAsync<ProductDto>(ProductSelect + "WHERE p.[idty_product_id] = @productKey;", new { productKey }, ct: ct)).FirstOrDefault();

    public async Task<ProductDto?> FindByIdAsync(string productId, int manufId, CancellationToken ct = default) =>
        (await dapper.QueryAsync<ProductDto>(
            ProductSelect + "WHERE p.[product_id] = @productId AND p.[manuf_id] = @manufId;", ProductKey(productId, manufId), ct: ct)).FirstOrDefault();

    public async Task<bool> ExistsAsync(string productId, int manufId, CancellationToken ct = default) =>
        await dapper.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM [dbo].[product] WHERE [product_id] = @productId AND [manuf_id] = @manufId;", ProductKey(productId, manufId), ct: ct) > 0;

    public async Task<bool> IsActiveManufacturerAsync(int manufId, CancellationToken ct = default) =>
        await dapper.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM [dbo].[manufacturer] WHERE [manuf_id] = @manufId AND [active_ind] = 'Y';", new { manufId }, ct: ct) > 0;

    // ---- Dropdowns ----

    public Task<IReadOnlyList<ProductManufacturerOption>> GetManufacturersAsync(CancellationToken ct = default) =>
        dapper.QueryAsync<ProductManufacturerOption>(
            "SELECT [manuf_id] AS ManufId, RTRIM([manuf_name]) AS ManufName, RTRIM([manuf_short_name]) AS ManufShortName " +
            "FROM [dbo].[manufacturer] WHERE [active_ind] = 'Y' ORDER BY [manuf_name], [manuf_id];",
            ct: ct);

    public Task<IReadOnlyList<ProductCodeOption>> GetProductClassesAsync(CancellationToken ct = default) =>
        dapper.QueryAsync<ProductCodeOption>(
            "SELECT RTRIM([prod_class_cd]) AS Code, RTRIM([prod_class_desc]) AS Description FROM [dbo].[prod_class] ORDER BY [prod_class_cd];", ct: ct);

    public Task<IReadOnlyList<ProductCodeOption>> GetStockingCodesAsync(CancellationToken ct = default) =>
        dapper.QueryAsync<ProductCodeOption>(
            "SELECT RTRIM([stocking_cd]) AS Code, RTRIM([stocking_desc]) AS Description FROM [dbo].[stocking_status] WHERE [active_ind] = 'Y' ORDER BY [stocking_cd];",
            ct: ct);

    public Task<IReadOnlyList<ProductCodeOption>> GetInventoryTypesAsync(CancellationToken ct = default) =>
        dapper.QueryAsync<ProductCodeOption>(
            "SELECT RTRIM([prod_inv_type_cd]) AS Code, RTRIM([prod_inv_type_desc]) AS Description FROM [dbo].[prod_inv_type] ORDER BY [prod_inv_type_cd];",
            ct: ct);

    public Task<IReadOnlyList<ProductTaxCodeOption>> GetTaxCodesAsync(CancellationToken ct = default) =>
        dapper.QueryAsync<ProductTaxCodeOption>(
            "SELECT RTRIM(t.[tax_cd_type]) AS TaxCdType, MIN(RTRIM(c.[tax_cd])) AS TaxCd, MIN(RTRIM(t.[tax_cd_type_desc])) AS TaxCdTypeDesc " +
            "FROM [dbo].[tax_code] c INNER JOIN [dbo].[tax_code_type] t ON t.[tax_cd_type] = c.[tax_cd_type] " +
            "WHERE c.[active_ind] = 'Y' GROUP BY t.[tax_cd_type] ORDER BY MIN(c.[tax_cd_id]);",
            ct: ct);

    public Task<IReadOnlyList<ProductCodeOption>> GetMemoCodesAsync(CancellationToken ct = default) =>
        dapper.QueryAsync<ProductCodeOption>(
            "SELECT RTRIM([comment_type_cd]) AS Code, RTRIM([comment_type_desc]) AS Description FROM [dbo].[comment_type] " +
            "WHERE [program_ind] = 'p' AND [comment_type_cd] IN @codes ORDER BY [comment_type_cd];",
            new { codes = ProductText.MemoCodes },
            ct: ct);

    // ---- Checks and popups ----

    public Task<IReadOnlyList<ProductUsage>> GetUsageAsync(string productId, int manufId, CancellationToken ct = default) =>
        dapper.QueryAsync<ProductUsage>(
            "SELECT 'emp_rma_seg' AS TableName, CAST(CASE WHEN EXISTS (SELECT 1 FROM [dbo].[emp_rma_seg] WHERE [product_id] = @productId AND [manuf_id] = @manufId) THEN 1 ELSE 0 END AS bit) AS InUse " +
            "UNION ALL SELECT 'order_prod_seg_ser', CAST(CASE WHEN EXISTS (SELECT 1 FROM [dbo].[order_prod_seg_ser] s INNER JOIN [dbo].[order_product] o ON o.[ops_tkt_num] = s.[ops_tkt_num] " +
            "WHERE s.[product_id] = @productId AND s.[manuf_id] = @manufId AND o.[status_cd] NOT IN ('C', 'X')) THEN 1 ELSE 0 END AS bit) " +
            "UNION ALL SELECT 'prod_vndr', CAST(CASE WHEN EXISTS (SELECT 1 FROM [dbo].[prod_vndr] WHERE [product_id] = @productId AND [manuf_id] = @manufId) THEN 1 ELSE 0 END AS bit) " +
            "UNION ALL SELECT 'prod_whse', CAST(CASE WHEN EXISTS (SELECT 1 FROM [dbo].[prod_whse] WHERE [product_id] = @productId AND [manuf_id] = @manufId) THEN 1 ELSE 0 END AS bit);",
            ProductKey(productId, manufId),
            ct: ct);

    public Task<IReadOnlyList<ProductHistoryDto>> GetHistoryAsync(string productId, int manufId, CancellationToken ct = default) =>
        dapper.QueryAsync<ProductHistoryDto>(
            "SELECT h.[last_changed_dt] AS LastChangedDt, " +
            "CONVERT(varchar(11), e.[emp_id]) + ' - ' + RTRIM(e.[emp_last_name]) + ', ' + RTRIM(e.[emp_first_name]) AS LastUpdatedBy, h.[last_update_dt] AS LastUpdateDt, " +
            "h.[old_active_ind] AS OldActiveInd, h.[new_active_ind] AS NewActiveInd, h.[old_serial_ind] AS OldSerialInd, h.[new_serial_ind] AS NewSerialInd, " +
            "RTRIM(h.[old_prod_inv_type_cd]) AS OldProdInvTypeCd, RTRIM(h.[new_prod_inv_type_cd]) AS NewProdInvTypeCd, " +
            "h.[old_mfg_list_price] AS OldMfgListPrice, h.[new_mfg_list_price] AS NewMfgListPrice, " +
            "h.[old_bundled_prod_ind] AS OldBundledProdInd, h.[new_bundled_prod_ind] AS NewBundledProdInd, " +
            "h.[old_countable_ind] AS OldCountableInd, h.[new_countable_ind] AS NewCountableInd, " +
            "RTRIM(h.[merged_to_product_id]) AS MergedToProductId, NULLIF(h.[merged_to_manuf_id], 0) AS MergedToManufId, " +
            "RTRIM(h.[old_tax_cd_type]) AS OldTaxCdType, RTRIM(h.[new_tax_cd_type]) AS NewTaxCdType, " +
            "RTRIM(h.[old_maint_tax_cd_type]) AS OldMaintTaxCdType, RTRIM(h.[new_maint_tax_cd_type]) AS NewMaintTaxCdType, " +
            "h.[old_prod_360_consumable_ind] AS OldProd360ConsumableInd, h.[new_prod_360_consumable_ind] AS NewProd360ConsumableInd " +
            "FROM [dbo].[prod_chg] h INNER JOIN [dbo].[employee] e ON e.[emp_id] = h.[last_update_userid] " +
            "WHERE h.[product_id] = @productId AND h.[manuf_id] = @manufId ORDER BY h.[last_changed_dt], h.[last_update_dt];",
            ProductKey(productId, manufId),
            ct: ct);

    public Task<IReadOnlyList<ProductComponentDto>> GetComponentsAsync(string productId, int manufId, CancellationToken ct = default) =>
        dapper.QueryAsync<ProductComponentDto>(
            "SELECT RTRIM(b.[product_id]) AS ProductId, b.[manuf_id] AS ManufId, RTRIM(p.[product_desc]) AS ProductDesc, RTRIM(m.[manuf_name]) AS ManufName, " +
            "RTRIM(m.[manuf_short_name]) AS ManufShortName, p.[mfg_list_price] AS MfgListPrice, b.[qty] AS Qty, p.[active_ind] AS ActiveInd, " +
            "b.[last_update_userid] AS LastUpdateUserId, b.[last_update_dt] AS LastUpdateDt, b.[curr_timestamp] AS RowVersion " +
            "FROM [dbo].[bundled_prod] b INNER JOIN [dbo].[product] p ON p.[product_id] = b.[product_id] AND p.[manuf_id] = b.[manuf_id] " +
            "INNER JOIN [dbo].[manufacturer] m ON m.[manuf_id] = p.[manuf_id] " +
            "WHERE b.[bundled_prod_id] = @productId AND b.[bundled_manuf_id] = @manufId ORDER BY b.[product_id], b.[manuf_id];",
            ProductKey(productId, manufId),
            ct: ct);

    public async Task<bool> HasAssemblyTransfersAsync(string productId, int manufId, CancellationToken ct = default) =>
        await dapper.ExecuteScalarAsync<bool>(
            "SELECT CAST(CASE WHEN EXISTS (SELECT 1 FROM [dbo].[prod_xfer_seg] s INNER JOIN [dbo].[prod_xfer] x ON x.[prod_xfer_num] = s.[prod_xfer_num] " +
            "WHERE s.[product_id] = @productId AND s.[manuf_id] = @manufId AND s.[reason_cd_type] IN ('ASM', 'DIS')) THEN 1 ELSE 0 END AS bit);",
            ProductKey(productId, manufId),
            ct: ct);

    public Task<IReadOnlyList<ProductPartCandidate>> FindPartCandidatesAsync(string pattern, int take, CancellationToken ct = default) =>
        dapper.QueryAsync<ProductPartCandidate>(
            "SELECT TOP (@take) RTRIM(p.[product_id]) AS ProductId, p.[manuf_id] AS ManufId, RTRIM(p.[product_desc]) AS ProductDesc, " +
            "RTRIM(m.[manuf_name]) AS ManufName, RTRIM(m.[manuf_short_name]) AS ManufShortName, p.[mfg_list_price] AS MfgListPrice, p.[serial_ind] AS SerialInd " +
            "FROM [dbo].[product] p INNER JOIN [dbo].[manufacturer] m ON m.[manuf_id] = p.[manuf_id] " +
            "WHERE p.[product_id] LIKE @pattern AND p.[active_ind] = 'Y' ORDER BY p.[product_id], p.[manuf_id];",
            new { take, pattern = Ansi(pattern, PatternLength) },
            ct: ct);

    public async Task<ProductPartCandidate?> FindActivePartAsync(string productId, int manufId, CancellationToken ct = default) =>
        (await dapper.QueryAsync<ProductPartCandidate>(
            "SELECT RTRIM(p.[product_id]) AS ProductId, p.[manuf_id] AS ManufId, RTRIM(p.[product_desc]) AS ProductDesc, " +
            "RTRIM(m.[manuf_name]) AS ManufName, RTRIM(m.[manuf_short_name]) AS ManufShortName, p.[mfg_list_price] AS MfgListPrice, p.[serial_ind] AS SerialInd " +
            "FROM [dbo].[product] p INNER JOIN [dbo].[manufacturer] m ON m.[manuf_id] = p.[manuf_id] " +
            "WHERE p.[product_id] = @productId AND p.[manuf_id] = @manufId AND p.[active_ind] = 'Y';",
            ProductKey(productId, manufId),
            ct: ct)).FirstOrDefault();

    public Task<IReadOnlyList<ProductCommentDto>> GetCommentsAsync(string productId, int manufId, CancellationToken ct = default) =>
        dapper.QueryAsync<ProductCommentDto>(
            "SELECT REPLACE(REPLACE(REPLACE(REPLACE(CONVERT(varchar(23), c.[comment_dt], 121), '-', ''), ' ', ''), ':', ''), '.', '') AS CommentKey, " +
            "c.[comment_dt] AS CommentDt, RTRIM(c.[comment_type_cd]) AS CommentTypeCd, RTRIM(t.[comment_type_desc]) AS CommentTypeDesc, c.[comments] AS Comments, " +
            "CONVERT(varchar(11), c.[last_update_userid]) + ' - ' + RTRIM(e.[emp_last_name]) + ', ' + RTRIM(e.[emp_first_name]) AS LastUpdatedBy, " +
            "c.[last_update_dt] AS LastUpdateDt, c.[curr_timestamp] AS RowVersion " +
            "FROM [dbo].[prod_int_comments] c INNER JOIN [dbo].[comment_type] t ON t.[comment_type_cd] = c.[comment_type_cd] " +
            "INNER JOIN [dbo].[employee] e ON e.[emp_id] = c.[last_update_userid] " +
            "WHERE c.[product_id] = @productId AND c.[manuf_id] = @manufId AND c.[comment_type_cd] IN @codes ORDER BY c.[comment_dt];",
            new { productId = Ansi(productId, ProductText.ProductIdMaxLength), manufId, codes = ProductText.MemoCodes },
            ct: ct);

    // ---- Writes ----

    public Task<int> SaveAsync(ProductSaveValues values, bool isNew, byte[]? rowVersion, int userId, CancellationToken ct = default) =>
        Translate(async () =>
        {
            ArgumentNullException.ThrowIfNull(values);
            if (!isNew)
            {
                await LockVersionAsync(values.ProductId, values.ManufId, rowVersion ?? [], ct);
            }

            var parameters = new DynamicParameters();
            parameters.Add("product_id", Ansi(values.ProductId, ProductText.ProductIdMaxLength));
            parameters.Add("manuf_id", values.ManufId);
            parameters.Add("product_desc", Ansi(values.ProductDesc, ProductText.ProductDescMaxLength));
            parameters.Add("prod_inv_type_cd", Fixed(values.ProdInvTypeCd, 3));
            parameters.Add("stocking_cd", Fixed(values.StockingCd, 3));
            parameters.Add("prod_class_cd", Fixed(values.ProdClassCd, 3));
            parameters.Add("serial_ind", Fixed(values.SerialInd, 1));
            parameters.Add("mfg_list_price", values.MfgListPrice, DbType.Decimal, precision: 9, scale: 2);
            parameters.Add("last_cost", values.LastCost, DbType.Decimal);
            parameters.Add("commission_base_amt", values.CommissionBaseAmt, DbType.Decimal);
            parameters.Add("countable_ind", Fixed(values.CountableInd, 1));
            parameters.Add("active_ind", Fixed(values.ActiveInd, 1));
            parameters.Add("comments", Ansi(values.Comments, ProductText.CommentsMaxLength));
            parameters.Add("web_tech_order_ind", Fixed(ProductText.No, 1));
            parameters.Add("tech_order_qty", 0);
            parameters.Add("bundled_prod_ind", Fixed(values.BundledProdInd, 1));
            parameters.Add("last_update_userid", userId);
            parameters.Add("Indicator", Fixed(isNew ? "I" : "U", 1));
            parameters.Add("curr_timestamp", isNew ? null : rowVersion, DbType.Binary, size: 8);
            parameters.Add("sp_Message", dbType: DbType.Int32, direction: ParameterDirection.Output);
            parameters.Add("tax_cd_type", Ansi(values.TaxCdType, ProductText.TaxCodeMaxLength));
            parameters.Add("maint_tax_cd_type", Ansi(values.MaintTaxCdType, ProductText.TaxCodeMaxLength));
            parameters.Add("prod_360_consumable_ind", Ansi(values.Prod360ConsumableInd, 1));
            await dapper.ExecuteAsync("[dbo].[usp_i_u_product]", parameters, CommandType.StoredProcedure, ct);
            return parameters.Get<int>("sp_Message");
        });

    public Task DeleteAsync(string productId, int manufId, byte[] rowVersion, CancellationToken ct = default) =>
        Translate(async () =>
        {
            var parameters = new DynamicParameters(ProductKey(productId, manufId));
            parameters.Add("rowVersion", rowVersion, DbType.Binary, size: 8);
            var deleted = await dapper.ExecuteAsync(
                "DELETE FROM [dbo].[product] WHERE [product_id] = @productId AND [manuf_id] = @manufId AND [curr_timestamp] = @rowVersion;", parameters, ct: ct);
            return deleted > 0 ? deleted : throw new ConcurrencyConflictException("The product was changed or deleted since it was read.");
        });

    public Task SaveComponentsAsync(string productId, int manufId, ProductComponentPlan plan, int userId, CancellationToken ct = default) =>
        Translate(async () =>
        {
            ArgumentNullException.ThrowIfNull(plan);
            if (plan.CommentsChanged)
            {
                var parameters = new DynamicParameters(ProductKey(productId, manufId));
                parameters.Add("comments", Ansi(plan.Comments, ProductText.CommentsMaxLength));
                parameters.Add("userId", userId);
                parameters.Add("rowVersion", plan.ProductRowVersion, DbType.Binary, size: 8);
                var updated = await dapper.ExecuteAsync(
                    "UPDATE [dbo].[product] SET [comments] = @comments, [last_update_userid] = @userId, [last_update_dt] = GETDATE() " +
                    "WHERE [product_id] = @productId AND [manuf_id] = @manufId AND [curr_timestamp] = @rowVersion;",
                    parameters,
                    ct: ct);
                if (updated == 0)
                {
                    throw new ConcurrencyConflictException("The product was changed since it was read.");
                }
            }

            foreach (var removal in plan.Deletes)
            {
                var parameters = PartParameters(productId, manufId, removal.ProductId, removal.ManufId, userId);
                parameters.Add("rowVersion", removal.RowVersion, DbType.Binary, size: 8);
                var deleted = await dapper.ExecuteAsync(
                    "DELETE FROM [dbo].[bundled_prod] WHERE [bundled_prod_id] = @bundleId AND [bundled_manuf_id] = @bundleManufId " +
                    "AND [product_id] = @partId AND [manuf_id] = @partManufId AND [curr_timestamp] = @rowVersion;",
                    parameters,
                    ct: ct);
                if (deleted == 0)
                {
                    throw new ConcurrencyConflictException("A component part was changed or removed since it was read.");
                }
            }

            foreach (var change in plan.Updates)
            {
                var parameters = PartParameters(productId, manufId, change.ProductId, change.ManufId, userId);
                parameters.Add("qty", change.Qty);
                parameters.Add("oldPartId", Ansi(change.OriginalProductId, ProductText.ProductIdMaxLength));
                parameters.Add("oldPartManufId", change.OriginalManufId);
                parameters.Add("rowVersion", change.RowVersion, DbType.Binary, size: 8);
                var updated = await dapper.ExecuteAsync(
                    "UPDATE [dbo].[bundled_prod] SET [product_id] = @partId, [manuf_id] = @partManufId, [qty] = @qty, " +
                    "[last_update_userid] = @userId, [last_update_dt] = GETDATE() " +
                    "WHERE [bundled_prod_id] = @bundleId AND [bundled_manuf_id] = @bundleManufId AND [product_id] = @oldPartId " +
                    "AND [manuf_id] = @oldPartManufId AND [curr_timestamp] = @rowVersion;",
                    parameters,
                    ct: ct);
                if (updated == 0)
                {
                    throw new ConcurrencyConflictException("A component part was changed or removed since it was read.");
                }
            }

            foreach (var change in plan.Inserts)
            {
                var parameters = PartParameters(productId, manufId, change.ProductId, change.ManufId, userId);
                parameters.Add("qty", change.Qty);
                await dapper.ExecuteAsync(
                    "INSERT INTO [dbo].[bundled_prod] ([bundled_prod_id], [bundled_manuf_id], [product_id], [manuf_id], [qty], [last_update_userid], [last_update_dt]) " +
                    "VALUES (@bundleId, @bundleManufId, @partId, @partManufId, @qty, @userId, GETDATE());",
                    parameters,
                    ct: ct);
            }

            return plan.Deletes.Count + plan.Updates.Count + plan.Inserts.Count;
        });

    public Task InsertCommentAsync(string productId, int manufId, string commentTypeCd, string comments, int userId, CancellationToken ct = default) =>
        Translate(() => dapper.ExecuteAsync(
            "DECLARE @now datetime = GETDATE(); " +
            "INSERT INTO [dbo].[prod_int_comments] ([product_id], [manuf_id], [comment_dt], [comment_type_cd], [comments], [last_update_userid], [last_update_dt]) " +
            "VALUES (@productId, @manufId, @now, @commentTypeCd, @comments, @userId, @now);",
            new
            {
                productId = Ansi(productId, ProductText.ProductIdMaxLength),
                manufId,
                commentTypeCd = Ansi(commentTypeCd, 16),
                comments = Ansi(comments, ProductText.InternalCommentMaxLength),
                userId
            },
            ct: ct));

    public Task DeleteCommentAsync(string productId, int manufId, string commentDate, byte[] rowVersion, CancellationToken ct = default) =>
        Translate(async () =>
        {
            var parameters = new DynamicParameters(ProductKey(productId, manufId));
            parameters.Add("commentDate", Ansi(commentDate, 23));
            parameters.Add("rowVersion", rowVersion, DbType.Binary, size: 8);
            var deleted = await dapper.ExecuteAsync(
                "DELETE FROM [dbo].[prod_int_comments] WHERE [product_id] = @productId AND [manuf_id] = @manufId " +
                "AND [comment_dt] = CONVERT(datetime, @commentDate, 121) AND [curr_timestamp] = @rowVersion;",
                parameters,
                ct: ct);
            return deleted > 0 ? deleted : throw new ConcurrencyConflictException("The comment was changed or deleted since it was read.");
        });

    // ---- Helpers ----

    /// <summary>Locks the product row and checks that it still has the version the user read (RAISERROR 50010 of the procedure has no sys.messages row).</summary>
    private async Task LockVersionAsync(string productId, int manufId, byte[] rowVersion, CancellationToken ct)
    {
        var parameters = new DynamicParameters(ProductKey(productId, manufId));
        parameters.Add("rowVersion", rowVersion, DbType.Binary, size: 8);
        var found = await dapper.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM [dbo].[product] WITH (UPDLOCK, HOLDLOCK) WHERE [product_id] = @productId AND [manuf_id] = @manufId AND [curr_timestamp] = @rowVersion;",
            parameters,
            ct: ct);
        if (found == 0)
        {
            throw new ConcurrencyConflictException("The product was changed or deleted since it was read.");
        }
    }

    private static object ProductKey(string productId, int manufId) => new { productId = Ansi(productId, ProductText.ProductIdMaxLength), manufId };

    private static DynamicParameters PartParameters(string bundleId, int bundleManufId, string partId, int partManufId, int userId)
    {
        var parameters = new DynamicParameters();
        parameters.Add("bundleId", Ansi(bundleId, ProductText.ProductIdMaxLength));
        parameters.Add("bundleManufId", bundleManufId);
        parameters.Add("partId", Ansi(partId, ProductText.ProductIdMaxLength));
        parameters.Add("partManufId", partManufId);
        parameters.Add("userId", userId);
        return parameters;
    }

    private static DbString Ansi(string? value, int length) => new() { Value = value, IsAnsi = true, Length = length };

    private static DbString Fixed(string? value, int length) => new() { Value = value, IsAnsi = true, IsFixedLength = true, Length = length };

    /// <summary>
    /// SQL errors as the application's exceptions. usp_handle_exception re-raises a procedure's error as "2627: ..." with
    /// error number 50000, so the original number is read from the message too.
    /// </summary>
    private static async Task<T> Translate<T>(Func<Task<T>> action)
    {
        try
        {
            return await action();
        }
        catch (SqlException ex) when (Is(ex, 2601, 2627))
        {
            throw new DuplicateKeyException("A row with the same key already exists.", ex);
        }
        catch (SqlException ex) when (Is(ex, 547))
        {
            throw new ReferenceConstraintException("A foreign key rejected the change.", ex);
        }
        catch (SqlException ex) when (ex.Message.Contains("50010", StringComparison.Ordinal))
        {
            throw new ConcurrencyConflictException("The row was changed since it was read.", ex);
        }
    }

    private static bool Is(SqlException exception, params int[] numbers) =>
        numbers.Contains(exception.Number)
        || numbers.Any(n => exception.Message.StartsWith(n.ToString(System.Globalization.CultureInfo.InvariantCulture) + ":", StringComparison.Ordinal));
}
