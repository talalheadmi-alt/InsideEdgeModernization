using System.Globalization;
using Acuative.InsideEdge.Application.Common.Exceptions;
using Acuative.InsideEdge.Application.Common.Resources;
using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Interfaces.Identity;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Inventory.Contracts;
using Acuative.InsideEdge.Application.Setup.Inventory.Persistence;
using Acuative.InsideEdge.Domain.Common;
using Acuative.InsideEdge.SharedKernel.Results;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Inventory.Services;

/// <summary>
/// The Truck Maintenance popup (legacy Trucks\TruckMaintain.cs and usp_Trucks_SaveTruckMaint). A record is keyed by
/// truck and maint_dt: the date the user enters plus the server time of the save. Rules of btnSav_Click: the date is
/// required and not later than today, the mileage is 0 to 2147483647; the grid's Serviced By and PO Number are upper
/// case, an empty amount is 0.00; Driver and Approved By come from the active employees (a stored inactive one may
/// stay). Each record is saved on its own and an update or delete matches its curr_timestamp.
/// </summary>
public sealed class TruckMaintenanceService(
    IUnitOfWork unitOfWork,
    ITruckQueries queries,
    ITruckStore store,
    IValidator<SaveTruckMaintenanceRequest> validator,
    ICurrentUser currentUser,
    TimeProvider timeProvider) : ITruckMaintenanceService
{
    public async Task<Result<IReadOnlyList<TruckMaintenanceDto>>> GetAsync(int truckId, CancellationToken ct = default)
    {
        if (await queries.FindAsync(truckId, ct) is null)
        {
            return GenericErrors.NotFound;
        }

        return Result<IReadOnlyList<TruckMaintenanceDto>>.Success(await queries.GetMaintenanceAsync(truckId, ct));
    }

    public async Task<Result<TruckMaintenanceDto>> CreateAsync(int truckId, SaveTruckMaintenanceRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (currentUser.EmployeeId is not { } userId)
        {
            return AuthErrors.NotAuthenticated;
        }

        Normalize(request);
        if ((await validator.ValidateAsync(request, ct)).ToError() is { } invalid)
        {
            return invalid;
        }

        if (await queries.FindAsync(truckId, ct) is null)
        {
            return GenericErrors.NotFound;
        }

        if (await CheckAsync(request, existing: null, ct) is { } rejected)
        {
            return rejected;
        }

        DateTime saved;
        try
        {
            saved = await unitOfWork.ExecuteInTransactionAsync(token => store.InsertMaintenanceAsync(truckId, ToValues(request), userId, token), ct: ct);
        }
        catch (DuplicateKeyException)
        {
            return GenericErrors.Duplicate;
        }
        catch (ReferenceConstraintException)
        {
            return GenericErrors.InvalidReference;
        }

        return await ReadBackAsync(truckId, saved, ct);
    }

    public async Task<Result<TruckMaintenanceDto>> UpdateAsync(int truckId, DateTime maintenanceDate, SaveTruckMaintenanceRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (currentUser.EmployeeId is not { } userId)
        {
            return AuthErrors.NotAuthenticated;
        }

        Normalize(request);
        if ((await validator.ValidateAsync(request, ct)).ToError() is { } invalid)
        {
            return invalid;
        }

        if (request.RowVersion is not { Length: > 0 } rowVersion)
        {
            return GenericErrors.RowVersionRequired;
        }

        var existing = await queries.FindMaintenanceAsync(truckId, maintenanceDate, ct);
        if (existing is null)
        {
            return GenericErrors.NotFound;
        }

        if (await CheckAsync(request, existing, ct) is { } rejected)
        {
            return rejected;
        }

        DateTime saved;
        try
        {
            saved = await unitOfWork.ExecuteInTransactionAsync(
                token => store.UpdateMaintenanceAsync(truckId, existing.MaintenanceDate, ToValues(request), rowVersion, userId, token), ct: ct);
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

        return await ReadBackAsync(truckId, saved, ct);
    }

    public async Task<Result> DeleteAsync(int truckId, DateTime maintenanceDate, byte[]? rowVersion, CancellationToken ct = default)
    {
        if (rowVersion is not { Length: > 0 })
        {
            return GenericErrors.RowVersionRequired;
        }

        var existing = await queries.FindMaintenanceAsync(truckId, maintenanceDate, ct);
        if (existing is null)
        {
            return GenericErrors.NotFound;
        }

        try
        {
            await unitOfWork.ExecuteInTransactionAsync(token => store.DeleteMaintenanceAsync(truckId, existing.MaintenanceDate, rowVersion, token), ct: ct);
        }
        catch (ConcurrencyConflictException)
        {
            return GenericErrors.ConcurrencyConflict;
        }

        return Result.Success();
    }

    /// <summary>Legacy grid normalisation: upper-case Serviced By and PO Number, trimmed comments, an empty amount is 0.00, the date only.</summary>
    internal static void Normalize(SaveTruckMaintenanceRequest request)
    {
        request.MaintenanceDate = request.MaintenanceDate?.Date;
        request.ServicedBy = Upper(request.ServicedBy);
        request.PurchaseOrderNumber = Upper(request.PurchaseOrderNumber);
        request.Comments = Clean(request.Comments);
        request.MaintenanceAmount ??= 0m;
        request.DriverEmployeeId = request.DriverEmployeeId is > 0 ? request.DriverEmployeeId : null;
        request.ApprovedByEmployeeId = request.ApprovedByEmployeeId is > 0 ? request.ApprovedByEmployeeId : null;
    }

    private async Task<Error?> CheckAsync(SaveTruckMaintenanceRequest request, TruckMaintenanceDto? existing, CancellationToken ct)
    {
        var errors = new FieldErrors();
        if (request.MaintenanceDate!.Value.Date > timeProvider.GetLocalNow().Date)
        {
            errors.Add(nameof(SaveTruckMaintenanceRequest.MaintenanceDate), ErrorMessages.TruckMaintenanceDateInFuture);
        }

        await CheckEmployeeAsync(errors, nameof(SaveTruckMaintenanceRequest.DriverEmployeeId), request.DriverEmployeeId, existing?.DriverEmployeeId, ct);
        await CheckEmployeeAsync(errors, nameof(SaveTruckMaintenanceRequest.ApprovedByEmployeeId), request.ApprovedByEmployeeId, existing?.ApprovedByEmployeeId, ct);
        return errors.ToError();
    }

    private async Task CheckEmployeeAsync(FieldErrors errors, string field, int? employeeId, int? stored, CancellationToken ct)
    {
        if (employeeId is not { } id || id == stored)
        {
            return;
        }

        var employee = await queries.FindEmployeeAsync(id, ct);
        if (employee is null || !string.Equals(employee.ActiveIndicator.Trim(), ActiveFlag.Yes, StringComparison.OrdinalIgnoreCase))
        {
            errors.Add(field, string.Format(CultureInfo.CurrentCulture, ErrorMessages.EmployeeInactive, id));
        }
    }

    private async Task<Result<TruckMaintenanceDto>> ReadBackAsync(int truckId, DateTime maintenanceDate, CancellationToken ct)
    {
        var saved = await queries.FindMaintenanceAsync(truckId, maintenanceDate, ct);
        return saved is null ? GenericErrors.NotFound : saved;
    }

    private static TruckMaintenanceValues ToValues(SaveTruckMaintenanceRequest request) => new(
        request.MaintenanceDate!.Value,
        request.Mileage is > 0 ? (int)request.Mileage.Value : null,
        request.ServicedBy,
        request.MaintenanceAmount!.Value,
        request.PurchaseOrderNumber,
        request.Comments,
        request.DriverEmployeeId,
        request.ApprovedByEmployeeId);

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string? Upper(string? value) => Clean(value)?.ToUpperInvariant();
}
