using Acuative.InsideEdge.Application.Common.Exceptions;
using Acuative.InsideEdge.Application.Common.Resources;
using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Interfaces.Identity;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Security.Contracts;
using Acuative.InsideEdge.Application.Setup.Security.Persistence;
using Acuative.InsideEdge.Application.Setup.Shared;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.Application.Setup.Security.Services;

/// <summary>
/// Operations Master (legacy Security\OperationMaster.cs, OperationComponent and usp_security_i_u_menu_operation with
/// table type O). Menu Name and Operation Name (50) are required; operation names are unique ignoring case
/// (ndx_Operation_OperName; legacy messages 1107 on add, 60 on change). Adding creates 'N' for every role; a change
/// matches curr_timestamp; delete removes the operation and its permissions. Added safety: the operation named like its
/// menu is the menu's own permission, so only its Active flag can change here.
/// </summary>
public sealed class OperationMasterService(
    IUnitOfWork unitOfWork,
    ISecurityQueries queries,
    ISecurityStore store,
    ICurrentUser currentUser,
    IPermissionCacheInvalidator cache) : IOperationMasterService
{
    public const int NameMaxLength = 50;

    public Task<PagedResult<OperationDto>> GetPageAsync(PageRequest request, bool includeMenuOperations, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var page = request.Normalize();
        return queries.GetOperationPageAsync(page.Search, includeMenuOperations, page.Page, page.PageSize, ct);
    }

    public async Task<Result<OperationDto>> GetAsync(int operId, CancellationToken ct = default)
    {
        var operation = operId > 0 ? await queries.FindOperationAsync(operId, ct) : null;
        return operation is null ? GenericErrors.NotFound : operation;
    }

    public Task<IReadOnlyList<MenuOption>> GetMenuOptionsAsync(CancellationToken ct = default) => queries.GetMenuOptionsAsync(ct);

    public async Task<Result<OperationDto>> CreateAsync(CreateOperationRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (currentUser.EmployeeId is not { } userId)
        {
            return AuthErrors.NotAuthenticated;
        }

        var parsed = await ParseAsync(request, ct);
        if (parsed.Error is not null)
        {
            return parsed.Error;
        }

        var values = parsed.Values!;
        if (await queries.OperationNameExistsAsync(values.OperName, null, ct))
        {
            return Exists();
        }

        int operId;
        try
        {
            operId = await unitOfWork.ExecuteInTransactionAsync(token => store.InsertOperationAsync(values, userId, token), ct: ct);
        }
        catch (DuplicateKeyException)
        {
            return Exists();
        }

        await cache.InvalidateAllPermissionsAsync(ct);
        var saved = await queries.FindOperationAsync(operId, ct);
        return saved is null ? GenericErrors.NotFound : saved;
    }

    public async Task<Result<OperationDto>> UpdateAsync(int operId, UpdateOperationRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (currentUser.EmployeeId is not { } userId)
        {
            return AuthErrors.NotAuthenticated;
        }

        var existing = operId > 0 ? await queries.FindOperationAsync(operId, ct) : null;
        if (existing is null)
        {
            return GenericErrors.NotFound;
        }

        if (request.RowVersion is not { Length: > 0 })
        {
            return GenericErrors.RowVersionRequired;
        }

        var parsed = await ParseAsync(request, ct);
        if (parsed.Error is not null)
        {
            return parsed.Error;
        }

        var values = parsed.Values!;
        if (existing.IsMenuOperation
            && (values.MenuId != existing.MenuId || !string.Equals(values.OperName, existing.OperName.Trim(), StringComparison.OrdinalIgnoreCase)))
        {
            return ObjectValidator.Field(nameof(IOperationRequest.OperName), ErrorMessages.OperationIsMenuOperation);
        }

        if (await queries.OperationNameExistsAsync(values.OperName, operId, ct))
        {
            return ObjectValidator.Field(nameof(IOperationRequest.OperName), ErrorMessages.SecurityDuplicateRecord);
        }

        try
        {
            await unitOfWork.ExecuteInTransactionAsync(token => store.UpdateOperationAsync(operId, values, request.RowVersion, userId, token), ct: ct);
        }
        catch (ConcurrencyConflictException)
        {
            return GenericErrors.ConcurrencyConflict;
        }
        catch (DuplicateKeyException)
        {
            return Exists();
        }

        await cache.InvalidateAllPermissionsAsync(ct);
        var saved = await queries.FindOperationAsync(operId, ct);
        return saved is null ? GenericErrors.NotFound : saved;
    }

    public async Task<Result> DeleteAsync(int operId, CancellationToken ct = default)
    {
        if (currentUser.EmployeeId is not { } userId)
        {
            return AuthErrors.NotAuthenticated;
        }

        var existing = operId > 0 ? await queries.FindOperationAsync(operId, ct) : null;
        if (existing is null)
        {
            return GenericErrors.NotFound;
        }

        if (existing.IsMenuOperation)
        {
            return ObjectValidator.Field(string.Empty, ErrorMessages.OperationIsMenuOperation);
        }

        try
        {
            await unitOfWork.ExecuteInTransactionAsync(token => store.DeleteOperationAsync(operId, userId, token), ct: ct);
        }
        catch (ReferenceConstraintException)
        {
            return GenericErrors.InvalidReference;
        }

        await cache.InvalidateAllPermissionsAsync(ct);
        return Result.Success();
    }

    private async Task<ParsedOperation> ParseAsync(IOperationRequest request, CancellationToken ct)
    {
        var errors = new FieldErrors();
        if (request.MenuId is not > 0)
        {
            errors.Add(nameof(IOperationRequest.MenuId), PhoneNumberRules.Required("Menu Name"));
        }
        else if ((await queries.GetMenuOptionsAsync(ct)).All(m => m.MenuId != request.MenuId))
        {
            errors.Add(nameof(IOperationRequest.MenuId), ErrorMessages.MenuNotFound);
        }

        var name = SecurityRules.RequiredText(request.OperName, nameof(IOperationRequest.OperName), "Operation Name", NameMaxLength, errors);
        var active = SecurityRules.Flag(request.ActiveInd, nameof(IOperationRequest.ActiveInd), errors);

        return errors.ToError() is { } invalid
            ? new ParsedOperation(null, invalid)
            : new ParsedOperation(new OperationValues(request.MenuId!.Value, name!, active), null);
    }

    private static Error Exists() =>
        ObjectValidator.Field(nameof(IOperationRequest.OperName), SecurityRules.Format(ErrorMessages.SecurityRecordExists, "Operation"));

    private sealed record ParsedOperation(OperationValues? Values, Error? Error);
}
