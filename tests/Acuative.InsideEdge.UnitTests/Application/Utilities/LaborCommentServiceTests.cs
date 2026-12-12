using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Utilities.Contracts;
using Acuative.InsideEdge.Application.Utilities.Services;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.UnitTests.Application.Utilities;

/// <summary>
/// Legacy Utilities\UpdateLaborComments.cs and TicketComponent: Retrieve needs Client ID and Contract Cd (message 111);
/// the Service Type and Status combos default to ALL; Save replaces the Problem or Dispatch comment of the selected
/// tickets and lists the tickets whose comment changed since Retrieve.
/// </summary>
public sealed class LaborCommentServiceTests
{
    private const int UserId = 12419;
    private readonly FakeLaborCommentDb _db = new();

    private LaborCommentService Service(int? userId = UserId) => new(_db, _db, new FakeUnitOfWork(), new FakeCurrentUser(userId));

    private static IReadOnlyDictionary<string, string[]> Errors<T>(Result<T> result)
    {
        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
        return result.Error.ValidationErrors!;
    }

    [Fact]
    public void The_comment_types_are_the_legacy_Problem_and_Dispatch() =>
        Assert.Equal([new UtilityCodeOption("LAB-PROB", "Problem"), new UtilityCodeOption("LAB-DIS", "Dispatch")], LaborCommentService.CommentTypes);

    [Fact]
    public async Task Statuses_come_from_the_query() =>
        Assert.Equal(_db.Statuses, await Service().GetStatusesAsync());

    [Fact]
    public async Task Service_types_need_the_client_and_contract()
    {
        var errors = Errors(await Service().GetServiceTypesAsync(0, " "));

        Assert.Equal("Please Enter Client Id.", errors[LaborCommentService.ClientIdField][0]);
        Assert.Equal("Please Enter Contract Cd.", errors[LaborCommentService.ContractCodeField][0]);
        Assert.Null(_db.LastServiceTypeSearch);
    }

    [Fact]
    public async Task Service_types_of_the_trimmed_contract_are_listed()
    {
        var result = await Service().GetServiceTypesAsync(15, " ABC ");

        Assert.True(result.IsSuccess);
        Assert.Equal((15, "ABC"), _db.LastServiceTypeSearch);
        Assert.Single(result.Value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    [InlineData(-4)]
    public async Task Retrieve_needs_a_client_id(int? clientId)
    {
        var errors = Errors(await Service().GetTicketsAsync(new LaborCommentSearch(clientId, "ABC", null, null, "LAB-PROB")));

        Assert.Equal(["Please Enter Client Id."], errors[LaborCommentService.ClientIdField]);
        Assert.False(errors.ContainsKey(LaborCommentService.ContractCodeField));
    }

    [Fact]
    public async Task Retrieve_needs_a_contract_and_a_known_comment_type()
    {
        var errors = Errors(await Service().GetTicketsAsync(new LaborCommentSearch(15, null, null, null, "LAB-X")));

        Assert.Equal(["Please Enter Contract Cd."], errors[LaborCommentService.ContractCodeField]);
        Assert.Equal(["Select a valid Comment Type."], errors[LaborCommentService.CommentTypeField]);
        Assert.Null(_db.LastTicketSearch);
    }

    [Fact]
    public async Task Retrieve_passes_ALL_for_blank_service_type_and_status()
    {
        var result = await Service().GetTicketsAsync(new LaborCommentSearch(15, " ABC ", null, " ", "lab-dis"));

        Assert.True(result.IsSuccess);
        Assert.Equal((15, "ABC", "ALL", "ALL", "LAB-DIS"), _db.LastTicketSearch);
    }

    [Fact]
    public async Task Retrieve_passes_the_chosen_service_type_and_status()
    {
        await Service().GetTicketsAsync(new LaborCommentSearch(15, "ABC", " INS ", "O", "LAB-PROB"));

        Assert.Equal((15, "ABC", "INS", "O", "LAB-PROB"), _db.LastTicketSearch);
    }

    [Fact]
    public async Task Save_needs_a_signed_in_user()
    {
        var result = await Service(null).UpdateAsync(new UpdateLaborCommentsRequest("LAB-PROB", "x", [new(1, null)]));

        Assert.Equal(AuthErrors.NotAuthenticated, result.Error);
        Assert.Empty(_db.Updated);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Save_needs_a_comment(string? comment)
    {
        var errors = Errors(await Service().UpdateAsync(new UpdateLaborCommentsRequest("LAB-PROB", comment, [new(1, null)])));

        Assert.Equal(["Please Enter Problem Comments."], errors[LaborCommentService.CommentField]);
    }

    [Fact]
    public async Task Save_refuses_a_comment_longer_than_the_legacy_3000_characters()
    {
        var errors = Errors(await Service().UpdateAsync(new UpdateLaborCommentsRequest("LAB-PROB", new string('x', 3001), [new(1, null)])));

        Assert.Equal(["Comment cannot be longer than 3000 characters."], errors[LaborCommentService.CommentField]);
        Assert.Empty(_db.Updated);
    }

    [Fact]
    public async Task Save_accepts_exactly_3000_characters()
    {
        var result = await Service().UpdateAsync(new UpdateLaborCommentsRequest("LAB-PROB", new string('x', 3000), [new(1, null)]));

        Assert.True(result.IsSuccess);
        Assert.Equal(3000, Assert.Single(_db.Updated).Comment.Length);
    }

    [Fact]
    public async Task Save_needs_tickets_and_a_known_comment_type()
    {
        var errors = Errors(await Service().UpdateAsync(new UpdateLaborCommentsRequest("NOPE", "x", [new(0, null), null!])));

        Assert.Equal(["Please Select Ticket(s) to Update Problem Comment."], errors[LaborCommentService.TicketsField]);
        Assert.Equal(["Select a valid Comment Type."], errors[LaborCommentService.CommentTypeField]);
    }

    [Fact]
    public async Task Save_updates_each_ticket_once_with_its_row_version_and_the_user()
    {
        byte[] version = [0, 0, 0, 0, 0, 0, 1, 2];

        var result = await Service().UpdateAsync(new UpdateLaborCommentsRequest(
            "lab-dis", "Replaced text", [new(7, version), new(8, null), new(7, null), new(-1, null)]));

        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.Value.Updated);
        Assert.Empty(result.Value.FailedTickets);
        Assert.Equal(
            [(7, (byte[]?)version, "LAB-DIS", "Replaced text", UserId), (8, null, "LAB-DIS", "Replaced text", UserId)],
            _db.Updated);
    }

    [Fact]
    public async Task Save_reports_the_tickets_whose_comment_changed_since_Retrieve()
    {
        _db.Stale.Add(8);

        var result = await Service().UpdateAsync(new UpdateLaborCommentsRequest("LAB-PROB", "x", [new(7, null), new(8, [1]), new(9, null)]));

        Assert.Equal(2, result.Value.Updated);
        Assert.Equal([8], result.Value.FailedTickets);
        Assert.Equal([7, 9], _db.Updated.Select(u => u.Ticket));
    }
}
