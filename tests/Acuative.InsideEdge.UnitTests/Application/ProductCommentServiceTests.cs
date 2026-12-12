using Acuative.InsideEdge.Application.Common.Exceptions;
using Acuative.InsideEdge.Application.Common.Resources;
using Acuative.InsideEdge.Application.Setup.Products.Contracts;
using Acuative.InsideEdge.Application.Setup.Products.Services;

namespace Acuative.InsideEdge.UnitTests.Application;

/// <summary>The legacy rules of the Internal Comments popup (ProductComments.cs and usp_i_product_comments).</summary>
public sealed class ProductCommentServiceTests
{
    private readonly FakeProductDb _db = new();
    private readonly ProductCommentService _service;
    private readonly ProductDto _product;

    public ProductCommentServiceTests()
    {
        _service = new ProductCommentService(new FakeUnitOfWork(), _db, _db, new FakeCurrentUser(42));
        _product = _db.Add("2200-37300-102", 268);
        _db.Comments.Add(new ProductCommentDto
        {
            CommentKey = "20170315104242653",
            CommentDt = new DateTime(2017, 3, 15, 10, 42, 42, 653),
            CommentTypeCd = "PROD-PCK",
            Comments = "PICK FROM BIN 4",
            RowVersion = FakeProductDb.Version,
        });
    }

    [Fact]
    public async Task A_comment_needs_a_memo_code_of_the_products_and_a_text()
    {
        var empty = await _service.AddAsync(_product.ProductKey, new AddProductCommentRequest { Comments = " <> " });
        Assert.Equal([ErrorMessages.ProductCommentMemoCodeRequired], empty.Error.ValidationErrors![nameof(AddProductCommentRequest.CommentTypeCd)]);
        Assert.Equal([ErrorMessages.ProductCommentRequired], empty.Error.ValidationErrors![nameof(AddProductCommentRequest.Comments)]);

        var other = await _service.AddAsync(_product.ProductKey, new AddProductCommentRequest { CommentTypeCd = "GENERAL", Comments = "x" });
        Assert.Equal([ErrorMessages.ProductCommentMemoCodeInvalid], other.Error.ValidationErrors![nameof(AddProductCommentRequest.CommentTypeCd)]);

        var tooLong = await _service.AddAsync(_product.ProductKey, new AddProductCommentRequest { CommentTypeCd = "PROD-STA", Comments = new string('A', 501) });
        Assert.Equal(["Use at most 500 characters."], tooLong.Error.ValidationErrors![nameof(AddProductCommentRequest.Comments)]);
        Assert.Empty(_db.CommentInserts);
    }

    [Fact]
    public async Task A_comment_is_saved_without_the_characters_the_legacy_save_removes()
    {
        var result = await _service.AddAsync(_product.ProductKey, new AddProductCommentRequest { CommentTypeCd = " prod-sta ", Comments = " It's 50% <ok> & \"done\" " });

        Assert.True(result.IsSuccess);
        Assert.Single(result.Value);
        Assert.Equal(("2200-37300-102", 268, "PROD-STA", "Its 50 ok  done", 42), Assert.Single(_db.CommentInserts));
        Assert.Equal("record.not_found", (await _service.AddAsync(9999, new AddProductCommentRequest { CommentTypeCd = "PROD-PCK", Comments = "x" })).Error.Code);
    }

    [Fact]
    public async Task A_comment_is_deleted_by_its_date_and_row_version()
    {
        Assert.Equal("record.row_version_required", (await _service.DeleteAsync(_product.ProductKey, "20170315104242653", null)).Error.Code);
        Assert.Equal("record.not_found", (await _service.DeleteAsync(_product.ProductKey, "2017-03-15", FakeProductDb.Version)).Error.Code);
        Assert.Equal("record.not_found", (await _service.DeleteAsync(_product.ProductKey, "20170315104242654", FakeProductDb.Version)).Error.Code);

        Assert.True((await _service.DeleteAsync(_product.ProductKey, "20170315104242653", FakeProductDb.Version)).IsSuccess);
        Assert.Equal(("2200-37300-102", 268, "2017-03-15 10:42:42.653"), Assert.Single(_db.CommentDeletes));

        _db.WriteException = new ConcurrencyConflictException("changed");
        Assert.Equal("record.concurrency_conflict", (await _service.DeleteAsync(_product.ProductKey, "20170315104242653", FakeProductDb.Version)).Error.Code);
    }

    [Fact]
    public void Comment_keys_and_texts_follow_the_legacy_formats()
    {
        Assert.Equal("2024-12-25 08:05:09.007", ProductCommentService.ToCommentDate("20241225080509007"));
        Assert.Null(ProductCommentService.ToCommentDate("20241325080509007"));
        Assert.Null(ProductCommentService.ToCommentDate("2024122508050900"));
        Assert.Null(ProductCommentService.CleanComment(" '%& "));
        Assert.Equal("NOTE", ProductCommentService.CleanComment(" NOTE "));
    }

    [Fact]
    public async Task The_comments_and_memo_codes_are_listed()
    {
        Assert.Single((await _service.GetAsync(_product.ProductKey)).Value);
        Assert.Equal("record.not_found", (await _service.GetAsync(9999)).Error.Code);
        Assert.Equal(["PROD-PCK", "PROD-STA"], (await _service.GetMemoCodesAsync()).Select(c => c.Code).ToArray());
    }
}
