using Acuative.InsideEdge.Application;
using Acuative.InsideEdge.Application.Setup.Sites.Contracts;
using Acuative.InsideEdge.Application.Setup.Sites.Services;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.UnitTests.Application;

/// <summary>The rules of the Site Comments popup (legacy Site_Comments.cs, usp_site_comments).</summary>
public sealed class SiteCommentServiceTests
{
    private const int OpenSite = 20;
    private const int LockedSite = 21;
    private static readonly byte[] Version = [0, 0, 0, 0, 0, 0, 7, 211];
    private readonly FakeSiteDb _db = new();
    private readonly SiteCommentService _service;

    public SiteCommentServiceTests()
    {
        DependencyInjection.ConfigureValidation();
        _service = new SiteCommentService(new StubUnitOfWork<object>(new StubRepository<object>()), _db, _db, new FakeCurrentUser(42));
    }

    private void AddComment(int siteId, string text) =>
        _db.Comments[siteId] = new SiteCommentDto { SiteId = siteId, Comments = text, LastUpdateUserId = 7, RowVersion = Version };

    private static string[] Errors<T>(Result<T> result, string field)
    {
        Assert.True(result.IsFailure, "Expected a validation failure.");
        Assert.Equal("validation.failed", result.Error.Code);
        return result.Error.ValidationErrors!.GetValueOrDefault(field) ?? [];
    }

    [Fact]
    public async Task A_site_without_a_comment_reads_an_empty_comment_and_an_unknown_site_is_not_found()
    {
        var empty = await _service.GetAsync(OpenSite);
        AddComment(LockedSite, "Gate code 1234");
        var stored = await _service.GetAsync(LockedSite);

        Assert.Equal(OpenSite, empty.Value.SiteId);
        Assert.Null(empty.Value.Comments);
        Assert.Null(empty.Value.RowVersion);
        Assert.Equal("Gate code 1234", stored.Value.Comments);
        Assert.Equal("record.not_found", (await _service.GetAsync(404)).Error.Code);
    }

    [Fact]
    public async Task The_first_comment_is_added_trimmed_and_keeps_its_case()
    {
        var result = await _service.SaveAsync(OpenSite, new SaveSiteCommentRequest { Comments = "  Call the manager\r\nbefore 9 AM.  " });

        Assert.True(result.IsSuccess);
        Assert.Equal((OpenSite, "Call the manager\r\nbefore 9 AM.", (byte[]?)null, 42), _db.SavedComment);
        Assert.Equal("Call the manager\r\nbefore 9 AM.", result.Value.Comments);
        Assert.Equal(FakeSiteDb.SavedCommentVersion, result.Value.RowVersion);
    }

    [Fact]
    public async Task The_text_is_required_without_angle_brackets_and_at_most_3000_characters()
    {
        Assert.Equal(["Comments is required."], Errors(await _service.SaveAsync(OpenSite, new SaveSiteCommentRequest { Comments = "   " }), "Comments"));
        Assert.Equal(["Do not use the characters < or >."], Errors(await _service.SaveAsync(OpenSite, new SaveSiteCommentRequest { Comments = "a <b>" }), "Comments"));
        Assert.Equal(["Use at most 3000 characters."], Errors(await _service.SaveAsync(OpenSite, new SaveSiteCommentRequest { Comments = new string('x', 3001) }), "Comments"));
        Assert.True((await _service.SaveAsync(OpenSite, new SaveSiteCommentRequest { Comments = new string('x', 3000) })).IsSuccess);
    }

    [Fact]
    public async Task A_change_needs_the_row_version_it_read()
    {
        AddComment(OpenSite, "Old text");

        var stale = await _service.SaveAsync(OpenSite, new SaveSiteCommentRequest { Comments = "New text", RowVersion = [1, 2, 3, 4, 5, 6, 7, 8] });
        var missing = await _service.SaveAsync(OpenSite, new SaveSiteCommentRequest { Comments = "New text" });
        var saved = await _service.SaveAsync(OpenSite, new SaveSiteCommentRequest { Comments = "New text", RowVersion = Version });

        Assert.Equal("record.concurrency_conflict", stale.Error.Code);
        Assert.Equal("record.concurrency_conflict", missing.Error.Code);
        Assert.True(saved.IsSuccess);
        Assert.Equal("New text", _db.Comments[OpenSite].Comments);
    }

    [Fact]
    public async Task Delete_removes_the_comment_and_needs_one()
    {
        Assert.Equal("record.not_found", (await _service.DeleteAsync(OpenSite)).Error.Code);

        AddComment(OpenSite, "Old text");
        Assert.True((await _service.DeleteAsync(OpenSite)).IsSuccess);

        Assert.Equal((OpenSite, 42), _db.DeletedComment);
        Assert.False(_db.Comments.ContainsKey(OpenSite));
        Assert.Equal("record.not_found", (await _service.DeleteAsync(404)).Error.Code);
    }

    [Fact]
    public async Task The_comment_of_a_locked_site_is_read_only()
    {
        AddComment(LockedSite, "Old text");

        var save = await _service.SaveAsync(LockedSite, new SaveSiteCommentRequest { Comments = "New text", RowVersion = Version });
        var delete = await _service.DeleteAsync(LockedSite);

        Assert.All(new[] { save.Error, delete.Error }, error =>
        {
            Assert.Equal("site.locked", error.Code);
            Assert.Equal(ErrorType.Conflict, error.Type);
            Assert.Equal("This site is locked. Unlock it before changing its comments.", error.Message);
        });
        Assert.Null(_db.SavedComment);
        Assert.Null(_db.DeletedComment);
        Assert.True((await _service.GetAsync(LockedSite)).IsSuccess);
    }
}
