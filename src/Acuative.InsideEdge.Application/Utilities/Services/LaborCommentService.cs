using System.Globalization;
using Acuative.InsideEdge.Application.Common.Resources;
using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Interfaces.Identity;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Utilities.Contracts;
using Acuative.InsideEdge.Application.Utilities.Persistence;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.Application.Utilities.Services;

/// <summary>
/// Mass Update Labor Comments (legacy Utilities\UpdateLaborComments.cs, TicketComponent.UpdateTktComment). Retrieve needs
/// Client ID and Contract Cd (message 111). Save replaces the chosen comment type's text on the selected tickets through
/// usp_UpdateOrderLaborComment in one transaction; a ticket whose comment changed since Retrieve (curr_timestamp) is not
/// updated and is reported back, like the legacy "failed to update ... due to concurrency error" list.
/// </summary>
public sealed class LaborCommentService(ILaborCommentQueries queries, ILaborCommentStore store, IUnitOfWork unitOfWork, ICurrentUser currentUser) : ILaborCommentService
{
    /// <summary>The legacy "ALL" value of the Service Type and Status combos.</summary>
    public const string All = "ALL";

    /// <summary>The legacy Comment Type combo: Problem and Dispatch.</summary>
    public static readonly IReadOnlyList<UtilityCodeOption> CommentTypes = [new("LAB-PROB", "Problem"), new("LAB-DIS", "Dispatch")];

    /// <summary>usp_UpdateOrderLaborComment @comment varchar(3000), the legacy text box MaxLength.</summary>
    public const int CommentMaxLength = 3000;

    public const string ClientIdField = "clientId";
    public const string ContractCodeField = "contractCode";
    public const string CommentField = "comment";
    public const string CommentTypeField = "commentTypeCode";
    public const string TicketsField = "tickets";

    public Task<IReadOnlyList<UtilityCodeOption>> GetStatusesAsync(CancellationToken ct = default) => queries.GetStatusesAsync(ct);

    public async Task<Result<IReadOnlyList<UtilityCodeOption>>> GetServiceTypesAsync(int? clientId, string? contractCode, CancellationToken ct = default)
    {
        if (CheckClient(clientId, contractCode) is { } invalid)
        {
            return invalid;
        }

        return Result<IReadOnlyList<UtilityCodeOption>>.Success(await queries.GetServiceTypesAsync(clientId!.Value, contractCode!.Trim(), ct));
    }

    public async Task<Result<IReadOnlyList<LaborCommentTicketDto>>> GetTicketsAsync(LaborCommentSearch search, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(search);
        var errors = ClientErrors(search.ClientId, search.ContractCode);
        var commentType = CommentTypeOf(search.CommentTypeCode, errors);
        if (errors.ToError() is { } invalid)
        {
            return invalid;
        }

        return Result<IReadOnlyList<LaborCommentTicketDto>>.Success(await queries.GetTicketsAsync(
            search.ClientId!.Value,
            search.ContractCode!.Trim(),
            OrAll(search.ServiceTypeCode),
            OrAll(search.StatusCode),
            commentType!,
            ct));
    }

    public async Task<Result<UpdateLaborCommentsResult>> UpdateAsync(UpdateLaborCommentsRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (currentUser.EmployeeId is not { } userId)
        {
            return AuthErrors.NotAuthenticated;
        }

        var errors = new FieldErrors();
        var commentType = CommentTypeOf(request.CommentTypeCode, errors);
        var comment = request.Comment ?? string.Empty;
        if (string.IsNullOrWhiteSpace(comment))
        {
            errors.Add(CommentField, Format(ErrorMessages.UtilityEnterValue, "Problem Comments"));
        }
        else if (comment.Length > CommentMaxLength)
        {
            errors.Add(CommentField, Format(ErrorMessages.UtilityLaborCommentsTooLong, CommentMaxLength));
        }

        var tickets = (request.Tickets ?? []).Where(t => t is not null && t.TicketNumber > 0).DistinctBy(t => t.TicketNumber).ToList();
        if (tickets.Count == 0)
        {
            errors.Add(TicketsField, Format(ErrorMessages.UtilitySelectValue, "Ticket(s) to Update Problem Comment"));
        }

        if (errors.ToError() is { } invalid)
        {
            return invalid;
        }

        var failed = new List<int>();
        await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            failed.Clear();
            foreach (var ticket in tickets)
            {
                if (!await store.UpdateCommentAsync(ticket.TicketNumber, ticket.RowVersion, commentType!, comment, userId, token))
                {
                    failed.Add(ticket.TicketNumber);
                }
            }
        }, ct: ct);

        return new UpdateLaborCommentsResult(tickets.Count - failed.Count, failed);
    }

    private static Error? CheckClient(int? clientId, string? contractCode) => ClientErrors(clientId, contractCode).ToError();

    private static FieldErrors ClientErrors(int? clientId, string? contractCode)
    {
        var errors = new FieldErrors();
        if (clientId is null or <= 0)
        {
            errors.Add(ClientIdField, Format(ErrorMessages.UtilityEnterValue, "Client Id"));
        }

        if (string.IsNullOrWhiteSpace(contractCode))
        {
            errors.Add(ContractCodeField, Format(ErrorMessages.UtilityEnterValue, "Contract Cd"));
        }

        return errors;
    }

    private static string? CommentTypeOf(string? code, FieldErrors errors)
    {
        var match = CommentTypes.FirstOrDefault(t => string.Equals(t.Code, code?.Trim(), StringComparison.OrdinalIgnoreCase));
        if (match is null)
        {
            errors.Add(CommentTypeField, ErrorMessages.UtilityLaborCommentTypeInvalid);
        }

        return match?.Code;
    }

    private static string OrAll(string? code) => string.IsNullOrWhiteSpace(code) ? All : code.Trim();

    private static string Format(string text, object value) => string.Format(CultureInfo.CurrentCulture, text, value);
}
