using Acuative.InsideEdge.Application.Common.Resources;
using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Interfaces.Identity;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Labor.Contracts;
using Acuative.InsideEdge.Application.Setup.Labor.Persistence;
using Acuative.InsideEdge.Domain.Common;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.Domain.Setup.Labor;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.SharedKernel.Results;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Labor.Services;

/// <summary>
/// Labor codes (legacy Labor\LaborCodesandRates.cs, LaborComponent and usp_labor_Insert). No delete: a code is
/// deactivated with ActiveInd. Requests are normalised like the legacy screen (upper-case text boxes, trimmed values,
/// blank List Price, ETC and Number of Trips saved as 0, blank comments as null, Active checked and Common Labor Code and
/// Restricted Indicator unchecked on a new record), then the field validators run, then the save checks: a new code is
/// not used yet (legacy message 301) and the labor type, labor class and tax code are active dropdown values. A stored
/// value that is no longer active is kept while it is not changed, as the legacy dropdowns keep the stored text.
/// </summary>
public sealed class LaborCodeService(
    IUnitOfWork unitOfWork,
    IReadRepository<LaborCode> reader,
    IValidator<CreateLaborCodeRequest> createValidator,
    IValidator<UpdateLaborCodeRequest> updateValidator,
    ILaborCodeQueries queries,
    IPermissionService permissions,
    ICurrentUser currentUser)
    : GenericService<LaborCode, LaborCodeDto, CreateLaborCodeRequest, UpdateLaborCodeRequest>(unitOfWork, reader, createValidator, updateValidator), ILaborCodeService
{
    public override Task<Result<LaborCodeDto>> GetAsync(object[] key, CancellationToken ct = default) =>
        base.GetAsync(NormalizeKey(key), ct);

    public override async Task<Result<LaborCodeDto>> CreateAsync(CreateLaborCodeRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        request.LaborCd = Upper(request.LaborCd);
        Normalize(request, isCreate: true);
        return await base.CreateAsync(request, ct);
    }

    public override async Task<Result<LaborCodeDto>> UpdateAsync(object[] key, UpdateLaborCodeRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        Normalize(request, isCreate: false);
        return await base.UpdateAsync(NormalizeKey(key), request, ct);
    }

    public async Task<Result<PagedResult<LaborCodeListItem>>> SearchAsync(LaborCodeSearch search, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(search);

        var mode = Clean(search.SearchBy)?.ToLowerInvariant() ?? LaborCodeText.SearchByCode;
        if (!LaborCodeText.SearchModes.Contains(mode))
        {
            return Error.Validation("query.invalid_search_mode", $"'{search.SearchBy}' is not a search mode. Use code, description or class.");
        }

        var text = Clean(search.Text);
        if (text is { Length: > LaborCodeText.SearchMaxLength })
        {
            return Error.Validation("query.invalid_search", $"The search text can have at most {LaborCodeText.SearchMaxLength} characters.");
        }

        if (search.Page < 1 || search.PageSize is < 1 or > PageRequest.MaxPageSize)
        {
            return Error.Validation("query.invalid_page", $"Use a page of 1 or more and a page size from 1 to {PageRequest.MaxPageSize}.");
        }

        string? sortBy = null;
        if (Clean(search.SortBy) is { } requested)
        {
            sortBy = LaborCodeText.SortFields.FirstOrDefault(field => string.Equals(field, requested, StringComparison.OrdinalIgnoreCase));
            if (sortBy is null)
            {
                return Error.Validation("query.invalid_sort", $"The list cannot be sorted by '{requested}'.");
            }
        }

        var normalized = search with
        {
            SearchBy = mode,
            Text = mode == LaborCodeText.SearchByClass ? null : text,
            LaborClassCd = mode == LaborCodeText.SearchByClass ? Upper(search.LaborClassCd) : null,
            SortBy = sortBy,
            Descending = sortBy is not null && search.Descending,
        };

        return await queries.SearchAsync(normalized, ct);
    }

    public Task<IReadOnlyList<LaborCodeOption>> GetLaborTypesAsync(CancellationToken ct = default) => queries.GetActiveLaborTypesAsync(ct);

    public Task<IReadOnlyList<LaborCodeOption>> GetLaborClassesAsync(CancellationToken ct = default) => queries.GetActiveLaborClassesAsync(ct);

    public Task<IReadOnlyList<LaborTaxCodeOption>> GetTaxCodesAsync(CancellationToken ct = default) => queries.GetActiveTaxCodesAsync(ct);

    public async Task<LaborCodeScreenOptions> GetOptionsAsync(CancellationToken ct = default)
    {
        if (currentUser.EmployeeId is not { } employeeId)
        {
            return new LaborCodeScreenOptions(nameof(PermissionLevel.None));
        }

        var level = await permissions.GetOperationLevelAsync(employeeId, LegacyMenus.LaborRatesMenu, LegacyMenus.LaborRatesOperation, ct);
        return new LaborCodeScreenOptions(level.ToString());
    }

    protected override async Task<Error?> ValidateCreateAsync(CreateLaborCodeRequest request, CancellationToken ct)
    {
        var errors = new FieldErrors();
        if (await queries.ExistsAsync(request.LaborCd!, ct))
        {
            errors.Add(nameof(CreateLaborCodeRequest.LaborCd), ErrorMessages.LaborCodeExists);
        }

        await CheckDropdownsAsync(errors, request, existing: null, ct);
        return errors.ToError();
    }

    protected override async Task<Error?> ValidateUpdateAsync(LaborCode existing, UpdateLaborCodeRequest request, CancellationToken ct)
    {
        // The legacy check boxes always send Y or N; a request without them keeps the stored values.
        request.CommonInd ??= Upper(existing.CommonInd);
        request.RestrictedInd ??= Upper(existing.RestrictedInd);

        var errors = new FieldErrors();
        await CheckDropdownsAsync(errors, request, existing, ct);
        return errors.ToError();
    }

    /// <summary>Legacy SaveLabor: blank numbers are 0, blank comments are null, text boxes are upper case.</summary>
    private static void Normalize(ILaborCodeRequest request, bool isCreate)
    {
        request.LaborDesc = Upper(request.LaborDesc);
        request.LaborTypeCd = Upper(request.LaborTypeCd);
        request.LaborClassCd = Upper(request.LaborClassCd);
        request.TaxCdType = Upper(request.TaxCdType);
        request.ListPrice ??= 0m;
        request.Etc ??= 0m;
        request.NumOfTrips ??= 0;
        request.Comments = string.IsNullOrWhiteSpace(request.Comments) ? null : request.Comments.Trim();
        request.ActiveInd = Upper(request.ActiveInd) ?? (isCreate ? ActiveFlag.Yes : null);
        request.CommonInd = Upper(request.CommonInd) ?? (isCreate ? ActiveFlag.No : null);
        request.RestrictedInd = Upper(request.RestrictedInd) ?? (isCreate ? ActiveFlag.No : null);
    }

    private async Task CheckDropdownsAsync(FieldErrors errors, ILaborCodeRequest request, LaborCode? existing, CancellationToken ct)
    {
        if (!Unchanged(existing?.LaborTypeCd, request.LaborTypeCd)
            && !(await queries.GetActiveLaborTypesAsync(ct)).Any(type => Same(type.Code, request.LaborTypeCd)))
        {
            errors.Add(nameof(ILaborCodeRequest.LaborTypeCd), ErrorMessages.LaborCodeTypeNotActive);
        }

        if (!Unchanged(existing?.LaborClassCd, request.LaborClassCd)
            && !(await queries.GetActiveLaborClassesAsync(ct)).Any(laborClass => Same(laborClass.Code, request.LaborClassCd)))
        {
            errors.Add(nameof(ILaborCodeRequest.LaborClassCd), ErrorMessages.LaborCodeClassNotActive);
        }

        if (!Unchanged(existing?.TaxCdType, request.TaxCdType)
            && !(await queries.GetActiveTaxCodesAsync(ct)).Any(tax => Same(tax.TaxCdType, request.TaxCdType)))
        {
            errors.Add(nameof(ILaborCodeRequest.TaxCdType), ErrorMessages.LaborCodeTaxCodeNotActive);
        }
    }

    private static object[] NormalizeKey(object[] key)
    {
        ArgumentNullException.ThrowIfNull(key);
        return Array.ConvertAll(key, value => value is string text ? text.Trim().ToUpperInvariant() : value);
    }

    private static bool Unchanged(string? stored, string? value) => !string.IsNullOrWhiteSpace(stored) && Same(stored, value);

    private static bool Same(string? left, string? right) =>
        string.Equals(left?.Trim(), right?.Trim(), StringComparison.OrdinalIgnoreCase);

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string? Upper(string? value) => Clean(value)?.ToUpperInvariant();
}
