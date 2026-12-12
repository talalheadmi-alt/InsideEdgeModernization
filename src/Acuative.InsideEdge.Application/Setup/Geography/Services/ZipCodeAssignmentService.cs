using System.Globalization;
using Acuative.InsideEdge.Application.Common.Exceptions;
using Acuative.InsideEdge.Application.Common.Resources;
using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Interfaces.Identity;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Employees.Persistence;
using Acuative.InsideEdge.Application.Setup.Geography.Contracts;
using Acuative.InsideEdge.Application.Setup.Geography.Persistence;
using Acuative.InsideEdge.Application.Setup.Inventory.Contracts;
using Acuative.InsideEdge.Application.Setup.Inventory.Persistence;
using Acuative.InsideEdge.Application.Setup.Shared;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.Application.Setup.Geography.Services;

/// <summary>
/// Zip Code Assignment (legacy Employee\TechnicianAreaAssign.cs, Employee\UnassingnedZipcode.cs and ZipCodeComponent).
/// The country is USA or Canada; the technician is an active employee of type TECH (legacy message 814). A filter is
/// one of the legacy Assignment Options: several states or provinces, or one state with its area codes, counties
/// (USA), cities or municipalities, or a block of zip codes whose From and Thru are required (837), match the zip mask
/// of the country and, for USA only, From is not after Thru (838). Assign moves the ticked zip codes of other employees
/// to the technician and adds the unassigned ones (usp_TechnicianArea_i_u_zipcode); Select All takes every zip code of
/// the filter. Reassign moves every zip code of the technician to another one after checking a row version that was
/// read (usp_TechnicianArea_u_ReAssignzipcode, 830 when there is none). Erase deletes the zip codes of the country or
/// of a portion (usp_TechnicianArea_u_Erasezipcode, 831 when nothing matches). Each write is one transaction.
/// </summary>
public sealed class ZipCodeAssignmentService(
    IUnitOfWork unitOfWork,
    IZipCodeAssignmentQueries queries,
    IZipCodeAssignmentStore store,
    IWarehouseQueries warehouses,
    IEmployeeSearchQueries employeeSearch,
    IPermissionService permissions,
    ICurrentUser currentUser) : IZipCodeAssignmentService
{
    public const string UnitedStates = "US";
    public const string Canada = "CA";

    /// <summary>country.zip_mask of US and CA (the legacy masks of the ZipCode From and Thru boxes).</summary>
    public const string UnitedStatesZipMask = "00000-9999";

    public const string CanadaZipMask = "L0L 0L0";

    public const int MaxStates = 100;
    public const int MaxValues = 1000;
    public const int MaxSelection = 5000;
    public const int MaxFilterValueLength = 25;

    /// <summary>The legacy Employee combo took at most 9 digits.</summary>
    private const int MaxEmployeeIdDigits = 9;

    private const int MaxSearchLength = 30;

    private static readonly string[] UnitedStatesOptions =
        [ZipAssignmentOption.State, ZipAssignmentOption.AreaCode, ZipAssignmentOption.County, ZipAssignmentOption.City, ZipAssignmentOption.ZipCodeBlock];

    private static readonly string[] CanadaOptions =
        [ZipAssignmentOption.State, ZipAssignmentOption.AreaCode, ZipAssignmentOption.City, ZipAssignmentOption.ZipCodeBlock];

    private static readonly string[] Sorts =
    [
        ZipCodeSort.Zip, ZipCodeSort.Zone, ZipCodeSort.Fips, ZipCodeSort.County, ZipCodeSort.City, ZipCodeSort.State,
        ZipCodeSort.AreaCode, ZipCodeSort.EmployeeId, ZipCodeSort.EmployeeName
    ];

    private static readonly string[] UnitedStatesColumns =
        [UnassignedZipColumn.Zip, UnassignedZipColumn.Zone, UnassignedZipColumn.Fips, UnassignedZipColumn.State, UnassignedZipColumn.AreaCode];

    private static readonly string[] CanadaColumns =
        [UnassignedZipColumn.Zip, UnassignedZipColumn.State, UnassignedZipColumn.City, UnassignedZipColumn.AreaCode];

    private static readonly string[] Operators =
    [
        UnassignedZipOperator.Equal, UnassignedZipOperator.GreaterThan, UnassignedZipOperator.LessThan,
        UnassignedZipOperator.GreaterOrEqual, UnassignedZipOperator.LessOrEqual, UnassignedZipOperator.NotEqual
    ];

    public async Task<Result<IReadOnlyList<WarehouseStateOption>>> GetStatesAsync(string? country, CancellationToken ct = default)
    {
        if (CountryOf(country) is not { } code)
        {
            return CountryError();
        }

        // Legacy STR_GET_STATES: the active states of the country, shown as "code name" in code order.
        var states = await warehouses.GetStatesAsync(code, ct);
        return Result<IReadOnlyList<WarehouseStateOption>>.Success(states.OrderBy(s => s.StateCode, StringComparer.Ordinal).ToList());
    }

    public async Task<Result<IReadOnlyList<string>>> GetAreaCodesAsync(string? country, string? state, CancellationToken ct = default)
    {
        var errors = new FieldErrors();
        var code = CountryOf(country, errors);
        var stateCode = StateOf(state, code, errors);
        if (errors.ToError() is { } invalid)
        {
            return invalid;
        }

        return Result<IReadOnlyList<string>>.Success(await queries.GetAreaCodesAsync(code!, stateCode!, ct));
    }

    public async Task<Result<IReadOnlyList<string>>> GetCountiesAsync(string? state, CancellationToken ct = default)
    {
        var errors = new FieldErrors();
        var stateCode = StateOf(state, UnitedStates, errors);
        if (errors.ToError() is { } invalid)
        {
            return invalid;
        }

        return Result<IReadOnlyList<string>>.Success(await queries.GetCountiesAsync(stateCode!, ct));
    }

    public async Task<Result<IReadOnlyList<string>>> GetCitiesAsync(string? country, string? state, CancellationToken ct = default)
    {
        var errors = new FieldErrors();
        var code = CountryOf(country, errors);
        var stateCode = StateOf(state, code, errors);
        if (errors.ToError() is { } invalid)
        {
            return invalid;
        }

        return Result<IReadOnlyList<string>>.Success(await queries.GetCitiesAsync(code!, stateCode!, ct));
    }

    public async Task<IReadOnlyList<TechnicianOption>> SearchTechniciansAsync(string? search, CancellationToken ct = default)
    {
        var text = search?.Trim() ?? string.Empty;
        if (text.Length > MaxSearchLength)
        {
            text = text[..MaxSearchLength];
        }

        if (text.Length == 0)
        {
            return await queries.GetTechniciansAsync(null, null, ct);
        }

        // Legacy: the Employee combo lists the active technicians whose emp_id starts with the digits typed.
        if (text.All(char.IsAsciiDigit))
        {
            return await queries.GetTechniciansAsync(text.Length > MaxEmployeeIdDigits ? text[..MaxEmployeeIdDigits] : text, null, ct);
        }

        // A last name: the shared employee search, kept to the active technicians.
        var matches = await employeeSearch.SearchByLastNameAsync(text, ct);
        var ids = matches.Select(m => m.EmployeeId).Distinct().ToList();
        return ids.Count == 0 ? [] : await queries.GetTechniciansAsync(null, ids, ct);
    }

    public async Task<Result<TechnicianOption>> FindTechnicianAsync(int employeeId, CancellationToken ct = default)
    {
        var technician = employeeId > 0 ? (await queries.GetTechniciansAsync(null, [employeeId], ct)).FirstOrDefault() : null;
        return technician is null
            ? Error.NotFound(GenericErrors.NotFound.Code, Format(ErrorMessages.ZipAssignmentTechnicianInvalid, employeeId))
            : technician;
    }

    public async Task<Result<PagedResult<AssignedZipCodeDto>>> GetAssignedAsync(
        int employeeId, string? country, string? sort, bool descending, int page, int pageSize, CancellationToken ct = default)
    {
        if (CountryOf(country) is not { } code)
        {
            return CountryError();
        }

        if (employeeId <= 0)
        {
            return GenericErrors.NotFound;
        }

        return await queries.GetAssignedAsync(employeeId, code, SortOf(sort), descending, Math.Max(1, page), PageSizeOf(pageSize), ct);
    }

    public async Task<Result<PagedResult<ZipCodeCandidateDto>>> SearchAsync(SearchZipCodesRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var criteria = ParseFilter(request.Filter);
        if (!criteria.IsSuccess)
        {
            return criteria.Error;
        }

        return await queries.GetCandidatesAsync(criteria.Value, SortOf(request.Sort), request.Descending, Math.Max(1, request.Page), PageSizeOf(request.PageSize), ct);
    }

    public async Task<Result<ZipAssignmentSaveResult>> AssignAsync(int employeeId, AssignZipCodesRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (currentUser.EmployeeId is not { } userId)
        {
            return AuthErrors.NotAuthenticated;
        }

        ZipCodeCriteria? criteria = null;
        IReadOnlyList<ZipCodeRow> rows = [];
        string country;
        if (request.SelectAll)
        {
            var parsed = ParseFilter(request.Filter);
            if (!parsed.IsSuccess)
            {
                return parsed.Error;
            }

            criteria = parsed.Value;
            country = criteria.Country;
        }
        else
        {
            var errors = new FieldErrors();
            country = CountryOf(request.Filter?.Country, errors) ?? string.Empty;
            rows = ParseSelection(request.ZipCodes, country, errors);
            if (errors.ToError() is { } invalid)
            {
                return invalid;
            }
        }

        if (await CheckTechnicianAsync(employeeId, nameof(employeeId), ct) is { } notTechnician)
        {
            return notTechnician;
        }

        return await SaveAsync(
            country,
            token => criteria is null
                ? store.AssignAsync(country, employeeId, rows, userId, token)
                : store.AssignMatchingAsync(criteria, employeeId, userId, token),
            ct);
    }

    public async Task<Result<ZipAssignmentSaveResult>> ReassignAsync(int employeeId, ReassignZipCodesRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (currentUser.EmployeeId is not { } userId)
        {
            return AuthErrors.NotAuthenticated;
        }

        const string field = nameof(ReassignZipCodesRequest.NewEmployeeId);
        if (request.NewEmployeeId is not { } newEmployeeId || newEmployeeId <= 0)
        {
            return ObjectValidator.Field(field, PhoneNumberRules.Required("Reassign To"));
        }

        if (newEmployeeId == employeeId)
        {
            return ObjectValidator.Field(field, Format(ErrorMessages.ZipAssignmentSameTechnician, employeeId));
        }

        if (request.RowVersion is not { Length: > 0 } rowVersion)
        {
            return GenericErrors.RowVersionRequired;
        }

        if (await CheckTechnicianAsync(employeeId, nameof(employeeId), ct) is { } notTechnician)
        {
            return notTechnician;
        }

        if (await CheckTechnicianAsync(newEmployeeId, field, ct) is { } newNotTechnician)
        {
            return newNotTechnician;
        }

        ZipWriteOutcome outcome;
        try
        {
            outcome = await unitOfWork.ExecuteInTransactionAsync(token => store.ReassignAsync(employeeId, newEmployeeId, rowVersion, userId, token), ct: ct);
        }
        catch (Exception ex) when (ex is ConcurrencyConflictException or DuplicateKeyException)
        {
            return GenericErrors.ConcurrencyConflict;
        }
        catch (ReferenceConstraintException)
        {
            return GenericErrors.InvalidReference;
        }

        return outcome.Status switch
        {
            ZipWriteStatus.Done => new ZipAssignmentSaveResult(0, outcome.Moved, 0),
            ZipWriteStatus.NothingAssigned => FormError(Format(ErrorMessages.ZipAssignmentCannotReassign, employeeId)),
            _ => GenericErrors.ConcurrencyConflict
        };
    }

    public async Task<Result<ZipAssignmentSaveResult>> EraseAsync(int employeeId, EraseZipCodesRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (currentUser.EmployeeId is null)
        {
            return AuthErrors.NotAuthenticated;
        }

        ZipCodeCriteria? criteria = null;
        string country;
        if (request.EntireAssignment)
        {
            if (CountryOf(request.Filter?.Country) is not { } code)
            {
                return CountryError();
            }

            country = code;
        }
        else
        {
            var parsed = ParseFilter(request.Filter);
            if (!parsed.IsSuccess)
            {
                return parsed.Error;
            }

            criteria = parsed.Value;
            country = criteria.Country;
        }

        if (await CheckTechnicianAsync(employeeId, nameof(employeeId), ct) is { } notTechnician)
        {
            return notTechnician;
        }

        int removed;
        try
        {
            removed = await unitOfWork.ExecuteInTransactionAsync(token => store.EraseAsync(employeeId, country, criteria, token), ct: ct);
        }
        catch (ReferenceConstraintException)
        {
            return GenericErrors.InvalidReference;
        }

        return removed == 0 ? FormError(ErrorMessages.ZipAssignmentNothingToErase) : new ZipAssignmentSaveResult(0, 0, removed);
    }

    public async Task<Result<PagedResult<UnassignedZipCodeDto>>> GetUnassignedAsync(
        string? country, string? column, string? @operator, string? value, int page, int pageSize, CancellationToken ct = default)
    {
        var errors = new FieldErrors();
        var code = CountryOf(country, errors);
        var criteria = code is null ? null : ParseUnassigned(code, column, @operator, value, errors);
        if (errors.ToError() is { } invalid)
        {
            return invalid;
        }

        return await queries.GetUnassignedAsync(criteria!, Math.Max(1, page), PageSizeOf(pageSize), ct);
    }

    public async Task<Result<ZipAssignmentSaveResult>> AssignUnassignedAsync(AssignUnassignedZipCodesRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (currentUser.EmployeeId is not { } userId)
        {
            return AuthErrors.NotAuthenticated;
        }

        const string field = nameof(AssignUnassignedZipCodesRequest.ZipCodes);
        var errors = new FieldErrors();
        var country = CountryOf(request.Country, errors);
        var items = request.ZipCodes ?? [];
        if (items.Count == 0 || items.Any(i => i.EmployeeId is not > 0))
        {
            // Legacy: only the rows with a technician in the Assign column are saved; Save stays disabled without one.
            errors.Add(field, ErrorMessages.ZipAssignmentAssignRequired);
        }
        else if (items.Count > MaxSelection)
        {
            errors.Add(field, Format(ErrorMessages.ZipAssignmentTooManySelected, MaxSelection));
        }

        var rows = new List<ZipCodeRow>();
        if (country is not null && !errors.HasErrors)
        {
            foreach (var item in items)
            {
                if (ParseRow(item.Zip, item.State, item.Fips, country, field, errors) is { } row)
                {
                    rows.Add(row with { EmployeeId = item.EmployeeId });
                }
            }
        }

        if (errors.ToError() is { } invalid)
        {
            return invalid;
        }

        var ids = rows.Select(r => r.EmployeeId!.Value).Distinct().ToList();
        var technicians = await queries.GetTechniciansAsync(null, ids, ct);
        var notTechnician = ids.FirstOrDefault(id => technicians.All(t => t.EmployeeId != id));
        if (notTechnician != 0)
        {
            return ObjectValidator.Field(field, Format(ErrorMessages.ZipAssignmentTechnicianInvalid, notTechnician));
        }

        var distinct = rows.Distinct().ToList();
        return await SaveAsync(country!, token => store.AddUnassignedAsync(country!, distinct, userId, token), ct);
    }

    public async Task<ZipAssignmentOptions> GetOptionsAsync(CancellationToken ct = default)
    {
        if (currentUser.EmployeeId is not { } employeeId)
        {
            return new ZipAssignmentOptions(nameof(PermissionLevel.None));
        }

        var level = await permissions.GetOperationLevelAsync(employeeId, LegacyMenus.ZipCodeAssignment, LegacyMenus.UnassignedZipCodeOperation, ct);
        return new ZipAssignmentOptions(level.ToString());
    }

    /// <summary>The legacy ValidateSelection and RetriveFilterCriteria: the checked filter, or the field errors.</summary>
    internal static Result<ZipCodeCriteria> ParseFilter(ZipCodeFilter? filter)
    {
        var errors = new FieldErrors();
        var country = CountryOf(filter?.Country, errors);
        if (country is null)
        {
            return errors.ToError()!;
        }

        var option = OptionOf(country, filter!.Option);
        if (option is null)
        {
            return ObjectValidator.Field(nameof(ZipCodeFilter.Option), ErrorMessages.ZipAssignmentOptionInvalid);
        }

        IReadOnlyList<string> states = [];
        IReadOnlyList<string> areaCodes = [];
        IReadOnlyList<string> counties = [];
        IReadOnlyList<string> cities = [];
        string? zipFrom = null;
        string? zipThru = null;
        if (option == ZipAssignmentOption.ZipCodeBlock)
        {
            zipFrom = ZipBound(country, filter.ZipFrom, "Zipcode From", nameof(ZipCodeFilter.ZipFrom), errors);
            zipThru = ZipBound(country, filter.ZipThru, "Zipcode Thru", nameof(ZipCodeFilter.ZipThru), errors);

            // Legacy 838 is checked for USA only (the Canadian codes are compared as entered, so a reversed block finds nothing).
            if (country == UnitedStates && zipFrom is not null && zipThru is not null && string.CompareOrdinal(zipFrom, zipThru) > 0)
            {
                errors.Add(nameof(ZipCodeFilter.ZipFrom), ErrorMessages.ZipAssignmentZipCodeRange);
            }
        }
        else
        {
            var stateCaption = StateCaption(country);
            states = Values(filter.States, 3, upper: true, stateCaption, nameof(ZipCodeFilter.States), MaxStates, errors);
            if (states.Count == 0)
            {
                errors.Add(nameof(ZipCodeFilter.States), Format(ErrorMessages.ZipAssignmentPleaseSelect, stateCaption));
            }
            else if (option != ZipAssignmentOption.State && states.Count > 1)
            {
                errors.Add(nameof(ZipCodeFilter.States), Format(ErrorMessages.ZipAssignmentSelectOne, stateCaption));
            }

            switch (option)
            {
                case ZipAssignmentOption.AreaCode:
                    areaCodes = RequiredValues(filter.AreaCodes, 3, upper: true, "Area Code", nameof(ZipCodeFilter.AreaCodes), errors);
                    break;
                case ZipAssignmentOption.County:
                    counties = RequiredValues(filter.Counties, 25, upper: false, "County", nameof(ZipCodeFilter.Counties), errors);
                    break;
                case ZipAssignmentOption.City:
                    cities = RequiredValues(filter.Cities, 35, upper: false, CityCaption(country), nameof(ZipCodeFilter.Cities), errors);
                    break;
            }
        }

        return errors.ToError() is { } invalid
            ? invalid
            : new ZipCodeCriteria(country, option, states, areaCodes, counties, cities, zipFrom, zipThru);
    }

    /// <summary>Zip codes without the separators of the mask, in upper case ("m5v 3l9" is "M5V3L9", "75001-" is "75001").</summary>
    internal static string NormalizeZip(string? zip) =>
        new string((zip ?? string.Empty).Where(c => c is not (' ' or '-')).ToArray()).Trim().ToUpperInvariant();

    internal static string CountryName(string country) => country == Canada ? "Canada" : "USA";

    private static string StateCaption(string country) => country == Canada ? "Province" : "State";

    private static string CityCaption(string country) => country == Canada ? "Municipality" : "City";

    private static string? CountryOf(string? country)
    {
        var code = country?.Trim().ToUpperInvariant();
        return code is UnitedStates or Canada ? code : null;
    }

    private static string? CountryOf(string? country, FieldErrors errors)
    {
        var code = CountryOf(country);
        if (code is null)
        {
            errors.Add(nameof(ZipCodeFilter.Country), ErrorMessages.ZipAssignmentCountryInvalid);
        }

        return code;
    }

    private static Error CountryError() => ObjectValidator.Field(nameof(ZipCodeFilter.Country), ErrorMessages.ZipAssignmentCountryInvalid);

    private static Error FormError(string message) => ObjectValidator.Field(string.Empty, message);

    private static string? StateOf(string? state, string? country, FieldErrors errors)
    {
        const string field = "State";
        var caption = country is null ? "State" : StateCaption(country);
        var code = state?.Trim().ToUpperInvariant() ?? string.Empty;
        if (code.Length == 0)
        {
            errors.Add(field, PhoneNumberRules.Required(caption));
            return null;
        }

        if (code.Length > 3)
        {
            errors.Add(field, PhoneNumberRules.TooLong(3));
            return null;
        }

        return code;
    }

    private static string? OptionOf(string country, string? option)
    {
        var options = country == UnitedStates ? UnitedStatesOptions : CanadaOptions;
        return options.FirstOrDefault(o => string.Equals(o, option?.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    private static string SortOf(string? sort) =>
        Sorts.FirstOrDefault(s => string.Equals(s, sort?.Trim(), StringComparison.OrdinalIgnoreCase)) ?? ZipCodeSort.Zip;

    private static int PageSizeOf(int pageSize) => Math.Clamp(pageSize, 1, PageRequest.MaxPageSize);

    /// <summary>The trimmed, distinct values of a list; too long values and too long lists are errors.</summary>
    private static IReadOnlyList<string> Values(
        IReadOnlyList<string>? values, int maxLength, bool upper, string caption, string field, int maxCount, FieldErrors errors)
    {
        var cleaned = (values ?? [])
            .Select(v => v?.Trim() ?? string.Empty)
            .Where(v => v.Length > 0)
            .Select(v => upper ? v.ToUpperInvariant() : v)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (cleaned.Any(v => v.Length > maxLength))
        {
            errors.Add(field, PhoneNumberRules.TooLong(maxLength));
        }

        if (cleaned.Count > maxCount)
        {
            errors.Add(field, Format(ErrorMessages.ZipAssignmentTooManyValues, maxCount, caption));
        }

        return cleaned;
    }

    private static IReadOnlyList<string> RequiredValues(
        IReadOnlyList<string>? values, int maxLength, bool upper, string caption, string field, FieldErrors errors)
    {
        var cleaned = Values(values, maxLength, upper, caption, field, MaxValues, errors);
        if (cleaned.Count == 0)
        {
            // Legacy 8030 with the caption of the list (Area Code, County, City, Municipality).
            errors.Add(field, Format(ErrorMessages.ZipAssignmentPleaseSelect, caption));
        }

        return cleaned;
    }

    /// <summary>A ZipCode From or Thru box: required (legacy 837), the zip mask of the country; USA keeps the 5-digit zip code.</summary>
    private static string? ZipBound(string country, string? text, string caption, string field, FieldErrors errors)
    {
        var value = NormalizeZip(text);
        if (value.Length == 0)
        {
            errors.Add(field, PhoneNumberRules.Required(caption));
            return null;
        }

        var mask = country == UnitedStates ? UnitedStatesZipMask : CanadaZipMask;
        if (!PhoneNumberRules.MatchesMask(value, mask))
        {
            errors.Add(field, Format(ErrorMessages.ZipAssignmentZipCodeFormat, caption, mask));
            return null;
        }

        return country == UnitedStates ? value[..5] : value;
    }

    /// <summary>The ticked rows of the Retrieve grid: at least one (Save is disabled without), at most <see cref="MaxSelection"/>.</summary>
    private static List<ZipCodeRow> ParseSelection(IReadOnlyList<ZipCodeSelection>? selection, string country, FieldErrors errors)
    {
        const string field = nameof(AssignZipCodesRequest.ZipCodes);
        var items = selection ?? [];
        if (items.Count == 0)
        {
            errors.Add(field, ErrorMessages.ZipAssignmentNothingSelected);
            return [];
        }

        if (items.Count > MaxSelection)
        {
            errors.Add(field, Format(ErrorMessages.ZipAssignmentTooManySelected, MaxSelection));
            return [];
        }

        if (country.Length == 0)
        {
            return [];
        }

        var rows = new List<ZipCodeRow>();
        foreach (var item in items)
        {
            if (ParseRow(item.Zip, item.State, item.Fips, country, field, errors) is { } row)
            {
                rows.Add(row with { EmployeeId = item.EmployeeId is > 0 ? item.EmployeeId : null });
            }
        }

        return rows.Distinct().ToList();
    }

    /// <summary>A zip code row of a grid: a zip code of the country with its state; USA rows have their fips, Canada rows none.</summary>
    private static ZipCodeRow? ParseRow(string? zip, string? state, string? fips, string country, string field, FieldErrors errors)
    {
        var zipCode = NormalizeZip(zip);
        var stateCode = state?.Trim().ToUpperInvariant() ?? string.Empty;
        var fipsCode = string.IsNullOrWhiteSpace(fips) ? null : fips.Trim();
        var valid = country == UnitedStates
            ? zipCode.Length == 5 && zipCode.All(char.IsAsciiDigit) && fipsCode is { Length: 5 } && fipsCode.All(char.IsAsciiDigit)
            : zipCode.Length == 6 && PhoneNumberRules.MatchesMask(zipCode, CanadaZipMask) && fipsCode is null;
        if (!valid || stateCode.Length is 0 or > 3)
        {
            errors.Add(field, Format(ErrorMessages.ZipAssignmentZipCodeNotFound, zip?.Trim() ?? string.Empty, state?.Trim() ?? string.Empty, CountryName(country)));
            return null;
        }

        return new ZipCodeRow(zipCode, stateCode, fipsCode, null);
    }

    /// <summary>The Unassigned Zip Code filter: "All Column" (no filter) or a column of the country, an operator and a value.</summary>
    private static UnassignedZipCriteria ParseUnassigned(string country, string? column, string? @operator, string? value, FieldErrors errors)
    {
        var name = column?.Trim();
        if (string.IsNullOrEmpty(name) || string.Equals(name, "all", StringComparison.OrdinalIgnoreCase))
        {
            return new UnassignedZipCriteria(country, null, null, null);
        }

        var columns = country == UnitedStates ? UnitedStatesColumns : CanadaColumns;
        var canonicalColumn = columns.FirstOrDefault(c => string.Equals(c, name, StringComparison.OrdinalIgnoreCase));
        if (canonicalColumn is null)
        {
            errors.Add("Column", ErrorMessages.ZipAssignmentFilterColumnInvalid);
        }

        var canonicalOperator = Operators.FirstOrDefault(o => string.Equals(o, @operator?.Trim(), StringComparison.OrdinalIgnoreCase));
        if (canonicalOperator is null)
        {
            errors.Add("Operator", ErrorMessages.ZipAssignmentFilterOperatorInvalid);
        }

        var text = value?.Trim() ?? string.Empty;
        if (text.Length == 0)
        {
            errors.Add("Value", PhoneNumberRules.Required("Value"));
        }
        else if (text.Length > MaxFilterValueLength)
        {
            errors.Add("Value", PhoneNumberRules.TooLong(MaxFilterValueLength));
        }
        else if (canonicalColumn == UnassignedZipColumn.Zone && !int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out _))
        {
            errors.Add("Value", ErrorMessages.ZipAssignmentZoneNumeric);
        }

        var normalized = canonicalColumn == UnassignedZipColumn.Zip ? NormalizeZip(text) : text.ToUpperInvariant();
        return new UnassignedZipCriteria(country, canonicalColumn, canonicalOperator, normalized);
    }

    private async Task<Error?> CheckTechnicianAsync(int employeeId, string field, CancellationToken ct) =>
        employeeId > 0 && (await queries.GetTechniciansAsync(null, [employeeId], ct)).Count > 0
            ? null
            : ObjectValidator.Field(field, Format(ErrorMessages.ZipAssignmentTechnicianInvalid, employeeId));

    private async Task<Result<ZipAssignmentSaveResult>> SaveAsync(string country, Func<CancellationToken, Task<ZipWriteOutcome>> write, CancellationToken ct)
    {
        ZipWriteOutcome outcome;
        try
        {
            outcome = await unitOfWork.ExecuteInTransactionAsync(write, ct: ct);
        }
        catch (Exception ex) when (ex is ConcurrencyConflictException or DuplicateKeyException)
        {
            // Legacy: "ConcurrencyError" and the PK_emp_zip key both showed the concurrency message (20001).
            return GenericErrors.ConcurrencyConflict;
        }
        catch (ReferenceConstraintException)
        {
            return GenericErrors.InvalidReference;
        }

        return outcome.Status switch
        {
            ZipWriteStatus.Done => new ZipAssignmentSaveResult(outcome.Added, outcome.Moved, 0),
            ZipWriteStatus.UnknownZipCode => ObjectValidator.Field(
                nameof(AssignZipCodesRequest.ZipCodes),
                Format(ErrorMessages.ZipAssignmentZipCodeNotFound, outcome.Zip ?? string.Empty, outcome.State ?? string.Empty, CountryName(country))),
            _ => GenericErrors.ConcurrencyConflict
        };
    }

    private static string Format(string message, params object?[] arguments) =>
        string.Format(CultureInfo.CurrentCulture, message, arguments);
}
