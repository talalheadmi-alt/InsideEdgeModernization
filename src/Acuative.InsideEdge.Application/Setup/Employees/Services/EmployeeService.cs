using System.Globalization;
using Acuative.InsideEdge.Application.Common.Exceptions;
using Acuative.InsideEdge.Application.Common.Resources;
using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Identity.Models;
using Acuative.InsideEdge.Application.Interfaces.Identity;
using Acuative.InsideEdge.Application.Interfaces.Notifications;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.AutomatedReports.Services;
using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using Acuative.InsideEdge.Application.Setup.Employees.Persistence;
using Acuative.InsideEdge.Application.Setup.Inventory.Contracts;
using Acuative.InsideEdge.Application.Setup.Inventory.Persistence;
using Acuative.InsideEdge.Application.Setup.Shared;
using Acuative.InsideEdge.Domain.Common;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.SharedKernel.Results;
using FluentValidation;
using Microsoft.Extensions.Logging;

namespace Acuative.InsideEdge.Application.Setup.Employees.Services;

/// <summary>
/// Employees (legacy Employee\EmployeeProfile.cs, EmployeeComponent and usp_employee_i_u_employee_profile).
/// Search: Employee_Search by Employee ID, or by the start of the last name, first name or LAN ID, paged on the server.
/// Save (ValidateEmployee): Last Name, First Name, Employee Type, Employment Type, Office and Country are required, Hire
/// Date too for a new employee; text boxes are upper case; the employment type fits the employee type and the Consultant
/// setting; Region and Dispatch Zone are required when the employee type says so; the zip fills the country mask; the
/// e-mail lists are comma separated addresses; the LAN ID is not used by another active employee; the Term Date is not
/// before the Hire Date; a new employee with the name of an existing one needs a confirmation (10006). A change of the
/// employee type, hire date, term date, consultant, active or employment type needs a reason code, which writes the
/// emp_chg history row. The address fields follow the field-level permission "empAddressControl". A new employee gets a
/// temporary password by e-mail (legacy CreatePasswordAndEmail), through the portal's forgot-password path.
/// Codes that are stored but no longer active are kept when they do not change.
/// </summary>
public sealed class EmployeeService(
    IUnitOfWork unitOfWork,
    IEmployeeQueries queries,
    IEmployeeStore store,
    IEmployeeSearchQueries employeeSearch,
    IWarehouseQueries addresses,
    IValidator<CreateEmployeeRequest> createValidator,
    IValidator<UpdateEmployeeRequest> updateValidator,
    IPermissionService permissions,
    ICurrentUser currentUser,
    IEmployeeAccountRepository accounts,
    IPasswordGenerator passwordGenerator,
    IPasswordCipher passwordCipher,
    IEmailSender emailSender,
    ILogger<EmployeeService> logger) : IEmployeeService
{
    /// <summary>Conflict code of a new employee whose name exists (legacy message 10006).</summary>
    public const string SameNameCode = "employee.same_name";

    public const int MaxPageSize = 200;

    public const int MaxSearchLength = 50;

    public const int ReportsToRows = 50;

    public const int ZipMaxLength = 9;

    public async Task<Result<PagedResult<EmployeeListItemDto>>> SearchAsync(EmployeeSearchRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var errors = new FieldErrors();
        if (request.EmployeeId is <= 0)
        {
            errors.Add(nameof(EmployeeSearchRequest.EmployeeId), ErrorMessages.EmployeeIdInvalid);
        }

        var lastName = SearchText(errors, nameof(EmployeeSearchRequest.LastName), request.LastName);
        var firstName = SearchText(errors, nameof(EmployeeSearchRequest.FirstName), request.FirstName);
        var lanId = SearchText(errors, nameof(EmployeeSearchRequest.LanId), request.LanId);

        string? sortBy = null;
        if (!string.IsNullOrWhiteSpace(request.SortBy))
        {
            sortBy = EmployeeListSort.Keys.FirstOrDefault(k => string.Equals(k, request.SortBy.Trim(), StringComparison.OrdinalIgnoreCase));
            if (sortBy is null)
            {
                errors.Add(nameof(EmployeeSearchRequest.SortBy), ErrorMessages.EmployeeSortInvalid);
            }
        }

        if (errors.ToError() is { } invalid)
        {
            return invalid;
        }

        var filter = new EmployeeListFilter(request.EmployeeId, lastName, firstName, lanId, request.ActiveOnly);
        return await queries.SearchAsync(
            filter, sortBy, sortBy is not null && request.Descending, Math.Max(1, request.Page), Math.Clamp(request.PageSize, 1, MaxPageSize), ct);
    }

    public async Task<Result<EmployeeDto>> GetAsync(int employeeId, CancellationToken ct = default)
    {
        var employee = employeeId > 0 ? await queries.FindAsync(employeeId, ct) : null;
        return employee is null ? GenericErrors.NotFound : employee;
    }

    public async Task<Result<EmployeeCreatedDto>> CreateAsync(CreateEmployeeRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (currentUser.EmployeeId is not { } userId)
        {
            return AuthErrors.NotAuthenticated;
        }

        if ((await createValidator.ValidateAsync(request, ct)).ToError() is { } invalid)
        {
            return invalid;
        }

        var errors = new FieldErrors();
        var values = await CheckAsync(request, stored: null, addressEditable: true, errors, ct);
        if (errors.ToError() is { } rejected)
        {
            return rejected;
        }

        // ValidateEmployee: an employee with the same name exists (message 10006); the user confirms a different person.
        if (!request.AllowSameName && await queries.NameExistsAsync(values.LastName, values.FirstName, ct))
        {
            return Error.Conflict(SameNameCode, Format(ErrorMessages.EmployeeSameName, values.FirstName, values.LastName));
        }

        values = values with { ShipToHoldIndicator = Flag(request.ShipToHoldIndicator, ActiveFlag.No) };

        EmployeeSaveOutcome outcome;
        try
        {
            outcome = await unitOfWork.ExecuteInTransactionAsync(token => store.SaveAsync(values, userId, token), ct: ct);
        }
        catch (ReferenceConstraintException)
        {
            return GenericErrors.InvalidReference;
        }

        var (emailedTo, notice) = await SendNewAccountPasswordAsync(outcome.EmployeeId, ct);
        var saved = await queries.FindAsync(outcome.EmployeeId, ct);
        return saved is null ? GenericErrors.NotFound : new EmployeeCreatedDto(saved, outcome.WarehouseId ?? saved.WarehouseId, emailedTo, notice);
    }

    public async Task<Result<EmployeeDto>> UpdateAsync(int employeeId, UpdateEmployeeRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (currentUser.EmployeeId is not { } userId)
        {
            return AuthErrors.NotAuthenticated;
        }

        if ((await updateValidator.ValidateAsync(request, ct)).ToError() is { } invalid)
        {
            return invalid;
        }

        if (request.RowVersion is not { Length: > 0 })
        {
            return GenericErrors.RowVersionRequired;
        }

        var stored = employeeId > 0 ? await queries.FindAsync(employeeId, ct) : null;
        if (stored is null)
        {
            return GenericErrors.NotFound;
        }

        var addressEditable = await AddressLevelAsync(userId, ct) == PermissionLevel.Update;
        var errors = new FieldErrors();
        var values = await CheckAsync(request, stored, addressEditable, errors, ct);
        var (reasonCode, reasonComments) = await CheckReasonAsync(request, stored, values, errors, ct);
        if (errors.ToError() is { } rejected)
        {
            return rejected;
        }

        values = values with
        {
            EmployeeId = employeeId,
            WarehouseId = stored.WarehouseId,
            RowVersion = request.RowVersion,
            ReasonCode = reasonCode,
            ReasonComments = reasonComments,
            ShipToHoldIndicator = Flag(stored.ShipToHoldIndicator, ActiveFlag.No),
            GpsEnabled = stored.TruckGpsEnabled ?? false
        };

        try
        {
            await unitOfWork.ExecuteInTransactionAsync(token => store.SaveAsync(values, userId, token), ct: ct);
        }
        catch (ConcurrencyConflictException)
        {
            return GenericErrors.ConcurrencyConflict;
        }
        catch (ReferenceConstraintException)
        {
            return GenericErrors.InvalidReference;
        }

        var saved = await queries.FindAsync(employeeId, ct);
        return saved is null ? GenericErrors.NotFound : saved;
    }

    public async Task<Result<IReadOnlyList<EmployeeHistoryDto>>> GetHistoryAsync(int employeeId, CancellationToken ct = default)
    {
        if (employeeId <= 0 || !await queries.ExistsAsync(employeeId, ct))
        {
            return GenericErrors.NotFound;
        }

        return Result<IReadOnlyList<EmployeeHistoryDto>>.Success(await queries.GetHistoryAsync(employeeId, ct));
    }

    public async Task<EmployeeOptions> GetOptionsAsync(CancellationToken ct = default) =>
        new((currentUser.EmployeeId is { } userId ? await AddressLevelAsync(userId, ct) : PermissionLevel.None).ToString());

    public Task<IReadOnlyList<EmployeeTypeLookup>> GetEmployeeTypesAsync(CancellationToken ct = default) => queries.GetEmployeeTypesAsync(ct);

    public Task<IReadOnlyList<EmploymentTypeLookup>> GetEmploymentTypesAsync(CancellationToken ct = default) => queries.GetEmploymentTypesAsync(ct);

    public Task<IReadOnlyList<EmployeeCodeOption>> GetTitlesAsync(CancellationToken ct = default) => queries.GetTitlesAsync(ct);

    public Task<IReadOnlyList<EmployeeCodeOption>> GetDepartmentsAsync(CancellationToken ct = default) => queries.GetDepartmentsAsync(ct);

    public Task<IReadOnlyList<EmployeeCodeOption>> GetOfficesAsync(CancellationToken ct = default) => queries.GetOfficesAsync(ct);

    public Task<IReadOnlyList<RegionOption>> GetRegionsAsync(CancellationToken ct = default) => employeeSearch.GetRegionsAsync(ct);

    public Task<IReadOnlyList<DispatchZoneOption>> GetDispatchZonesAsync(CancellationToken ct = default) => employeeSearch.GetDispatchZonesAsync(ct);

    public Task<IReadOnlyList<EmployeeCodeOption>> GetGpsSourcesAsync(CancellationToken ct = default) => queries.GetGpsSourcesAsync(ct);

    public Task<IReadOnlyList<EmployeeReasonOption>> GetReasonCodesAsync(CancellationToken ct = default) => queries.GetReasonCodesAsync(ct);

    public Task<IReadOnlyList<WarehouseCountryOption>> GetCountriesAsync(CancellationToken ct = default) => addresses.GetCountriesAsync(ct);

    public Task<IReadOnlyList<WarehouseStateOption>> GetStatesAsync(string? country, CancellationToken ct = default) =>
        addresses.GetStatesAsync(string.IsNullOrWhiteSpace(country) ? null : country.Trim().ToUpperInvariant(), ct);

    public Task<IReadOnlyList<EmployeeReportsToOption>> SearchReportsToAsync(string? search, CancellationToken ct = default)
    {
        var text = search?.Trim();
        if (string.IsNullOrEmpty(text))
        {
            return queries.SearchReportsToAsync(null, null, null, ReportsToRows, ct);
        }

        if (int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var employeeId))
        {
            return queries.SearchReportsToAsync(employeeId, null, null, ReportsToRows, ct);
        }

        var comma = text.IndexOf(',', StringComparison.Ordinal);
        var last = Truncate((comma < 0 ? text : text[..comma]).Trim(), 30);
        var first = comma < 0 ? null : Truncate(text[(comma + 1)..].Trim(), 30);
        return queries.SearchReportsToAsync(null, last.Length == 0 ? null : last, string.IsNullOrEmpty(first) ? null : first, ReportsToRows, ct);
    }

    /// <summary>
    /// The legacy field-level permission of the address control: the operation "empAddressControl" of the menu when the
    /// user's roles have it (never more than the form level), otherwise the form level.
    /// </summary>
    private async Task<PermissionLevel> AddressLevelAsync(int userId, CancellationToken ct)
    {
        var form = await permissions.GetFormLevelAsync(userId, LegacyMenus.Employee, ct);
        var operations = (await permissions.GetAsync(userId, ct)).Operations
            .Where(o => EmployeeRules.Same(o.MenuName, LegacyMenus.Employee) && EmployeeRules.Same(o.OperationName, LegacyMenus.EmployeeAddressOperation))
            .ToList();
        if (operations.Count == 0)
        {
            return form;
        }

        var level = operations.Max(o => o.Level);
        return level < form ? level : form;
    }

    /// <summary>The database checks of ValidateEmployee; the values are normalised like the legacy save.</summary>
    private async Task<EmployeeSaveValues> CheckAsync(
        EmployeeRequest request, EmployeeDto? stored, bool addressEditable, FieldErrors errors, CancellationToken ct)
    {
        var typeCode = Upper(request.EmployeeTypeCode) ?? string.Empty;
        var employmentCode = Upper(request.EmploymentTypeCode);
        var consultant = Flag(request.ConsultantIndicator, ActiveFlag.No);
        var active = Flag(request.ActiveIndicator, ActiveFlag.Yes);

        var type = (await queries.GetEmployeeTypesAsync(ct)).FirstOrDefault(t => EmployeeRules.Same(t.Code, typeCode));
        if (type is null && !EmployeeRules.Same(typeCode, stored?.EmployeeTypeCode))
        {
            errors.Add(nameof(EmployeeRequest.EmployeeTypeCode), ErrorMessages.LookupValueInvalid);
        }

        var employment = (await queries.GetEmploymentTypesAsync(ct)).FirstOrDefault(t => EmployeeRules.Same(t.Code, employmentCode));
        var keepsEmployment = stored is not null
            && EmployeeRules.Same(employmentCode, stored.EmploymentTypeCode)
            && EmployeeRules.Same(consultant, stored.ConsultantIndicator)
            && EmployeeRules.Same(typeCode, stored.EmployeeTypeCode);
        if (!keepsEmployment)
        {
            if (employment is null)
            {
                errors.Add(nameof(EmployeeRequest.EmploymentTypeCode), ErrorMessages.LookupValueInvalid);
            }
            else if (!EmployeeRules.EmploymentTypeFits(employment, typeCode, consultant))
            {
                errors.Add(nameof(EmployeeRequest.EmploymentTypeCode), ErrorMessages.EmployeeEmploymentTypeMismatch);
            }
        }

        var titleCode = Upper(request.TitleCode);
        CheckCode(errors, nameof(EmployeeRequest.TitleCode), titleCode, stored?.TitleCode, titleCode is null ? [] : await queries.GetTitlesAsync(ct));
        var departmentId = Upper(request.DepartmentId);
        CheckCode(errors, nameof(EmployeeRequest.DepartmentId), departmentId, stored?.DepartmentId, departmentId is null ? [] : await queries.GetDepartmentsAsync(ct));
        var officeCode = Upper(request.OfficeCode) ?? string.Empty;
        CheckCode(errors, nameof(EmployeeRequest.OfficeCode), officeCode, stored?.OfficeCode, await queries.GetOfficesAsync(ct));

        await CheckZonesAsync(request, stored, type, errors, ct);

        var reportsTo = request.ReportsTo is > 0 ? request.ReportsTo : null;
        if (reportsTo is not null && reportsTo != stored?.ReportsTo
            && (await queries.SearchReportsToAsync(reportsTo, null, null, 1, ct)).Count == 0)
        {
            errors.Add(nameof(EmployeeRequest.ReportsTo), ErrorMessages.LookupValueInvalid);
        }

        var gpsSource = Upper(request.GpsSourceCode) ?? EmployeeRules.NoGpsSource;
        if (!EmployeeRules.Same(gpsSource, stored?.GpsSourceCode))
        {
            if ((await queries.GetGpsSourcesAsync(ct)).All(g => !EmployeeRules.Same(g.Code, gpsSource)))
            {
                errors.Add(nameof(EmployeeRequest.GpsSourceCode), ErrorMessages.LookupValueInvalid);
            }
            else if (EmployeeRules.Same(gpsSource, EmployeeRules.VehicleGpsSource) && stored?.AssignedTruckNumber is not > 0)
            {
                errors.Add(nameof(EmployeeRequest.GpsSourceCode), ErrorMessages.EmployeeGpsVehicleNeedsTruck);
            }
        }

        var address = addressEditable || stored is null
            ? await CheckAddressAsync(request, stored, errors, ct)
            : new Address(stored.Country?.Trim() ?? string.Empty, stored.State?.Trim(), stored.City?.Trim(), stored.Zip?.Trim());

        var email = Clean(request.Email);
        CheckEmails(errors, nameof(EmployeeRequest.Email), email);

        // The legacy Payroll Email box shows only for employment types with payroll_email_ind Y; a hidden box keeps its value.
        var payrollShown = employment is not null && EmployeeRules.Same(employment.PayrollEmailIndicator, ActiveFlag.Yes);
        var payrollEmail = payrollShown ? Clean(request.PayrollEmail) : stored?.PayrollEmail?.Trim();
        if (payrollShown)
        {
            CheckEmails(errors, nameof(EmployeeRequest.PayrollEmail), payrollEmail);
        }

        var lanId = Upper(request.LanId);
        if (lanId is not null && await queries.FindLanIdConflictAsync(stored?.EmployeeId ?? 0, lanId, ct) is { } conflict)
        {
            errors.Add(nameof(EmployeeRequest.LanId), Format(ErrorMessages.EmployeeLanIdInUse, lanId, $"{conflict.EmployeeId} - {conflict.Name}"));
        }

        // A date of the same day keeps the stored time (usp_employee_i_u_employee_profile stores the time of a termination today).
        var hireDate = SameDay(request.HireDate, stored?.HireDate) ? stored!.HireDate : request.HireDate?.Date;
        var termDate = SameDay(request.TermDate, stored?.TermDate) ? stored!.TermDate : request.TermDate?.Date;
        if (hireDate is not null && termDate is not null && termDate.Value.Date < hireDate.Value.Date)
        {
            errors.Add(nameof(EmployeeRequest.TermDate), ErrorMessages.EmployeeTermBeforeHire);
        }

        return new EmployeeSaveValues
        {
            LastName = Upper(request.LastName) ?? string.Empty,
            FirstName = Upper(request.FirstName) ?? string.Empty,
            EmployeeTypeCode = typeCode,
            EmploymentTypeCode = employmentCode,
            TitleCode = titleCode,
            DepartmentId = departmentId,
            ReportsTo = reportsTo,
            OfficeCode = officeCode,
            Region = request.Region,
            DispatchZone = request.DispatchZone,
            Company = Upper(request.Company),
            Address1 = Upper(request.Address1),
            Address2 = Upper(request.Address2),
            City = address.City,
            State = address.State,
            Zip = address.Zip,
            Country = address.Country,
            Email = email,
            PayrollEmail = payrollEmail,
            LanId = lanId,
            PayrollId = Clean(request.PayrollId),
            HireDate = hireDate,
            TermDate = termDate,
            ActiveIndicator = active,
            ConsultantIndicator = consultant,
            Comments = Clean(request.Comments),
            GpsSourceCode = gpsSource
        };
    }

    /// <summary>Region and Dispatch Zone: required when the employee type says so (zone_req_ind, dispatch_zone_req_ind), active when changed.</summary>
    private async Task CheckZonesAsync(EmployeeRequest request, EmployeeDto? stored, EmployeeTypeLookup? type, FieldErrors errors, CancellationToken ct)
    {
        if (request.Region is null)
        {
            if (EmployeeRules.Same(type?.ZoneRequiredIndicator, ActiveFlag.Yes))
            {
                errors.Add(nameof(EmployeeRequest.Region), PhoneNumberRules.Required("Region"));
            }
        }
        else if (request.Region != stored?.Region && (await employeeSearch.GetRegionsAsync(ct)).All(r => r.Region != request.Region))
        {
            errors.Add(nameof(EmployeeRequest.Region), ErrorMessages.LookupValueInvalid);
        }

        if (request.DispatchZone is null)
        {
            if (EmployeeRules.Same(type?.DispatchZoneRequiredIndicator, ActiveFlag.Yes))
            {
                errors.Add(nameof(EmployeeRequest.DispatchZone), PhoneNumberRules.Required("Dispatch Zone"));
            }
        }
        else if (request.DispatchZone != stored?.DispatchZone
                 && (await employeeSearch.GetDispatchZonesAsync(ct)).All(z => z.DispatchZone != request.DispatchZone))
        {
            errors.Add(nameof(EmployeeRequest.DispatchZone), ErrorMessages.LookupValueInvalid);
        }
    }

    /// <summary>The legacy address control: an active country, a state of the country, and a zip that fills the country mask.</summary>
    private async Task<Address> CheckAddressAsync(EmployeeRequest request, EmployeeDto? stored, FieldErrors errors, CancellationToken ct)
    {
        var countryCode = Upper(request.Country) ?? string.Empty;
        var state = Upper(request.State);
        var city = Upper(request.City);
        var countryChanged = !EmployeeRules.Same(countryCode, stored?.Country);

        var country = (await addresses.GetCountriesAsync(ct)).FirstOrDefault(c => EmployeeRules.Same(c.CountryCode, countryCode));
        if (country is null && countryChanged)
        {
            errors.Add(nameof(EmployeeRequest.Country), ErrorMessages.CountryNotActive);
        }

        if (state is not null && (countryChanged || !EmployeeRules.Same(state, stored?.State)))
        {
            var states = await addresses.GetStatesAsync(countryCode, ct);
            if (states.Count > 0 && states.All(s => !EmployeeRules.Same(s.StateCode, state)))
            {
                errors.Add(nameof(EmployeeRequest.State), ErrorMessages.LookupValueInvalid);
            }
        }

        var zip = Upper(MaskRules.RemoveLiterals(Clean(request.Zip), country?.ZipMask));
        if (zip is { Length: > ZipMaxLength })
        {
            errors.Add(nameof(EmployeeRequest.Zip), PhoneNumberRules.TooLong(ZipMaxLength));
        }
        else if (zip is not null && country is not null && (countryChanged || !EmployeeRules.Same(zip, stored?.Zip))
                 && !MaskRules.Matches(zip, country.ZipMask))
        {
            errors.Add(nameof(EmployeeRequest.Zip), Format(ErrorMessages.ZipCodeInvalid, country.ZipMask?.Trim()));
        }

        return new Address(countryCode, state, city, zip);
    }

    /// <summary>Legacy SaveAll: the reason code of a tracked change (comments when the reason requires them). Null when nothing tracked changed.</summary>
    private async Task<(string? Code, string? Comments)> CheckReasonAsync(
        UpdateEmployeeRequest request, EmployeeDto stored, EmployeeSaveValues values, FieldErrors errors, CancellationToken ct)
    {
        var changes = EmployeeRules.ChangesNeedingReason(stored, values);
        if (changes.Count == 0)
        {
            return (null, null);
        }

        var code = Upper(request.ReasonCode);
        var comments = Clean(request.ReasonComments);
        if (code is null)
        {
            errors.Add(nameof(UpdateEmployeeRequest.ReasonCode), Format(ErrorMessages.EmployeeReasonRequired, string.Join(", ", changes)));
            return (null, comments);
        }

        var reason = (await queries.GetReasonCodesAsync(ct)).FirstOrDefault(r => EmployeeRules.Same(r.Code, code));
        if (reason is null)
        {
            errors.Add(nameof(UpdateEmployeeRequest.ReasonCode), ErrorMessages.LookupValueInvalid);
        }
        else if (EmployeeRules.Same(reason.CommentsRequiredIndicator, ActiveFlag.Yes) && comments is null)
        {
            errors.Add(nameof(UpdateEmployeeRequest.ReasonComments), ErrorMessages.EmployeeReasonCommentsRequired);
        }

        return (code, comments);
    }

    /// <summary>
    /// Legacy CreatePasswordAndEmail: a temporary password for a new active employee with an e-mail address, stored
    /// encrypted like Forgot Password and mailed. The password is never returned or logged.
    /// </summary>
    private async Task<(string? EmailedTo, string? Notice)> SendNewAccountPasswordAsync(int employeeId, CancellationToken ct)
    {
        try
        {
            var account = await accounts.FindActiveByIdAsync(employeeId, ct);
            if (account is null || string.IsNullOrWhiteSpace(account.Email))
            {
                return (null, ErrorMessages.EmployeePasswordNotSent);
            }

            var temporaryPassword = passwordGenerator.GenerateTemporaryPassword();
            var cipher = passwordCipher.Encrypt(temporaryPassword);
            var lifetime = EmployeeRules.NewAccountPasswordLifetime;
            var updated = await unitOfWork.ExecuteInTransactionAsync(
                token => accounts.UpdatePasswordAsync(LegacyPasswordUpdate.ForgotPassword, employeeId, cipher, lifetime, token), ct: ct);
            if (!updated)
            {
                return (null, ErrorMessages.EmployeePasswordNotSent);
            }

            logger.LogInformation("A temporary password was set for the new employee {EmployeeId}.", employeeId);
            await emailSender.SendAsync(TemporaryPasswordEmail.Build(account.Email.Trim(), account.DisplayName, temporaryPassword, lifetime), ct);
            return (account.Email.Trim(), null);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // The employee is saved; the password can be reset later.
            logger.LogError(ex, "The temporary password of the new employee {EmployeeId} could not be sent.", employeeId);
            return (null, ErrorMessages.PasswordResetEmailFailed);
        }
    }

    /// <summary>A stored code that does not change is kept even when it is no longer active (the legacy combo would clear it).</summary>
    private static void CheckCode(FieldErrors errors, string field, string? code, string? storedCode, IReadOnlyList<EmployeeCodeOption> options)
    {
        if (code is not null && !EmployeeRules.Same(code, storedCode) && options.All(o => !EmployeeRules.Same(o.Code, code)))
        {
            errors.Add(field, ErrorMessages.LookupValueInvalid);
        }
    }

    private static void CheckEmails(FieldErrors errors, string field, string? list)
    {
        if (list is not null && list.Split(',').Select(a => a.Trim()).Any(a => a.Length > 0 && !AutomatedReportChecks.IsEmail(a)))
        {
            errors.Add(field, ErrorMessages.EmployeeEmailInvalid);
        }
    }

    private static string? SearchText(FieldErrors errors, string field, string? value)
    {
        var text = Clean(value);
        if (text is { Length: > MaxSearchLength })
        {
            errors.Add(field, PhoneNumberRules.TooLong(MaxSearchLength));
        }

        return text;
    }

    private static bool SameDay(DateTime? requested, DateTime? stored) =>
        requested is not null && stored is not null && requested.Value.Date == stored.Value.Date;

    private static string Flag(string? value, string fallback)
    {
        var text = Clean(value)?.ToUpperInvariant();
        return text is ActiveFlag.Yes or ActiveFlag.No ? text : fallback;
    }

    private static string Truncate(string value, int length) => value.Length <= length ? value : value[..length];

    private static string Format(string message, params object?[] arguments) => string.Format(CultureInfo.CurrentCulture, message, arguments);

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string? Upper(string? value) => Clean(value)?.ToUpperInvariant();

    private sealed record Address(string Country, string? State, string? City, string? Zip);
}
