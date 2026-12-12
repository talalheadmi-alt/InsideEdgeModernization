using System.Data;
using System.Globalization;
using System.Linq.Expressions;
using Acuative.InsideEdge.Application.Common.Exceptions;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Products.Contracts;
using Acuative.InsideEdge.Application.Setup.Products.Persistence;
using Acuative.InsideEdge.Domain.Setup.Geography;
using Acuative.InsideEdge.Domain.Setup.Products;
using Acuative.InsideEdge.Domain.Setup.ReferenceCodes;
using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Products.Queries;

/// <summary>
/// Queries of the Products screen and its Components, Internal Comments and Product History popups over the legacy
/// product, manufacturer, prod_class, stocking_status, prod_inv_type, tax_code, bundled_prod, prod_chg, prod_int_comments
/// and comment_type tables (shared with the running WinForms application; no schema change). They are LINQ queries on the
/// tables EF maps. The product save runs the legacy usp_i_u_product, so the product row and its change history
/// (prod_chg) are written exactly as the WinForms screen writes them; the other writes are the statements of
/// usp_i_u_bundled_product, usp_i_product_comments and the legacy delete, matching curr_timestamp. The in-use checks are
/// the ones of usp_check_product.
/// </summary>
public sealed class ProductQueries(IDapperContext dapper, AppDbContext context) : IProductQueries, IProductStore
{
    /// <summary>The ORDER BY column of each sort key of the list (the key's case is ignored).</summary>
    private static readonly Dictionary<string, Func<IQueryable<ProductRow>, bool, IOrderedQueryable<ProductRow>>> SortColumns =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["productId"] = By(r => r.Product.ProductId),
            ["productDesc"] = By(r => r.Product.ProductDescription),
            ["manufName"] = By(r => r.Manufacturer!.ManufName),
            ["manufShortName"] = By(r => r.Manufacturer!.ManufShortName),
            ["prodClassCd"] = By(r => r.Product.ProductClassCode),
            ["stockingCd"] = By(r => r.Product.StockingCode),
            ["prodInvTypeCd"] = By(r => r.Product.ProductInventoryTypeCode),
            ["serialInd"] = By(r => r.Product.SerialIndicator),
            ["countableInd"] = By(r => r.Product.CountableIndicator),
            ["bundledProdInd"] = By(r => r.Product.BundledProductIndicator),
            ["activeInd"] = By(r => r.Product.ActiveIndicator),
            ["mfgListPrice"] = By(r => r.Product.ManufacturerListPrice),
            ["lastUpdateDt"] = By(r => r.Product.LastUpdateDateTime),
        };

    private static readonly string[] AssemblyReasons = ["ASM", "DIS"];

    private static readonly string[] ClosedOrderStatuses = ["C", "X"];

    private IQueryable<Product> Products => context.Set<Product>();

    private IQueryable<Manufacturer> Manufacturers => context.Set<Manufacturer>();

    private IQueryable<Employee> Employees => context.Set<Employee>();

    private IQueryable<BundledProduct> BundledProducts => context.Set<BundledProduct>();

    // ---- Product list and form ----

    public async Task<ProductSearchResult> SearchAsync(ProductSearchCriteria criteria, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(criteria);
        var value = criteria.Value;
        var products = Products;
        var filtered = criteria.Mode is ProductSearchModes.ProductId or ProductSearchModes.ProductDesc or ProductSearchModes.ProdClassCd
            or ProductSearchModes.ContainedPhrase;
        if (filtered && value is null)
        {
            // "LIKE NULL" and "= NULL" match no row.
            products = products.Where(p => false);
        }
        else
        {
            switch (criteria.Mode)
            {
                case ProductSearchModes.ProductId:
                    products = products.Where(p => EF.Functions.Like(p.ProductId, value!));
                    break;
                case ProductSearchModes.ProductDesc:
                    products = products.Where(p => EF.Functions.Like(p.ProductDescription, value!));
                    break;
                case ProductSearchModes.ProdClassCd:
                    products = products.Where(p => p.ProductClassCode == value);
                    break;
                case ProductSearchModes.ContainedPhrase:
                    products = products.Where(p => EF.Functions.Like(p.ProductId, value!) || EF.Functions.Like(p.ProductDescription, value!));
                    break;
            }
        }

        if (criteria.ActiveOnly)
        {
            products = products.Where(p => p.ActiveIndicator == "Y");
        }

        var total = await products.CountAsync(ct);
        var rows = from product in products
                   join manufacturer in Manufacturers on product.ManufacturerId equals manufacturer.ManufId into manufacturers
                   from manufacturer in manufacturers.DefaultIfEmpty()
                   select new ProductRow { Product = product, Manufacturer = manufacturer };
        var ordered = criteria.SortBy is { } sortBy && SortColumns.TryGetValue(sortBy, out var sort)
            ? sort(rows, criteria.SortDescending).ThenBy(r => r.Product.ProductId)
            : rows.OrderBy(r => r.Product.ProductId);
        var items = await ordered
            .ThenBy(r => r.Product.ManufacturerId)
            .Skip(criteria.Skip)
            .Take(criteria.Take)
            .Select(r => new ProductListItem
            {
                ProductKey = r.Product.IdentityProductId,
                ProductId = r.Product.ProductId.TrimEnd(),
                ManufId = r.Product.ManufacturerId,
                ProductDesc = r.Product.ProductDescription.TrimEnd(),
                ManufName = r.Manufacturer!.ManufName.TrimEnd(),
                ManufShortName = r.Manufacturer!.ManufShortName.TrimEnd(),
                ProdClassCd = r.Product.ProductClassCode!.TrimEnd(),
                StockingCd = r.Product.StockingCode!.TrimEnd(),
                ProdInvTypeCd = r.Product.ProductInventoryTypeCode.TrimEnd(),
                SerialInd = r.Product.SerialIndicator,
                CountableInd = r.Product.CountableIndicator,
                BundledProdInd = r.Product.BundledProductIndicator,
                ActiveInd = r.Product.ActiveIndicator,
                MfgListPrice = r.Product.ManufacturerListPrice,
                LastUpdateDt = r.Product.LastUpdateDateTime,
            })
            .ToListAsync(ct);
        return new ProductSearchResult(items, total);
    }

    public Task<ProductDto?> FindAsync(int productKey, CancellationToken ct = default) =>
        Details(p => p.IdentityProductId == productKey).FirstOrDefaultAsync(ct);

    public Task<ProductDto?> FindByIdAsync(string productId, int manufId, CancellationToken ct = default) =>
        Details(p => p.ProductId == productId && p.ManufacturerId == manufId).FirstOrDefaultAsync(ct);

    public Task<bool> ExistsAsync(string productId, int manufId, CancellationToken ct = default) =>
        Products.AnyAsync(p => p.ProductId == productId && p.ManufacturerId == manufId, ct);

    public Task<bool> IsActiveManufacturerAsync(int manufId, CancellationToken ct = default) =>
        Manufacturers.AnyAsync(m => m.ManufId == manufId && m.ActiveInd == "Y", ct);

    // ---- Dropdowns ----

    public async Task<IReadOnlyList<ProductManufacturerOption>> GetManufacturersAsync(CancellationToken ct = default) =>
        await Manufacturers
            .Where(m => m.ActiveInd == "Y")
            .OrderBy(m => m.ManufName)
            .ThenBy(m => m.ManufId)
            .Select(m => new ProductManufacturerOption(m.ManufId, m.ManufName.TrimEnd(), m.ManufShortName.TrimEnd()))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<ProductCodeOption>> GetProductClassesAsync(CancellationToken ct = default) =>
        await context.Set<ProdClass>()
            .OrderBy(c => c.ProdClassCd)
            .Select(c => new ProductCodeOption(c.ProdClassCd.TrimEnd(), c.ProdClassDesc.TrimEnd()))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<ProductCodeOption>> GetStockingCodesAsync(CancellationToken ct = default) =>
        await context.Set<StockingStatus>()
            .Where(s => s.ActiveInd == "Y")
            .OrderBy(s => s.StockingCd)
            .Select(s => new ProductCodeOption(s.StockingCd.TrimEnd(), s.StockingDesc.TrimEnd()))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<ProductCodeOption>> GetInventoryTypesAsync(CancellationToken ct = default) =>
        await context.Set<ProdInvType>()
            .OrderBy(i => i.ProdInvTypeCd)
            .Select(i => new ProductCodeOption(i.ProdInvTypeCd.TrimEnd(), i.ProdInvTypeDesc.TrimEnd()))
            .ToListAsync(ct);

    /// <summary>One row per tax code type with an active tax code, in the order of the type's first tax code.</summary>
    public async Task<IReadOnlyList<ProductTaxCodeOption>> GetTaxCodesAsync(CancellationToken ct = default) =>
        await (from code in context.Set<TaxCode>()
               join type in context.Set<TaxCodeType>() on code.TaxCodeType equals type.Code
               where code.ActiveIndicator == "Y"
               group new { code, type } by type.Code into taxType
               orderby taxType.Min(row => row.code.TaxCodeId)
               select new ProductTaxCodeOption(
                   taxType.Key.TrimEnd(),
                   taxType.Min(row => row.code.Code.TrimEnd())!,
                   taxType.Min(row => row.type.TaxCodeTypeDescription!.TrimEnd())))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<ProductCodeOption>> GetMemoCodesAsync(CancellationToken ct = default)
    {
        var codes = ProductText.MemoCodes;
        return await context.Set<CommentType>()
            .Where(t => t.ProgramInd == "p" && codes.Contains(t.CommentTypeCd))
            .OrderBy(t => t.CommentTypeCd)
            .Select(t => new ProductCodeOption(t.CommentTypeCd.TrimEnd(), t.CommentTypeDesc.TrimEnd()))
            .ToListAsync(ct);
    }

    // ---- Checks and popups ----

    /// <summary>The tables usp_check_product looks at, each with whether it still references the product.</summary>
    public async Task<IReadOnlyList<ProductUsage>> GetUsageAsync(string productId, int manufId, CancellationToken ct = default)
    {
        var returns = await context.Set<EmployeeRmaSegment>().AnyAsync(r => r.ProductId == productId && r.ManufacturerId == manufId, ct);
        var openOrders = await (from serial in context.Set<OrderProductSegmentSerial>()
                                join order in context.Set<OrderProduct>() on serial.OpsTicketNumber equals order.OpsTicketNumber
                                where serial.ProductId == productId && serial.ManufacturerId == manufId && !ClosedOrderStatuses.Contains(order.StatusCode)
                                select serial).AnyAsync(ct);
        var vendors = await context.Set<ProductVendor>().AnyAsync(v => v.ProductId == productId && v.ManufacturerId == manufId, ct);
        var warehouses = await context.Set<ProductWarehouse>().AnyAsync(w => w.ProductId == productId && w.ManufacturerId == manufId, ct);
        return
        [
            new ProductUsage("emp_rma_seg", returns),
            new ProductUsage("order_prod_seg_ser", openOrders),
            new ProductUsage("prod_vndr", vendors),
            new ProductUsage("prod_whse", warehouses),
        ];
    }

    public async Task<IReadOnlyList<ProductHistoryDto>> GetHistoryAsync(string productId, int manufId, CancellationToken ct = default) =>
        await (from change in context.Set<ProductChange>()
               join employee in Employees on change.LastUpdateUserId equals employee.EmployeeId
               where change.ProductId == productId && change.ManufacturerId == manufId
               orderby change.LastChangedDateTime, change.LastUpdateDateTime
               select new ProductHistoryDto
               {
                   LastChangedDt = change.LastChangedDateTime,
                   LastUpdatedBy = employee.EmployeeId.ToString() + " - " + employee.LastName.TrimEnd() + ", " + employee.FirstName.TrimEnd(),
                   LastUpdateDt = change.LastUpdateDateTime,
                   OldActiveInd = change.OldActiveIndicator,
                   NewActiveInd = change.NewActiveIndicator,
                   OldSerialInd = change.OldSerialIndicator,
                   NewSerialInd = change.NewSerialIndicator,
                   OldProdInvTypeCd = change.OldProductInventoryTypeCode!.TrimEnd(),
                   NewProdInvTypeCd = change.NewProductInventoryTypeCode!.TrimEnd(),
                   OldMfgListPrice = change.OldManufacturerListPrice,
                   NewMfgListPrice = change.NewManufacturerListPrice,
                   OldBundledProdInd = change.OldBundledProductIndicator,
                   NewBundledProdInd = change.NewBundledProductIndicator,
                   OldCountableInd = change.OldCountableIndicator,
                   NewCountableInd = change.NewCountableIndicator,
                   MergedToProductId = change.MergedToProductId!.TrimEnd(),
                   MergedToManufId = change.MergedToManufacturerId == 0 ? null : change.MergedToManufacturerId,
                   OldTaxCdType = change.OldTaxCodeType!.TrimEnd(),
                   NewTaxCdType = change.NewTaxCodeType!.TrimEnd(),
                   OldMaintTaxCdType = change.OldMaintenanceTaxCodeType!.TrimEnd(),
                   NewMaintTaxCdType = change.NewMaintenanceTaxCodeType!.TrimEnd(),
                   OldProd360ConsumableInd = change.OldProduct360ConsumableIndicator,
                   NewProd360ConsumableInd = change.NewProduct360ConsumableIndicator,
               })
            .ToListAsync(ct);

    public async Task<IReadOnlyList<ProductComponentDto>> GetComponentsAsync(string productId, int manufId, CancellationToken ct = default) =>
        await (from part in BundledProducts
               join product in Products on new { part.ProductId, part.ManufacturerId } equals new { product.ProductId, product.ManufacturerId }
               join manufacturer in Manufacturers on product.ManufacturerId equals manufacturer.ManufId
               where part.BundledProductId == productId && part.BundledManufacturerId == manufId
               orderby part.ProductId, part.ManufacturerId
               select new ProductComponentDto
               {
                   ProductId = part.ProductId.TrimEnd(),
                   ManufId = part.ManufacturerId,
                   ProductDesc = product.ProductDescription.TrimEnd(),
                   ManufName = manufacturer.ManufName.TrimEnd(),
                   ManufShortName = manufacturer.ManufShortName.TrimEnd(),
                   MfgListPrice = product.ManufacturerListPrice,
                   Qty = part.Quantity,
                   ActiveInd = product.ActiveIndicator,
                   LastUpdateUserId = part.LastUpdateUserId,
                   LastUpdateDt = part.LastUpdateDateTime,
                   RowVersion = part.RowVersion,
               })
            .ToListAsync(ct);

    public Task<bool> HasAssemblyTransfersAsync(string productId, int manufId, CancellationToken ct = default) =>
        (from segment in context.Set<ProductTransferSegment>()
         join transfer in context.Set<ProductTransfer>() on segment.ProductTransferNumber equals transfer.ProductTransferNumber
         where segment.ProductId == productId && segment.ManufacturerId == manufId && AssemblyReasons.Contains(segment.ReasonCodeType)
         select segment).AnyAsync(ct);

    public async Task<IReadOnlyList<ProductPartCandidate>> FindPartCandidatesAsync(string pattern, int take, CancellationToken ct = default) =>
        await PartCandidates(p => EF.Functions.Like(p.ProductId, pattern))
            .OrderBy(row => row.Product.ProductId)
            .ThenBy(row => row.Product.ManufacturerId)
            .Take(take)
            .Select(PartCandidate)
            .ToListAsync(ct);

    public Task<ProductPartCandidate?> FindActivePartAsync(string productId, int manufId, CancellationToken ct = default) =>
        PartCandidates(p => p.ProductId == productId && p.ManufacturerId == manufId).Select(PartCandidate).FirstOrDefaultAsync(ct);

    /// <summary>The PROD-PCK and PROD-STA comments of a product; CommentKey is comment_dt as style 121 digits (yyyyMMddHHmmssfff).</summary>
    public async Task<IReadOnlyList<ProductCommentDto>> GetCommentsAsync(string productId, int manufId, CancellationToken ct = default)
    {
        var codes = ProductText.MemoCodes;
        var rows = await (from comment in context.Set<ProductInternalComment>()
                          join type in context.Set<CommentType>() on comment.CommentTypeCode equals type.CommentTypeCd
                          join employee in Employees on comment.LastUpdateUserId equals employee.EmployeeId
                          where comment.ProductId == productId && comment.ManufacturerId == manufId && codes.Contains(comment.CommentTypeCode!)
                          orderby comment.CommentDateTime
                          select new
                          {
                              // DATEPART(millisecond) is the value SQL Server prints (.003, .007), which DateTime's own ticks are not.
                              Milliseconds = comment.CommentDateTime.Millisecond,
                              Comment = new ProductCommentDto
                              {
                                  CommentDt = comment.CommentDateTime,
                                  CommentTypeCd = comment.CommentTypeCode!.TrimEnd(),
                                  CommentTypeDesc = type.CommentTypeDesc.TrimEnd(),
                                  Comments = comment.Comments,
                                  LastUpdatedBy = comment.LastUpdateUserId.ToString() + " - " + employee.LastName.TrimEnd() + ", " + employee.FirstName.TrimEnd(),
                                  LastUpdateDt = comment.LastUpdateDateTime,
                                  RowVersion = comment.RowVersion,
                              },
                          })
            .ToListAsync(ct);
        foreach (var row in rows)
        {
            row.Comment.CommentKey = row.Comment.CommentDt.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture)
                + row.Milliseconds.ToString("000", CultureInfo.InvariantCulture);
        }

        return rows.Select(row => row.Comment).ToList();
    }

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
            var deleted = await Products
                .Where(p => p.ProductId == productId && p.ManufacturerId == manufId && p.RowVersion == rowVersion)
                .ExecuteDeleteAsync(ct);
            return deleted > 0 ? deleted : throw new ConcurrencyConflictException("The product was changed or deleted since it was read.");
        });

    public Task SaveComponentsAsync(string productId, int manufId, ProductComponentPlan plan, int userId, CancellationToken ct = default) =>
        Translate(async () =>
        {
            ArgumentNullException.ThrowIfNull(plan);
            if (plan.CommentsChanged)
            {
                var comments = plan.Comments;
                var productVersion = plan.ProductRowVersion;
                var updated = await Products
                    .Where(p => p.ProductId == productId && p.ManufacturerId == manufId && p.RowVersion == productVersion)
                    .ExecuteUpdateAsync(
                        setters => setters
                            .SetProperty(p => p.Comments, comments)
                            .SetProperty(p => p.LastUpdateUserId, userId)
                            .SetProperty(p => p.LastUpdateDateTime, p => DateTime.Now),
                        ct);
                if (updated == 0)
                {
                    throw new ConcurrencyConflictException("The product was changed since it was read.");
                }
            }

            foreach (var removal in plan.Deletes)
            {
                var deleted = await BundledProducts
                    .Where(b => b.BundledProductId == productId && b.BundledManufacturerId == manufId
                        && b.ProductId == removal.ProductId && b.ManufacturerId == removal.ManufId && b.RowVersion == removal.RowVersion)
                    .ExecuteDeleteAsync(ct);
                if (deleted == 0)
                {
                    throw new ConcurrencyConflictException("A component part was changed or removed since it was read.");
                }
            }

            foreach (var change in plan.Updates)
            {
                var updated = await BundledProducts
                    .Where(b => b.BundledProductId == productId && b.BundledManufacturerId == manufId
                        && b.ProductId == change.OriginalProductId && b.ManufacturerId == change.OriginalManufId && b.RowVersion == change.RowVersion)
                    .ExecuteUpdateAsync(
                        setters => setters
                            .SetProperty(b => b.ProductId, change.ProductId)
                            .SetProperty(b => b.ManufacturerId, change.ManufId)
                            .SetProperty(b => b.Quantity, change.Qty)
                            .SetProperty(b => b.LastUpdateUserId, userId)
                            .SetProperty(b => b.LastUpdateDateTime, b => DateTime.Now),
                        ct);
                if (updated == 0)
                {
                    throw new ConcurrencyConflictException("A component part was changed or removed since it was read.");
                }
            }

            foreach (var change in plan.Inserts)
            {
                await InsertAsync(
                    new BundledProduct
                    {
                        BundledProductId = productId,
                        BundledManufacturerId = manufId,
                        ProductId = change.ProductId,
                        ManufacturerId = change.ManufId,
                        Quantity = change.Qty,
                        LastUpdateUserId = userId,
                        LastUpdateDateTime = DateTime.Now,
                    },
                    ct);
            }

            return plan.Deletes.Count + plan.Updates.Count + plan.Inserts.Count;
        });

    public Task InsertCommentAsync(string productId, int manufId, string commentTypeCd, string comments, int userId, CancellationToken ct = default) =>
        Translate(async () =>
        {
            var now = DateTime.Now;
            await InsertAsync(
                new ProductInternalComment
                {
                    ProductId = productId,
                    ManufacturerId = manufId,
                    CommentDateTime = now,
                    CommentTypeCode = commentTypeCd,
                    Comments = comments,
                    LastUpdateUserId = userId,
                    LastUpdateDateTime = now,
                },
                ct);
            return 1;
        });

    public Task DeleteCommentAsync(string productId, int manufId, string commentDate, byte[] rowVersion, CancellationToken ct = default) =>
        Translate(async () =>
        {
            // Raw SQL: EF has no translation of CONVERT(datetime, text, 121), which decides the match (rounding to 1/300 s) and the error 241 of a text that is not a date.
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

    /// <summary>The product form: the product with its manufacturer, class, stocking and inventory type descriptions.</summary>
    private IQueryable<ProductDto> Details(Expression<Func<Product, bool>> filter) =>
        from product in Products.Where(filter)
        join manufacturer in Manufacturers on product.ManufacturerId equals manufacturer.ManufId into manufacturers
        from manufacturer in manufacturers.DefaultIfEmpty()
        join productClass in context.Set<ProdClass>() on product.ProductClassCode equals productClass.ProdClassCd into productClasses
        from productClass in productClasses.DefaultIfEmpty()
        join stocking in context.Set<StockingStatus>() on product.StockingCode equals stocking.StockingCd into stockings
        from stocking in stockings.DefaultIfEmpty()
        join inventoryType in context.Set<ProdInvType>() on product.ProductInventoryTypeCode equals inventoryType.ProdInvTypeCd into inventoryTypes
        from inventoryType in inventoryTypes.DefaultIfEmpty()
        select new ProductDto
        {
            ProductKey = product.IdentityProductId,
            ProductId = product.ProductId.TrimEnd(),
            ManufId = product.ManufacturerId,
            ProductDesc = product.ProductDescription.TrimEnd(),
            ProdInvTypeCd = product.ProductInventoryTypeCode.TrimEnd(),
            StockingCd = product.StockingCode!.TrimEnd(),
            ProdClassCd = product.ProductClassCode!.TrimEnd(),
            SerialInd = product.SerialIndicator,
            MfgListPrice = product.ManufacturerListPrice,
            LastCost = product.LastCost,
            CommissionBaseAmt = product.CommissionBaseAmount,
            CountableInd = product.CountableIndicator == "Y" ? "Y" : "N",
            ActiveInd = product.ActiveIndicator,
            Comments = product.Comments,
            BundledProdInd = product.BundledProductIndicator,
            TaxCdType = product.TaxCodeType!.TrimEnd(),
            MaintTaxCdType = product.MaintenanceTaxCodeType!.TrimEnd(),
            Prod360ConsumableInd = product.Product360ConsumableIndicator == "Y" ? "Y" : "N",
            EnteredBy = product.EnteredBy,
            EnteredDt = product.EnteredDate,
            LastUpdateUserId = product.LastUpdateUserId,
            LastUpdateDt = product.LastUpdateDateTime,
            RowVersion = product.RowVersion,
            ManufName = manufacturer!.ManufName.TrimEnd(),
            ManufShortName = manufacturer!.ManufShortName.TrimEnd(),
            ProdClassDesc = productClass!.ProdClassDesc.TrimEnd(),
            StockingDesc = stocking!.StockingDesc.TrimEnd(),
            ProdInvTypeDesc = inventoryType!.ProdInvTypeDesc.TrimEnd(),
            EnteredByName = Employees
                .Where(e => e.EmployeeId == product.EnteredBy)
                .Select(e => e.EmployeeId.ToString() + " - " + e.LastName.TrimEnd() + ", " + e.FirstName.TrimEnd())
                .FirstOrDefault() ?? product.EnteredBy.ToString(),
            LastUpdateUserName = Employees
                .Where(e => e.EmployeeId == product.LastUpdateUserId)
                .Select(e => e.EmployeeId.ToString() + " - " + e.LastName.TrimEnd() + ", " + e.FirstName.TrimEnd())
                .FirstOrDefault() ?? product.LastUpdateUserId.ToString(),
            HasComponents = BundledProducts.Any(b => b.BundledProductId == product.ProductId && b.BundledManufacturerId == product.ManufacturerId),
        };

    /// <summary>The active products matching a filter, with their manufacturer (an inner join, as in the part lookups).</summary>
    private IQueryable<ProductRow> PartCandidates(Expression<Func<Product, bool>> filter) =>
        from product in Products.Where(filter).Where(p => p.ActiveIndicator == "Y")
        join manufacturer in Manufacturers on product.ManufacturerId equals manufacturer.ManufId
        select new ProductRow { Product = product, Manufacturer = manufacturer };

    private static readonly Expression<Func<ProductRow, ProductPartCandidate>> PartCandidate = row => new ProductPartCandidate
    {
        ProductId = row.Product.ProductId.TrimEnd(),
        ManufId = row.Product.ManufacturerId,
        ProductDesc = row.Product.ProductDescription.TrimEnd(),
        ManufName = row.Manufacturer!.ManufName.TrimEnd(),
        ManufShortName = row.Manufacturer!.ManufShortName.TrimEnd(),
        MfgListPrice = row.Product.ManufacturerListPrice,
        SerialInd = row.Product.SerialIndicator,
    };

    private static Func<IQueryable<ProductRow>, bool, IOrderedQueryable<ProductRow>> By<TKey>(Expression<Func<ProductRow, TKey>> key) =>
        (rows, descending) => descending ? rows.OrderByDescending(key) : rows.OrderBy(key);

    /// <summary>Inserts one row through the change tracker and detaches it again, also when the insert fails.</summary>
    private async Task InsertAsync<TEntity>(TEntity entity, CancellationToken ct)
        where TEntity : class
    {
        context.Add(entity);
        try
        {
            await context.SaveChangesAsync(ct);
        }
        finally
        {
            context.Entry(entity).State = EntityState.Detached;
        }
    }

    /// <summary>
    /// Locks the product row and checks that it still has the version the user read (RAISERROR 50010 of the procedure has no sys.messages row).
    /// Raw SQL: EF cannot send the UPDLOCK, HOLDLOCK table hints that keep the row locked until usp_i_u_product runs.
    /// </summary>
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

    private static DbString Ansi(string? value, int length) => new() { Value = value, IsAnsi = true, Length = length };

    private static DbString Fixed(string? value, int length) => new() { Value = value, IsAnsi = true, IsFixedLength = true, Length = length };

    /// <summary>
    /// SQL errors as the application's exceptions: the SqlException itself (Dapper, ExecuteUpdate, ExecuteDelete) or the one
    /// inside a DbUpdateException (SaveChanges). usp_handle_exception re-raises a procedure's error as "2627: ..." with error
    /// number 50000, so the original number is read from the message too.
    /// </summary>
    private static async Task<T> Translate<T>(Func<Task<T>> action)
    {
        try
        {
            return await action();
        }
        catch (Exception ex) when (SqlError(ex) is { } sql && Is(sql, 2601, 2627))
        {
            throw new DuplicateKeyException("A row with the same key already exists.", ex);
        }
        catch (Exception ex) when (SqlError(ex) is { } sql && Is(sql, 547))
        {
            throw new ReferenceConstraintException("A foreign key rejected the change.", ex);
        }
        catch (Exception ex) when (SqlError(ex) is { } sql && sql.Message.Contains("50010", StringComparison.Ordinal))
        {
            throw new ConcurrencyConflictException("The row was changed since it was read.", ex);
        }
    }

    private static SqlException? SqlError(Exception exception) =>
        exception as SqlException ?? (exception as DbUpdateException)?.InnerException as SqlException;

    private static bool Is(SqlException exception, params int[] numbers) =>
        numbers.Contains(exception.Number)
        || numbers.Any(n => exception.Message.StartsWith(n.ToString(CultureInfo.InvariantCulture) + ":", StringComparison.Ordinal));

    /// <summary>A product with its manufacturer (null when the list's left join finds none).</summary>
    private sealed class ProductRow
    {
        public Product Product { get; init; } = null!;

        public Manufacturer? Manufacturer { get; init; }
    }
}
