using Acuative.InsideEdge.Application.Common.Exceptions;
using Acuative.InsideEdge.Application.Common.Resources;
using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Interfaces.Identity;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Shared;
using Acuative.InsideEdge.Application.Setup.Sites.Contracts;
using Acuative.InsideEdge.Application.Setup.Sites.Persistence;
using Acuative.InsideEdge.Domain.Common;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.Application.Setup.Sites.Services;

/// <summary>
/// The Site Comments popup of the Sites screen (legacy Site\Site_Comments.cs, SiteComponent.GetComments and
/// SaveSiteComment, usp_site_comments). A site has one comment of type SITE with up to 3000 characters. Save trims the
/// text and refuses an empty one (legacy message 1007 "Comments") and the characters &lt; and &gt; (the legacy box removes
/// them, RemoveSpecialChar CommentFields); usp_site_comments adds the comment when the site has none and otherwise
/// changes it when its curr_timestamp still matches (legacy message 1077 otherwise). Delete removes the comment. The
/// popup is read-only for a locked site (legacy GetFormMode is V).
/// </summary>
public sealed class SiteCommentService(
    IUnitOfWork unitOfWork,
    ISiteQueries queries,
    ISiteStore store,
    ICurrentUser currentUser) : ISiteCommentService
{
    public async Task<Result<SiteCommentDto>> GetAsync(int siteId, CancellationToken ct = default)
    {
        if (await queries.FindLockedIndAsync(siteId, ct) is null)
        {
            return GenericErrors.NotFound;
        }

        return await queries.FindCommentAsync(siteId, ct) ?? new SiteCommentDto { SiteId = siteId };
    }

    public async Task<Result<SiteCommentDto>> SaveAsync(int siteId, SaveSiteCommentRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (currentUser.EmployeeId is not { } userId)
        {
            return AuthErrors.NotAuthenticated;
        }

        if (await WritableSiteErrorAsync(siteId, ct) is { } siteError)
        {
            return siteError;
        }

        var errors = new FieldErrors();
        var comments = string.IsNullOrWhiteSpace(request.Comments) ? null : request.Comments.Trim();
        if (comments is null)
        {
            errors.Add(nameof(request.Comments), PhoneNumberRules.Required("Comments"));
        }
        else if (comments.Length > SiteText.CommentMaxLength)
        {
            errors.Add(nameof(request.Comments), PhoneNumberRules.TooLong(SiteText.CommentMaxLength));
        }
        else if (comments.AsSpan().IndexOfAny('<', '>') >= 0)
        {
            errors.Add(nameof(request.Comments), ErrorMessages.SiteAngleBrackets);
        }

        if (errors.ToError() is { } invalid)
        {
            return invalid;
        }

        try
        {
            await unitOfWork.ExecuteInTransactionAsync(token => store.SaveCommentAsync(siteId, comments!, request.RowVersion, userId, token), ct: ct);
        }
        catch (ConcurrencyConflictException)
        {
            return GenericErrors.ConcurrencyConflict;
        }

        return await GetAsync(siteId, ct);
    }

    public async Task<Result> DeleteAsync(int siteId, CancellationToken ct = default)
    {
        if (currentUser.EmployeeId is not { } userId)
        {
            return AuthErrors.NotAuthenticated;
        }

        if (await WritableSiteErrorAsync(siteId, ct) is { } siteError)
        {
            return siteError;
        }

        if (await queries.FindCommentAsync(siteId, ct) is null)
        {
            return GenericErrors.NotFound;
        }

        await unitOfWork.ExecuteInTransactionAsync(token => store.DeleteCommentAsync(siteId, userId, token), ct: ct);
        return Result.Success();
    }

    /// <summary>Not found for an unknown site; a conflict for a locked site (its Site Comments popup is read-only).</summary>
    private async Task<Error?> WritableSiteErrorAsync(int siteId, CancellationToken ct) =>
        await queries.FindLockedIndAsync(siteId, ct) switch
        {
            null => GenericErrors.NotFound,
            { } locked when string.Equals(locked.Trim(), ActiveFlag.Yes, StringComparison.OrdinalIgnoreCase) => Error.Conflict("site.locked", ErrorMessages.SiteCommentsLocked),
            _ => null,
        };
}
