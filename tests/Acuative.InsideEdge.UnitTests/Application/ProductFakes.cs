using Acuative.InsideEdge.Application.Setup.Products.Contracts;
using Acuative.InsideEdge.Application.Setup.Products.Persistence;

namespace Acuative.InsideEdge.UnitTests.Application;

/// <summary>In-memory product tables of the Products screen: answers the queries and records the writes.</summary>
internal sealed class FakeProductDb : IProductQueries, IProductStore
{
    public static readonly byte[] Version = [0, 0, 0, 0, 0, 0, 9, 1];

    public List<ProductDto> Products { get; } = [];

    public HashSet<int> ActiveManufacturers { get; } = [139, 141];

    public List<ProductCodeOption> Classes { get; } = [new("CON", "CONSUMABLES"), new("EFI", "EFI INSTALLATION MATERIAL")];

    public List<ProductCodeOption> StockingCodes { get; } = [new("AST", "ASSET"), new("INV", "INVENTORY"), new("SVC", "SERVICE")];

    public List<ProductCodeOption> InventoryTypes { get; } = [new("INV", "FULLY TRACKED"), new("XUR", "NOT TRACKED")];

    public List<ProductTaxCodeOption> TaxCodes { get; } =
        [new("HARDWARE", "P0000000", "HARDWARE SALES"), new("MTC-AGREEMENTS", "SM020200", "MAINTENANCE AGREEMENTS")];

    public List<ProductCodeOption> MemoCodes { get; } = [new("PROD-PCK", "PICKING TICKET REPORT"), new("PROD-STA", "STAGING TICKET REPORT")];

    /// <summary>Products found by usp_check_product (RMA, vendor or warehouse stock, open orders).</summary>
    public HashSet<(string ProductId, int ManufId)> InUse { get; } = [];

    public Dictionary<(string ProductId, int ManufId), List<ProductComponentDto>> Components { get; } = new();

    public HashSet<(string ProductId, int ManufId)> AssemblyTransfers { get; } = [];

    public List<ProductPartCandidate> ActiveParts { get; } = [];

    public List<ProductCommentDto> Comments { get; } = [];

    public List<ProductSearchCriteria> Searches { get; } = [];

    public List<string> PartPatterns { get; } = [];

    public List<(ProductSaveValues Values, bool IsNew, byte[]? RowVersion, int UserId)> Saves { get; } = [];

    public List<(string ProductId, int ManufId, byte[] RowVersion)> Deletes { get; } = [];

    public List<ProductComponentPlan> ComponentPlans { get; } = [];

    public List<(string ProductId, int ManufId, string Type, string Comments, int UserId)> CommentInserts { get; } = [];

    public List<(string ProductId, int ManufId, string CommentDate)> CommentDeletes { get; } = [];

    /// <summary>The @sp_Message usp_i_u_product returns (1 saved, 2 already exists).</summary>
    public int SaveMessage { get; set; } = 1;

    /// <summary>Thrown by every write instead of writing.</summary>
    public Exception? WriteException { get; set; }

    public ProductDto Add(string productId = "CABLE-10M", int manufId = 141, Action<ProductDto>? change = null)
    {
        var product = new ProductDto
        {
            ProductKey = Products.Count + 100,
            ProductId = productId,
            ManufId = manufId,
            ProductDesc = "CABLE ASSY 10 METER",
            ProdInvTypeCd = "INV",
            StockingCd = "INV",
            SerialInd = "N",
            MfgListPrice = 30m,
            LastCost = 22.6m,
            CountableInd = "N",
            ActiveInd = "Y",
            BundledProdInd = "N",
            TaxCdType = "HARDWARE",
            MaintTaxCdType = "MTC-AGREEMENTS",
            Prod360ConsumableInd = "Y",
            EnteredBy = 11005,
            EnteredDt = new DateTime(2011, 3, 9, 22, 16, 0),
            LastUpdateUserId = 11005,
            LastUpdateDt = new DateTime(2026, 9, 1, 10, 0, 0),
            RowVersion = Version,
        };
        change?.Invoke(product);
        Products.Add(product);
        return product;
    }

    public Task<ProductSearchResult> SearchAsync(ProductSearchCriteria criteria, CancellationToken ct = default)
    {
        Searches.Add(criteria);
        var items = Products.Select(p => new ProductListItem { ProductKey = p.ProductKey, ProductId = p.ProductId, ManufId = p.ManufId, ProductDesc = p.ProductDesc }).ToList();
        return Task.FromResult(new ProductSearchResult(items, 1234));
    }

    public Task<ProductDto?> FindAsync(int productKey, CancellationToken ct = default) =>
        Task.FromResult(Products.FirstOrDefault(p => p.ProductKey == productKey));

    public Task<ProductDto?> FindByIdAsync(string productId, int manufId, CancellationToken ct = default) =>
        Task.FromResult(Products.FirstOrDefault(p => p.ProductId == productId && p.ManufId == manufId));

    public Task<bool> ExistsAsync(string productId, int manufId, CancellationToken ct = default) =>
        Task.FromResult(Products.Any(p => p.ProductId == productId && p.ManufId == manufId));

    public Task<bool> IsActiveManufacturerAsync(int manufId, CancellationToken ct = default) => Task.FromResult(ActiveManufacturers.Contains(manufId));

    public Task<IReadOnlyList<ProductManufacturerOption>> GetManufacturersAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<ProductManufacturerOption>>(ActiveManufacturers.Select(id => new ProductManufacturerOption(id, $"MANUF {id}", $"M{id}")).ToList());

    public Task<IReadOnlyList<ProductCodeOption>> GetProductClassesAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<ProductCodeOption>>(Classes);

    public Task<IReadOnlyList<ProductCodeOption>> GetStockingCodesAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<ProductCodeOption>>(StockingCodes);

    public Task<IReadOnlyList<ProductCodeOption>> GetInventoryTypesAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<ProductCodeOption>>(InventoryTypes);

    public Task<IReadOnlyList<ProductTaxCodeOption>> GetTaxCodesAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<ProductTaxCodeOption>>(TaxCodes);

    public Task<IReadOnlyList<ProductCodeOption>> GetMemoCodesAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<ProductCodeOption>>(MemoCodes);

    public Task<IReadOnlyList<ProductUsage>> GetUsageAsync(string productId, int manufId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<ProductUsage>>(
        [
            new("emp_rma_seg", false),
            new("order_prod_seg_ser", false),
            new("prod_vndr", false),
            new("prod_whse", InUse.Contains((productId, manufId))),
        ]);

    public Task<IReadOnlyList<ProductHistoryDto>> GetHistoryAsync(string productId, int manufId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<ProductHistoryDto>>([new ProductHistoryDto { LastUpdatedBy = "1 - ADMIN, SYS", OldActiveInd = "N", NewActiveInd = "Y" }]);

    public Task<IReadOnlyList<ProductComponentDto>> GetComponentsAsync(string productId, int manufId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<ProductComponentDto>>(Components.GetValueOrDefault((productId, manufId), []).ToList());

    public Task<bool> HasAssemblyTransfersAsync(string productId, int manufId, CancellationToken ct = default) =>
        Task.FromResult(AssemblyTransfers.Contains((productId, manufId)));

    public Task<IReadOnlyList<ProductPartCandidate>> FindPartCandidatesAsync(string pattern, int take, CancellationToken ct = default)
    {
        PartPatterns.Add(pattern);
        return Task.FromResult<IReadOnlyList<ProductPartCandidate>>(ActiveParts.Take(take).ToList());
    }

    public Task<ProductPartCandidate?> FindActivePartAsync(string productId, int manufId, CancellationToken ct = default) =>
        Task.FromResult(ActiveParts.FirstOrDefault(p => p.ProductId == productId && p.ManufId == manufId));

    public Task<IReadOnlyList<ProductCommentDto>> GetCommentsAsync(string productId, int manufId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<ProductCommentDto>>(Comments.ToList());

    public Task<int> SaveAsync(ProductSaveValues values, bool isNew, byte[]? rowVersion, int userId, CancellationToken ct = default)
    {
        ThrowIfFailing();
        Saves.Add((values, isNew, rowVersion, userId));
        if (SaveMessage == 1 && isNew)
        {
            Add(values.ProductId, values.ManufId, p => p.ProductDesc = values.ProductDesc);
        }

        return Task.FromResult(SaveMessage);
    }

    public Task DeleteAsync(string productId, int manufId, byte[] rowVersion, CancellationToken ct = default)
    {
        ThrowIfFailing();
        Deletes.Add((productId, manufId, rowVersion));
        return Task.CompletedTask;
    }

    public Task SaveComponentsAsync(string productId, int manufId, ProductComponentPlan plan, int userId, CancellationToken ct = default)
    {
        ThrowIfFailing();
        ComponentPlans.Add(plan);
        return Task.CompletedTask;
    }

    public Task InsertCommentAsync(string productId, int manufId, string commentTypeCd, string comments, int userId, CancellationToken ct = default)
    {
        ThrowIfFailing();
        CommentInserts.Add((productId, manufId, commentTypeCd, comments, userId));
        return Task.CompletedTask;
    }

    public Task DeleteCommentAsync(string productId, int manufId, string commentDate, byte[] rowVersion, CancellationToken ct = default)
    {
        ThrowIfFailing();
        CommentDeletes.Add((productId, manufId, commentDate));
        return Task.CompletedTask;
    }

    private void ThrowIfFailing()
    {
        if (WriteException is not null)
        {
            throw WriteException;
        }
    }
}
