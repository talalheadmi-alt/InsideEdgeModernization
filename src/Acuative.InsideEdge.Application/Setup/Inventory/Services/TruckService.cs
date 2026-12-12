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
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.SharedKernel.Results;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Inventory.Services;

/// <summary>
/// Trucks (legacy Trucks\Trucks.cs and TruckComponent). No delete: a truck is deactivated with Active. Requests are
/// normalised like the legacy screen (upper-case text boxes, trimmed text, blank text and 0 as empty, AC Indicator and
/// Active checked and GPS Enabled unchecked on a new truck), then the field validators run, then the save checks of
/// SaveTruckDetails: a year at most two years ahead, an assigned truck number not used yet (new truck; the number is
/// read-only afterwards) and an active employee in Assigned To (a stored inactive one may stay). The save runs the
/// legacy procedures usp_Trucks_Save and usp_Trucks_AssignedTo in one transaction, so the trucks, employee and
/// truck_chg rows are the ones the WinForms screen writes.
/// </summary>
public sealed class TruckService(
    IUnitOfWork unitOfWork,
    ITruckQueries queries,
    ITruckStore store,
    IValidator<CreateTruckRequest> createValidator,
    IValidator<UpdateTruckRequest> updateValidator,
    IPermissionService permissions,
    ICurrentUser currentUser,
    TimeProvider timeProvider) : ITruckService
{
    /// <summary>Rows of the employee dropdowns (the legacy screen loaded every active employee into the combo).</summary>
    public const int EmployeeOptionRows = 50;

    public async Task<Result<PagedResult<TruckDto>>> GetPageAsync(TruckListQuery query, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        var search = ToSearch(query);
        if (search.IsFailure)
        {
            return search.Error;
        }

        return await queries.GetPageAsync(search.Value, ct);
    }

    public async Task<Result<TruckDto>> GetAsync(int truckId, CancellationToken ct = default)
    {
        var truck = await queries.FindAsync(truckId, ct);
        return truck is null ? GenericErrors.NotFound : truck;
    }

    public async Task<Result<TruckDto>> CreateAsync(CreateTruckRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (currentUser.EmployeeId is not { } userId)
        {
            return AuthErrors.NotAuthenticated;
        }

        Normalize(request, isCreate: true);
        if ((await createValidator.ValidateAsync(request, ct)).ToError() is { } invalid)
        {
            return invalid;
        }

        var truckNumber = request.AssignedTruckNumber!.Value;
        var errors = new FieldErrors();
        CheckYear(errors, request.Year);
        if (await queries.TruckNumberExistsAsync(truckNumber, ct))
        {
            errors.Add(nameof(CreateTruckRequest.AssignedTruckNumber), Format(ErrorMessages.TruckNumberExists, truckNumber));
        }

        await CheckEmployeeAsync(errors, request.AssignedEmployeeId, stored: null, ct);
        if (errors.ToError() is { } rejected)
        {
            return rejected;
        }

        return await SaveAsync(ToValues(request, truckNumber), truckId: 0, rowVersion: null, request.AssignedEmployeeId, fromEmployeeId: null, userId, ct);
    }

    public async Task<Result<TruckDto>> UpdateAsync(int truckId, UpdateTruckRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (currentUser.EmployeeId is not { } userId)
        {
            return AuthErrors.NotAuthenticated;
        }

        Normalize(request, isCreate: false);
        if ((await updateValidator.ValidateAsync(request, ct)).ToError() is { } invalid)
        {
            return invalid;
        }

        if (request.RowVersion is not { Length: > 0 } rowVersion)
        {
            return GenericErrors.RowVersionRequired;
        }

        var existing = await queries.FindAsync(truckId, ct);
        if (existing is null)
        {
            return GenericErrors.NotFound;
        }

        var errors = new FieldErrors();
        CheckYear(errors, request.Year);
        await CheckEmployeeAsync(errors, request.AssignedEmployeeId, existing.AssignedEmployeeId, ct);
        if (errors.ToError() is { } rejected)
        {
            return rejected;
        }

        // The assigned truck number is read-only on an existing truck; usp_Trucks_Save gets the stored one.
        return await SaveAsync(
            ToValues(request, existing.AssignedTruckNumber), truckId, rowVersion, request.AssignedEmployeeId, existing.AssignedEmployeeId, userId, ct);
    }

    public async Task<Result<IReadOnlyList<TruckHistoryDto>>> GetHistoryAsync(int truckId, CancellationToken ct = default)
    {
        if (await queries.FindAsync(truckId, ct) is null)
        {
            return GenericErrors.NotFound;
        }

        return Result<IReadOnlyList<TruckHistoryDto>>.Success(await queries.GetHistoryAsync(truckId, ct));
    }

    public Task<IReadOnlyList<TruckEmployeeOption>> SearchEmployeesAsync(string? search, CancellationToken ct = default)
    {
        var prefix = Clean(search);
        if (prefix is { Length: > TruckText.MaxSearchText })
        {
            prefix = prefix[..TruckText.MaxSearchText];
        }

        return queries.SearchEmployeesAsync(prefix, EmployeeOptionRows, ct);
    }

    public async Task<Result<TruckEmployeeOption>> GetEmployeeAsync(int employeeId, CancellationToken ct = default)
    {
        var employee = await queries.FindEmployeeAsync(employeeId, ct);
        return employee is null ? GenericErrors.NotFound : employee;
    }

    public async Task<TruckOptions> GetOptionsAsync(CancellationToken ct = default)
    {
        if (currentUser.EmployeeId is not { } employeeId)
        {
            return new TruckOptions(nameof(PermissionLevel.None));
        }

        var level = await permissions.GetOperationLevelAsync(employeeId, LegacyMenus.Truck, LegacyMenus.TruckMaintenanceOperation, ct);
        return new TruckOptions(level.ToString());
    }

    /// <summary>
    /// The legacy Search By modes: Employee ID and Assigned Truck Num take digits, Employee Last Name and VIN the first
    /// letters (at most 30). Paging is clamped like the other lists; the sort field must be one of <see cref="TruckText.SortFields"/>.
    /// </summary>
    internal static Result<TruckSearch> ToSearch(TruckListQuery query)
    {
        string? sortBy = null;
        if (Clean(query.SortBy) is { } requested)
        {
            sortBy = TruckText.SortFields.FirstOrDefault(field => string.Equals(field, requested, StringComparison.OrdinalIgnoreCase));
            if (sortBy is null)
            {
                return Error.Validation("query.invalid_sort", Format(ErrorMessages.TruckSortInvalid, requested));
            }
        }

        var search = new TruckSearch(
            Math.Max(1, query.Page), Math.Clamp(query.PageSize, 1, PageRequest.MaxPageSize), sortBy, sortBy is not null && query.Descending, query.ActiveOnly);
        if (Clean(query.Search) is not { } text)
        {
            return search;
        }

        const string field = nameof(TruckListQuery.Search);
        switch (Clean(query.SearchBy)?.ToUpperInvariant())
        {
            case var mode when mode == TruckText.SearchByEmployeeId.ToUpperInvariant():
                return IsDigits(text) && int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var employeeId) && employeeId > 0
                    ? search with { EmployeeId = employeeId }
                    : ObjectValidator.Field(field, ErrorMessages.DigitsOnly);
            case var mode when mode == TruckText.SearchByTruckNumber.ToUpperInvariant():
                if (!IsDigits(text))
                {
                    return ObjectValidator.Field(field, ErrorMessages.DigitsOnly);
                }

                return int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var truckNumber) && truckNumber is > 0 and <= TruckText.MaxSmallNumber
                    ? search with { TruckNumber = truckNumber }
                    : ObjectValidator.Field(field, ErrorMessages.TruckNumberRange);
            case var mode when mode == TruckText.SearchByEmployeeLastName.ToUpperInvariant():
                return search with { EmployeeLastNamePrefix = Shorten(text) };
            case var mode when mode == TruckText.SearchByVin.ToUpperInvariant():
                return search with { VinPrefix = Shorten(text) };
            default:
                return ObjectValidator.Field(nameof(TruckListQuery.SearchBy), ErrorMessages.TruckSearchByInvalid);
        }
    }

    /// <summary>Legacy save normalisation: upper-case text boxes, trimmed text, blank as null, 0 as empty, the new-truck check boxes.</summary>
    internal static void Normalize(ITruckRequest request, bool isCreate)
    {
        request.Vin = Upper(request.Vin);
        request.KeyNumber = Upper(request.KeyNumber);
        request.Make = Upper(request.Make);
        request.Model = Upper(request.Model);
        request.LicensePlateNumber = Upper(request.LicensePlateNumber);
        request.RegistrationNumber = Upper(request.RegistrationNumber);
        request.Condition = Upper(request.Condition);
        request.WexCardNumber = Upper(request.WexCardNumber);
        request.Comments = Clean(request.Comments);
        request.Year = request.Year is 0 ? null : request.Year;
        request.CapNumber = request.CapNumber is 0 ? null : request.CapNumber;
        request.RegistrationExpireDate = request.RegistrationExpireDate?.Date;
        request.AssignedEmployeeId = request.AssignedEmployeeId is > 0 ? request.AssignedEmployeeId : null;
        request.AcIndicator = Upper(request.AcIndicator) ?? (isCreate ? ActiveFlag.Yes : null);
        request.ActiveIndicator = Upper(request.ActiveIndicator) ?? (isCreate ? ActiveFlag.Yes : null);
        if (isCreate)
        {
            request.GpsEnabled ??= false;
        }

        if (request is CreateTruckRequest { AssignedTruckNumber: 0 } create)
        {
            create.AssignedTruckNumber = null;
        }
    }

    private async Task<Result<TruckDto>> SaveAsync(
        TruckValues values, int truckId, byte[]? rowVersion, int? toEmployeeId, int? fromEmployeeId, int userId, CancellationToken ct)
    {
        int? savedId;
        try
        {
            savedId = await unitOfWork.ExecuteInTransactionAsync(
                async token =>
                {
                    var id = await store.SaveTruckAsync(values, truckId, rowVersion, userId, token);
                    if (id is { } saved)
                    {
                        // Legacy SaveTruckDetails always runs usp_Trucks_AssignedTo after usp_Trucks_Save.
                        await store.AssignEmployeeAsync(saved, toEmployeeId, fromEmployeeId, userId, token);
                    }

                    return id;
                },
                ct: ct);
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

        if (savedId is not { } readId)
        {
            return Error.Conflict("truck.not_saved", ErrorMessages.TruckNotSaved);
        }

        var truck = await queries.FindAsync(readId, ct);
        return truck is null ? GenericErrors.NotFound : truck;
    }

    /// <summary>Legacy rule: the year is at most the current year + 2 (and a positive number).</summary>
    private void CheckYear(FieldErrors errors, int? year)
    {
        var latest = timeProvider.GetLocalNow().Year + TruckText.YearsAhead;
        if (year is { } value && (value < 1 || value > latest))
        {
            errors.Add(nameof(ITruckRequest.Year), Format(ErrorMessages.TruckYearRange, latest));
        }
    }

    /// <summary>Assigned To lists active employees only; the stored employee may stay even when inactive.</summary>
    private async Task CheckEmployeeAsync(FieldErrors errors, int? employeeId, int? stored, CancellationToken ct)
    {
        if (employeeId is not { } id || id == stored)
        {
            return;
        }

        var employee = await queries.FindEmployeeAsync(id, ct);
        if (employee is null || !string.Equals(employee.ActiveIndicator.Trim(), ActiveFlag.Yes, StringComparison.OrdinalIgnoreCase))
        {
            errors.Add(nameof(ITruckRequest.AssignedEmployeeId), Format(ErrorMessages.EmployeeInactive, id));
        }
    }

    private static TruckValues ToValues(ITruckRequest request, int? truckNumber) => new(
        truckNumber,
        request.Vin!,
        request.KeyNumber,
        request.Year,
        request.Make,
        request.Model,
        request.CapNumber,
        request.LicensePlateNumber,
        request.RegistrationNumber,
        request.RegistrationExpireDate,
        (int)request.Mileage!.Value,
        request.Condition,
        request.WexCardNumber,
        request.AcIndicator!,
        request.ActiveIndicator!,
        request.GpsEnabled!.Value,
        request.Comments);

    private static bool IsDigits(string text) => text.Length <= TruckText.MaxSearchDigits && text.All(char.IsAsciiDigit);

    private static string Shorten(string text) => text.Length > TruckText.MaxSearchText ? text[..TruckText.MaxSearchText] : text;

    private static string Format(string message, object argument) => string.Format(CultureInfo.CurrentCulture, message, argument);

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string? Upper(string? value) => Clean(value)?.ToUpperInvariant();
}
