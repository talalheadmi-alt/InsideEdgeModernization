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
/// The Components popup (legacy Product\BundledProduct.cs, BundledProductComponent and usp_i_u_bundled_product).
/// Only a bundled product has component parts. btnSav_Click checks every line in order: a Product ID (legacy 2040),
/// a quantity (2041) greater than 0 (2024) of at most six digits, a manufacturer (20519), not the bundle itself
/// (20515), no product twice (11), and an active product for a new or changed line (2026). The comments box edits the
/// product's comments (written only when they changed, matching the product's curr_timestamp). The save writes, in one
/// transaction like the legacy batch, the comments, then the removed lines, the changed lines and the new lines; each
/// stored line matches its curr_timestamp.
/// </summary>
public sealed class ProductComponentService(
    IUnitOfWork unitOfWork,
    IProductQueries queries,
    IProductStore store,
    ICurrentUser currentUser) : IProductComponentService
{
    public async Task<Result<ProductComponentsDto>> GetAsync(int productKey, CancellationToken ct = default)
    {
        var product = await queries.FindAsync(productKey, ct);
        return product is null ? GenericErrors.NotFound : await LoadAsync(product, ct);
    }

    public async Task<Result<IReadOnlyList<ProductPartCandidate>>> FindPartsAsync(string? productId, CancellationToken ct = default)
    {
        var text = ProductService.Upper(productId);
        if (text is null || text.Length < ProductText.PartSearchMinLength)
        {
            return ObjectValidator.Field("ProductId", ErrorMessages.ProductSearchIdTooShort);
        }

        if (text.Length > ProductText.ProductIdMaxLength)
        {
            return ObjectValidator.Field("ProductId", PhoneNumberRules.TooLong(ProductText.ProductIdMaxLength));
        }

        return Result<IReadOnlyList<ProductPartCandidate>>.Success(
            await queries.FindPartCandidatesAsync(ProductService.LikePattern(text, contains: false), ProductText.PartSearchLimit, ct));
    }

    public async Task<Result<ProductComponentsDto>> SaveAsync(int productKey, SaveProductComponentsRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (currentUser.EmployeeId is not { } userId)
        {
            return AuthErrors.NotAuthenticated;
        }

        var product = await queries.FindAsync(productKey, ct);
        if (product is null)
        {
            return GenericErrors.NotFound;
        }

        if (product.BundledProdInd != ProductText.Yes)
        {
            return ObjectValidator.Field(nameof(SaveProductComponentsRequest.Parts), ErrorMessages.ProductNotBundled);
        }

        var stored = await queries.GetComponentsAsync(product.ProductId, product.ManufId, ct);
        var (plan, invalid) = await PlanAsync(product, stored, request, ct);
        if (invalid is not null)
        {
            return invalid;
        }

        if (plan!.CommentsChanged || plan.Deletes.Count + plan.Updates.Count + plan.Inserts.Count > 0)
        {
            try
            {
                await unitOfWork.ExecuteInTransactionAsync(token => store.SaveComponentsAsync(product.ProductId, product.ManufId, plan, userId, token), ct: ct);
            }
            catch (ConcurrencyConflictException)
            {
                return GenericErrors.ConcurrencyConflict;
            }
            catch (DuplicateKeyException)
            {
                return GenericErrors.Duplicate;
            }
            catch (ReferenceConstraintException)
            {
                return GenericErrors.InvalidReference;
            }
        }

        var reloaded = await queries.FindAsync(productKey, ct);
        return reloaded is null ? GenericErrors.NotFound : await LoadAsync(reloaded, ct);
    }

    /// <summary>The writes of a save, or the field errors of its lines (all under "parts", each message with its line number).</summary>
    public async Task<(ProductComponentPlan? Plan, Error? Invalid)> PlanAsync(
        ProductDto product, IReadOnlyList<ProductComponentDto> stored, SaveProductComponentsRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(product);
        ArgumentNullException.ThrowIfNull(stored);
        ArgumentNullException.ThrowIfNull(request);

        var errors = new FieldErrors();
        const string parts = nameof(SaveProductComponentsRequest.Parts);
        var lines = request.Parts ?? [];
        var seen = new HashSet<(string, int)>();
        var updates = new List<ProductComponentChange>();
        var inserts = new List<ProductComponentChange>();
        var stale = false;
        for (var i = 0; i < lines.Count; i++)
        {
            var number = i + 1;
            var line = lines[i];
            var productId = ProductService.Upper(line.ProductId);
            if (productId is null)
            {
                errors.Add(parts, Line(ErrorMessages.ProductComponentProductRequired, number));
                continue;
            }

            if (line.Qty is not { } qty)
            {
                errors.Add(parts, Line(ErrorMessages.ProductComponentQuantityRequired, number));
                continue;
            }

            if (qty <= 0)
            {
                errors.Add(parts, Line(ErrorMessages.ProductComponentQuantityPositive, number));
                continue;
            }

            if (qty > ProductText.QuantityMax)
            {
                errors.Add(parts, Line(ErrorMessages.ProductComponentQuantityTooLarge, number));
                continue;
            }

            if (line.ManufId is not { } manufId || manufId <= 0)
            {
                errors.Add(parts, Line(ErrorMessages.ProductComponentManufacturerRequired, number));
                continue;
            }

            if (Same(productId, product.ProductId) && manufId == product.ManufId)
            {
                errors.Add(parts, Line(ErrorMessages.ProductComponentIsBundle, number));
                continue;
            }

            if (!seen.Add((productId, manufId)))
            {
                errors.Add(parts, Line(ErrorMessages.ProductComponentDuplicate, number));
                continue;
            }

            var originalId = ProductService.Upper(line.OriginalProductId);
            ProductComponentDto? original = null;
            if (originalId is not null || line.OriginalManufId is not null)
            {
                original = stored.FirstOrDefault(s => Same(s.ProductId, originalId) && s.ManufId == line.OriginalManufId);
                if (original is null || line.RowVersion is not { Length: > 0 })
                {
                    stale = true;
                    continue;
                }
            }

            var changedPart = original is null || !Same(original.ProductId, productId) || original.ManufId != manufId;
            if (changedPart && await queries.FindActivePartAsync(productId, manufId, ct) is null)
            {
                errors.Add(parts, Line(ErrorMessages.ProductComponentNotActive, number));
                continue;
            }

            if (original is null)
            {
                inserts.Add(new ProductComponentChange(productId, manufId, qty, null, null, null));
            }
            else if (changedPart || original.Qty != qty)
            {
                updates.Add(new ProductComponentChange(productId, manufId, qty, original.ProductId, original.ManufId, line.RowVersion));
            }
        }

        var deletes = new List<ProductComponentRemoval>();
        foreach (var removed in request.Removed ?? [])
        {
            var productId = ProductService.Upper(removed.ProductId);
            var match = stored.FirstOrDefault(s => Same(s.ProductId, productId) && s.ManufId == removed.ManufId);
            if (match is null || removed.RowVersion is not { Length: > 0 })
            {
                stale = true;
                continue;
            }

            deletes.Add(new ProductComponentRemoval(match.ProductId, match.ManufId, removed.RowVersion));
        }

        var commentsChanged = false;
        string? comments = null;
        if (request.Comments is not null)
        {
            comments = ProductService.Clean(request.Comments);
            if (comments is { Length: > ProductText.CommentsMaxLength })
            {
                errors.Add(nameof(SaveProductComponentsRequest.Comments), PhoneNumberRules.TooLong(ProductText.CommentsMaxLength));
            }
            else if (comments is not null && comments.IndexOfAny(ProductText.AngleBrackets.ToCharArray()) >= 0)
            {
                errors.Add(nameof(SaveProductComponentsRequest.Comments), ErrorMessages.AngleBracketsNotAllowed);
            }

            commentsChanged = !string.Equals(comments, ProductService.Clean(product.Comments), StringComparison.Ordinal);
            if (commentsChanged && request.RowVersion is not { Length: > 0 })
            {
                errors.Add(nameof(SaveProductComponentsRequest.RowVersion), ErrorMessages.RecordRowVersionRequired);
            }
        }

        if (errors.ToError() is { } invalid)
        {
            return (null, invalid);
        }

        if (stale)
        {
            return (null, GenericErrors.ConcurrencyConflict);
        }

        return (new ProductComponentPlan(commentsChanged, comments, request.RowVersion, deletes, updates, inserts), null);
    }

    private async Task<ProductComponentsDto> LoadAsync(ProductDto product, CancellationToken ct) =>
        new(
            product,
            await queries.GetComponentsAsync(product.ProductId, product.ManufId, ct),
            await queries.HasAssemblyTransfersAsync(product.ProductId, product.ManufId, ct));

    private static string Line(string message, int number) => string.Format(CultureInfo.CurrentCulture, message, number);

    private static bool Same(string? left, string? right) =>
        string.Equals(left?.Trim(), right?.Trim(), StringComparison.OrdinalIgnoreCase);
}
