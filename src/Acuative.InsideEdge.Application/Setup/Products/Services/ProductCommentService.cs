using System.Globalization;
using Acuative.InsideEdge.Application.Common.Exceptions;
using Acuative.InsideEdge.Application.Common.Resources;
using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Interfaces.Identity;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Products.Contracts;
using Acuative.InsideEdge.Application.Setup.Products.Persistence;
using Acuative.InsideEdge.Application.Setup.Shared;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.Application.Setup.Products.Services;

/// <summary>
/// The Internal Comments popup (legacy Product\ProductComments.cs and usp_i_product_comments). A comment has a memo code
/// (PROD-PCK or PROD-STA, legacy 2032) and a text (legacy 17) of at most 500 characters; the legacy save removes the
/// characters ' " % &amp; &lt; &gt; from it. The comment date is the server time of the insert. A comment is identified by
/// its comment date; a delete matches the comment's curr_timestamp.
/// </summary>
public sealed class ProductCommentService(
    IUnitOfWork unitOfWork,
    IProductQueries queries,
    IProductStore store,
    ICurrentUser currentUser) : IProductCommentService
{
    /// <summary>A comment key is comment_dt as yyyyMMddHHmmssfff (17 digits).</summary>
    public const int CommentKeyLength = 17;

    public async Task<Result<IReadOnlyList<ProductCommentDto>>> GetAsync(int productKey, CancellationToken ct = default)
    {
        var product = await queries.FindAsync(productKey, ct);
        if (product is null)
        {
            return GenericErrors.NotFound;
        }

        return Result<IReadOnlyList<ProductCommentDto>>.Success(await queries.GetCommentsAsync(product.ProductId, product.ManufId, ct));
    }

    public Task<IReadOnlyList<ProductCodeOption>> GetMemoCodesAsync(CancellationToken ct = default) => queries.GetMemoCodesAsync(ct);

    public async Task<Result<IReadOnlyList<ProductCommentDto>>> AddAsync(int productKey, AddProductCommentRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var errors = new FieldErrors();
        var memoCode = ProductService.Upper(request.CommentTypeCd);
        if (memoCode is null)
        {
            errors.Add(nameof(AddProductCommentRequest.CommentTypeCd), ErrorMessages.ProductCommentMemoCodeRequired);
        }
        else if (!ProductText.MemoCodes.Contains(memoCode, StringComparer.Ordinal))
        {
            errors.Add(nameof(AddProductCommentRequest.CommentTypeCd), ErrorMessages.ProductCommentMemoCodeInvalid);
        }

        var comments = CleanComment(request.Comments);
        if (comments is null)
        {
            errors.Add(nameof(AddProductCommentRequest.Comments), ErrorMessages.ProductCommentRequired);
        }
        else if (comments.Length > ProductText.InternalCommentMaxLength)
        {
            errors.Add(nameof(AddProductCommentRequest.Comments), PhoneNumberRules.TooLong(ProductText.InternalCommentMaxLength));
        }

        if (errors.ToError() is { } invalid)
        {
            return invalid;
        }

        if (currentUser.EmployeeId is not { } userId)
        {
            return AuthErrors.NotAuthenticated;
        }

        var product = await queries.FindAsync(productKey, ct);
        if (product is null)
        {
            return GenericErrors.NotFound;
        }

        try
        {
            await unitOfWork.ExecuteInTransactionAsync(
                token => store.InsertCommentAsync(product.ProductId, product.ManufId, memoCode!, comments!, userId, token), ct: ct);
        }
        catch (DuplicateKeyException)
        {
            return GenericErrors.Duplicate;
        }
        catch (ReferenceConstraintException)
        {
            return GenericErrors.InvalidReference;
        }

        return Result<IReadOnlyList<ProductCommentDto>>.Success(await queries.GetCommentsAsync(product.ProductId, product.ManufId, ct));
    }

    public async Task<Result> DeleteAsync(int productKey, string commentKey, byte[]? rowVersion, CancellationToken ct = default)
    {
        if (rowVersion is not { Length: > 0 })
        {
            return GenericErrors.RowVersionRequired;
        }

        if (ToCommentDate(commentKey) is not { } commentDate)
        {
            return GenericErrors.NotFound;
        }

        var product = await queries.FindAsync(productKey, ct);
        if (product is null)
        {
            return GenericErrors.NotFound;
        }

        if (!(await queries.GetCommentsAsync(product.ProductId, product.ManufId, ct)).Any(c => c.CommentKey == commentKey))
        {
            return GenericErrors.NotFound;
        }

        try
        {
            await unitOfWork.ExecuteInTransactionAsync(
                token => store.DeleteCommentAsync(product.ProductId, product.ManufId, commentDate, rowVersion, token), ct: ct);
        }
        catch (ConcurrencyConflictException)
        {
            return GenericErrors.ConcurrencyConflict;
        }

        return Result.Success();
    }

    /// <summary>The legacy save: CommonUtility.RemoveSpecialChar, then trimmed; empty text is null.</summary>
    public static string? CleanComment(string? text)
    {
        if (text is null)
        {
            return null;
        }

        var kept = new string(text.Where(c => !ProductText.InternalCommentRemovedCharacters.Contains(c, StringComparison.Ordinal)).ToArray());
        return ProductService.Clean(kept);
    }

    /// <summary>"20170315104242653" as the comment date "2017-03-15 10:42:42.653" (SQL style 121), or null when it is not a date.</summary>
    public static string? ToCommentDate(string? commentKey)
    {
        if (commentKey is not { Length: CommentKeyLength } || !commentKey.All(char.IsAsciiDigit)
            || !DateTime.TryParseExact(commentKey, "yyyyMMddHHmmssfff", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
        {
            return null;
        }

        return date.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture);
    }
}
