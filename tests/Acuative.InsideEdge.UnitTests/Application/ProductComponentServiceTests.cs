using Acuative.InsideEdge.Application.Common.Exceptions;
using Acuative.InsideEdge.Application.Common.Resources;
using Acuative.InsideEdge.Application.Setup.Products.Contracts;
using Acuative.InsideEdge.Application.Setup.Products.Services;

namespace Acuative.InsideEdge.UnitTests.Application;

/// <summary>The legacy rules of the Components popup (BundledProduct.cs btnSav_Click and usp_i_u_bundled_product).</summary>
public sealed class ProductComponentServiceTests
{
    private static readonly byte[] PartVersion = [0, 0, 0, 0, 0, 0, 3, 3];
    private readonly FakeProductDb _db = new();
    private readonly ProductComponentService _service;
    private readonly ProductDto _bundle;

    public ProductComponentServiceTests()
    {
        _service = new ProductComponentService(new FakeUnitOfWork(), _db, _db, new FakeCurrentUser(42));
        _bundle = _db.Add("KIT-100", 139, p =>
        {
            p.BundledProdInd = "Y";
            p.Comments = "KIT FOR STORES";
        });
        _db.Components[(_bundle.ProductId, _bundle.ManufId)] =
        [
            new ProductComponentDto { ProductId = "PART-A", ManufId = 141, Qty = 1, RowVersion = PartVersion },
            new ProductComponentDto { ProductId = "PART-B", ManufId = 141, Qty = 2, RowVersion = PartVersion },
            new ProductComponentDto { ProductId = "PART-D", ManufId = 141, Qty = 4, RowVersion = PartVersion },
        ];
        foreach (var id in new[] { "PART-A", "PART-B", "PART-C", "PART-E" })
        {
            _db.ActiveParts.Add(new ProductPartCandidate { ProductId = id, ManufId = 141, MfgListPrice = 5m });
        }
    }

    private static ProductComponentRequest Stored(string productId, int qty) =>
        new() { ProductId = productId, ManufId = 141, Qty = qty, OriginalProductId = productId, OriginalManufId = 141, RowVersion = PartVersion };

    private static ProductComponentRequest New(string? productId, int? qty, int? manufId = 141) => new() { ProductId = productId, ManufId = manufId, Qty = qty };

    private static string[] PartErrors(Acuative.InsideEdge.SharedKernel.Results.Result<ProductComponentsDto> result)
    {
        Assert.True(result.IsFailure);
        Assert.Equal("validation.failed", result.Error.Code);
        return result.Error.ValidationErrors![nameof(SaveProductComponentsRequest.Parts)];
    }

    [Fact]
    public async Task The_popup_shows_the_parts_and_the_assembly_warning()
    {
        _db.AssemblyTransfers.Add((_bundle.ProductId, _bundle.ManufId));

        var result = await _service.GetAsync(_bundle.ProductKey);

        Assert.True(result.IsSuccess);
        Assert.Equal(3, result.Value.Parts.Count);
        Assert.True(result.Value.HasAssemblyTransfers);
        Assert.Equal("KIT-100", result.Value.Product.ProductId);
        Assert.Equal("record.not_found", (await _service.GetAsync(9999)).Error.Code);
    }

    [Fact]
    public async Task Only_a_bundled_product_has_component_parts()
    {
        var single = _db.Add("SINGLE", 141);

        var result = await _service.SaveAsync(single.ProductKey, new SaveProductComponentsRequest { Parts = [New("PART-C", 1)] });

        Assert.Equal([ErrorMessages.ProductNotBundled], PartErrors(result));
    }

    [Fact]
    public async Task Every_line_follows_the_legacy_save_checks_in_order()
    {
        var request = new SaveProductComponentsRequest
        {
            Parts =
            [
                New(" ", 1),
                New("PART-C", null),
                New("PART-C", 0),
                New("PART-C", 1_000_000),
                New("PART-C", 1, manufId: null),
                New("kit-100", 1, manufId: 139),
                New("PART-C", 1),
                New("part-c", 2),
                New("PART-Z", 1),
            ],
        };

        var errors = PartErrors(await _service.SaveAsync(_bundle.ProductKey, request));

        Assert.Equal(
        [
            string.Format(ErrorMessages.ProductComponentProductRequired, 1),
            string.Format(ErrorMessages.ProductComponentQuantityRequired, 2),
            string.Format(ErrorMessages.ProductComponentQuantityPositive, 3),
            string.Format(ErrorMessages.ProductComponentQuantityTooLarge, 4),
            string.Format(ErrorMessages.ProductComponentManufacturerRequired, 5),
            string.Format(ErrorMessages.ProductComponentIsBundle, 6),
            string.Format(ErrorMessages.ProductComponentDuplicate, 8),
            string.Format(ErrorMessages.ProductComponentNotActive, 9),
        ], errors);
        Assert.Equal("Component part 2: enter the quantity.", errors[1]);
        Assert.Empty(_db.ComponentPlans);
    }

    [Fact]
    public async Task A_save_writes_the_removed_the_changed_and_the_new_lines()
    {
        var request = new SaveProductComponentsRequest
        {
            Parts = [Stored("PART-A", 3), Stored("PART-B", 2), New("part-c", 5)],
            Removed = [new RemovedProductComponentRequest { ProductId = "PART-D", ManufId = 141, RowVersion = PartVersion }],
        };

        var result = await _service.SaveAsync(_bundle.ProductKey, request);

        Assert.True(result.IsSuccess);
        var plan = Assert.Single(_db.ComponentPlans);
        Assert.False(plan.CommentsChanged);
        Assert.Equal(new ProductComponentRemoval("PART-D", 141, PartVersion), Assert.Single(plan.Deletes));
        var update = Assert.Single(plan.Updates);
        Assert.Equal(("PART-A", 141, 3, "PART-A", 141), (update.ProductId, update.ManufId, update.Qty, update.OriginalProductId, update.OriginalManufId));
        var insert = Assert.Single(plan.Inserts);
        Assert.Equal(("PART-C", 141, 5), (insert.ProductId, insert.ManufId, insert.Qty));
        Assert.Null(insert.RowVersion);
    }

    [Fact]
    public async Task A_stored_line_can_take_another_product()
    {
        var request = new SaveProductComponentsRequest { Parts = [new ProductComponentRequest { ProductId = "PART-E", ManufId = 141, Qty = 1, OriginalProductId = "PART-A", OriginalManufId = 141, RowVersion = PartVersion }] };

        Assert.True((await _service.SaveAsync(_bundle.ProductKey, request)).IsSuccess);

        var update = Assert.Single(Assert.Single(_db.ComponentPlans).Updates);
        Assert.Equal(("PART-E", "PART-A"), (update.ProductId, update.OriginalProductId));
    }

    [Fact]
    public async Task An_unchanged_grid_writes_nothing()
    {
        var request = new SaveProductComponentsRequest { Parts = [Stored("PART-A", 1), Stored("PART-B", 2), Stored("PART-D", 4)], Comments = " KIT FOR STORES " };

        Assert.True((await _service.SaveAsync(_bundle.ProductKey, request)).IsSuccess);

        Assert.Empty(_db.ComponentPlans);
    }

    [Fact]
    public async Task Changed_comments_are_written_with_the_product_row_version()
    {
        var withoutVersion = await _service.SaveAsync(_bundle.ProductKey, new SaveProductComponentsRequest { Comments = "NEW KIT" });
        Assert.Equal([ErrorMessages.RecordRowVersionRequired], withoutVersion.Error.ValidationErrors![nameof(SaveProductComponentsRequest.RowVersion)]);

        var angle = await _service.SaveAsync(_bundle.ProductKey, new SaveProductComponentsRequest { Comments = "<KIT>", RowVersion = FakeProductDb.Version });
        Assert.Equal([ErrorMessages.AngleBracketsNotAllowed], angle.Error.ValidationErrors![nameof(SaveProductComponentsRequest.Comments)]);

        Assert.True((await _service.SaveAsync(_bundle.ProductKey, new SaveProductComponentsRequest { Comments = " new kit ", RowVersion = FakeProductDb.Version })).IsSuccess);
        var plan = Assert.Single(_db.ComponentPlans);
        Assert.True(plan.CommentsChanged);
        Assert.Equal("new kit", plan.Comments);
        Assert.Equal(FakeProductDb.Version, plan.ProductRowVersion);
    }

    [Fact]
    public async Task Lines_changed_by_another_user_are_a_concurrency_conflict()
    {
        var missing = new SaveProductComponentsRequest { Parts = [Stored("PART-X", 1)] };
        Assert.Equal("record.concurrency_conflict", (await _service.SaveAsync(_bundle.ProductKey, missing)).Error.Code);

        var removed = new SaveProductComponentsRequest { Removed = [new RemovedProductComponentRequest { ProductId = "PART-D", ManufId = 141 }] };
        Assert.Equal("record.concurrency_conflict", (await _service.SaveAsync(_bundle.ProductKey, removed)).Error.Code);

        _db.WriteException = new ConcurrencyConflictException("changed");
        var changed = new SaveProductComponentsRequest { Parts = [Stored("PART-A", 9)] };
        Assert.Equal("record.concurrency_conflict", (await _service.SaveAsync(_bundle.ProductKey, changed)).Error.Code);
    }

    [Fact]
    public async Task The_part_search_needs_two_letters_of_an_active_product_id()
    {
        Assert.Equal([ErrorMessages.ProductSearchIdTooShort], (await _service.FindPartsAsync(" p ")).Error.ValidationErrors!["ProductId"]);

        var parts = await _service.FindPartsAsync("pa?t");

        Assert.Equal(4, parts.Value.Count);
        Assert.Equal("PA_T%", Assert.Single(_db.PartPatterns));
    }
}
