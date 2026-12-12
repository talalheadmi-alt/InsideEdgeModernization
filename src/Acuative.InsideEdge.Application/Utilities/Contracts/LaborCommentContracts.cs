namespace Acuative.InsideEdge.Application.Utilities.Contracts;

/// <summary>The Retrieve filters. A null service type or status means ---ALL---.</summary>
public sealed record LaborCommentSearch(int? ClientId, string? ContractCode, string? ServiceTypeCode, string? StatusCode, string? CommentTypeCode);

/// <summary>A labor ticket of the grid with the current comment of the chosen comment type (null when there is none).</summary>
public sealed record LaborCommentTicketDto(
    int TicketNumber,
    int OrderNumber,
    string? ServiceTypeCode,
    string? ServiceTypeDescription,
    string? StatusCode,
    string? StatusDescription,
    string? LaborTypeCode,
    string? Comments,
    byte[]? RowVersion,
    string? SiteName,
    string? SiteAddress,
    string? SiteCity,
    string? SiteState,
    string? SiteZip);

/// <summary>A selected ticket and the row version of its comment as read (null when it had no comment).</summary>
public sealed record LaborCommentTicketKey(int TicketNumber, byte[]? RowVersion);

public sealed record UpdateLaborCommentsRequest(string? CommentTypeCode, string? Comment, IReadOnlyList<LaborCommentTicketKey>? Tickets);

/// <summary>The tickets the procedure did not update because their comment changed since Retrieve.</summary>
public sealed record UpdateLaborCommentsResult(int Updated, IReadOnlyList<int> FailedTickets);
