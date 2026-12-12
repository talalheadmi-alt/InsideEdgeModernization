using System.Globalization;
using Acuative.InsideEdge.Application.Common.Exceptions;
using Acuative.InsideEdge.Application.Common.Resources;
using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Identity.Profile;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using Acuative.InsideEdge.Application.Setup.Employees.Persistence;
using Acuative.InsideEdge.Application.Setup.Shared;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.Application.Setup.Employees.Services;

/// <summary>
/// Employee Phone Numbers (legacy Employee\EmpPhone.cs and usp_employee_i_u_emp_phone). The legacy grid is edited and
/// saved as a whole; here every add, change and delete is saved on its own, with the same rules:
/// a phone type and a number are required, the number fills the phone mask of the employee country and is stored with
/// digits only for the United States, Canada and US territories, an employee has at most one number of each type, the
/// priority is 0 to 255, and a change matches the row version that was read. The number and extension lengths are those
/// of the profile page (<see cref="ProfileService"/>), which edits the same rows. Audit columns are set by the EF
/// audit interceptor.
/// </summary>
public sealed class EmployeePhoneService(
    IUnitOfWork unitOfWork,
    IEmployeePhoneQueries queries,
    IEmployeeSearchQueries employeeSearch,
    IEmployeePhoneRepository phones) : IEmployeePhoneService
{
    public const string TypeCodeField = nameof(IEmployeePhoneRequest.TypeCode);
    public const string NumberField = nameof(IEmployeePhoneRequest.Number);
    public const string ExtensionField = nameof(IEmployeePhoneRequest.Extension);
    public const string CarrierField = nameof(IEmployeePhoneRequest.CarrierId);
    public const string PriorityField = nameof(IEmployeePhoneRequest.Priority);

    public const int MaxPageSize = 200;

    public async Task<IReadOnlyList<EmployeeSearchResult>> SearchByLastNameAsync(string? lastName, CancellationToken ct = default) =>
        string.IsNullOrWhiteSpace(lastName) ? [] : await employeeSearch.SearchByLastNameAsync(lastName.Trim(), ct);

    public async Task<Result<PagedResult<EmployeePhoneEmployeeDto>>> GetEmployeesAsync(
        int? employeeId, string? employeeTypeCode, int? region, bool activeOnly, int page, int pageSize, CancellationToken ct = default)
    {
        if (employeeId is <= 0)
        {
            return ObjectValidator.Field(nameof(EmployeePhoneEmployeeFilter.EmployeeId), ErrorMessages.LoginActivityEmployeeInvalid);
        }

        var filter = new EmployeePhoneEmployeeFilter(
            employeeId,
            string.IsNullOrWhiteSpace(employeeTypeCode) ? null : employeeTypeCode.Trim().ToUpperInvariant(),
            region,
            activeOnly);
        return await queries.GetEmployeesAsync(filter, Math.Max(1, page), Math.Clamp(pageSize, 1, MaxPageSize), ct);
    }

    public async Task<Result<EmployeePhonesDto>> GetPhonesAsync(int employeeId, CancellationToken ct = default)
    {
        var employee = await queries.FindEmployeeAsync(employeeId, ct);
        if (employee is null)
        {
            return GenericErrors.NotFound;
        }

        return new EmployeePhonesDto(employee, await queries.GetPhonesAsync(employeeId, ct));
    }

    public async Task<Result<EmployeePhoneDto>> CreateAsync(int employeeId, CreateEmployeePhoneRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var employee = await queries.FindEmployeeAsync(employeeId, ct);
        if (employee is null)
        {
            return GenericErrors.NotFound;
        }

        var checkedValues = await CheckAsync(employee, request, excludePhoneId: null, ct);
        if (checkedValues.Error is not null)
        {
            return checkedValues.Error;
        }

        StagedEmployeePhone staged;
        try
        {
            staged = await unitOfWork.ExecuteInTransactionAsync(
                async token =>
                {
                    var added = await phones.StageAddAsync(employeeId, checkedValues.Values!, token);
                    await unitOfWork.SaveChangesAsync(token);
                    return added;
                },
                ct: ct);
        }
        catch (ReferenceConstraintException)
        {
            return GenericErrors.InvalidReference;
        }

        var saved = await queries.FindPhoneAsync(staged.PhoneId, ct);
        return saved is null ? GenericErrors.NotFound : saved;
    }

    public async Task<Result<EmployeePhoneDto>> UpdateAsync(int employeeId, int phoneId, UpdateEmployeePhoneRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var employee = await queries.FindEmployeeAsync(employeeId, ct);
        var existing = employee is null ? null : await queries.FindPhoneAsync(phoneId, ct);
        if (employee is null || existing is null || existing.EmployeeId != employeeId)
        {
            return GenericErrors.NotFound;
        }

        if (request.RowVersion is not { Length: > 0 })
        {
            return GenericErrors.RowVersionRequired;
        }

        var checkedValues = await CheckAsync(employee, request, phoneId, ct);
        if (checkedValues.Error is not null)
        {
            return checkedValues.Error;
        }

        try
        {
            var found = await unitOfWork.ExecuteInTransactionAsync(
                async token =>
                {
                    var staged = await phones.StageUpdateAsync(employeeId, phoneId, checkedValues.Values!, request.RowVersion, token);
                    if (staged)
                    {
                        await unitOfWork.SaveChangesAsync(token);
                    }

                    return staged;
                },
                ct: ct);
            if (!found)
            {
                return GenericErrors.NotFound;
            }
        }
        catch (ConcurrencyConflictException)
        {
            return GenericErrors.ConcurrencyConflict;
        }
        catch (ReferenceConstraintException)
        {
            return GenericErrors.InvalidReference;
        }

        var saved = await queries.FindPhoneAsync(phoneId, ct);
        return saved is null ? GenericErrors.NotFound : saved;
    }

    public async Task<Result> DeleteAsync(int employeeId, int phoneId, CancellationToken ct = default)
    {
        var existing = await queries.FindPhoneAsync(phoneId, ct);
        if (existing is null || existing.EmployeeId != employeeId)
        {
            return GenericErrors.NotFound;
        }

        var found = await unitOfWork.ExecuteInTransactionAsync(
            async token =>
            {
                var staged = await phones.StageDeleteAsync(employeeId, phoneId, token);
                if (staged)
                {
                    await unitOfWork.SaveChangesAsync(token);
                }

                return staged;
            },
            ct: ct);

        return found ? Result.Success() : GenericErrors.NotFound;
    }

    public Task<IReadOnlyList<EmployeeTypeOption>> GetEmployeeTypesAsync(CancellationToken ct = default) => employeeSearch.GetEmployeeTypesAsync(ct);

    public Task<IReadOnlyList<RegionOption>> GetRegionsAsync(CancellationToken ct = default) => employeeSearch.GetRegionsAsync(ct);

    public Task<IReadOnlyList<EmployeePhoneTypeOption>> GetPhoneTypesAsync(CancellationToken ct = default) => queries.GetPhoneTypesAsync(ct);

    public Task<IReadOnlyList<PhoneCarrierOption>> GetCarriersAsync(CancellationToken ct = default) => queries.GetCarriersAsync(ct);

    /// <summary>The legacy row validation plus the database checks; the values are normalised like the legacy Save.</summary>
    private async Task<CheckedPhone> CheckAsync(EmployeePhoneEmployeeDto employee, IEmployeePhoneRequest request, int? excludePhoneId, CancellationToken ct)
    {
        var errors = new FieldErrors();

        var typeCode = request.TypeCode?.Trim().ToUpperInvariant() ?? string.Empty;
        if (typeCode.Length == 0)
        {
            errors.Add(TypeCodeField, PhoneNumberRules.Required("Phone Type"));
        }
        else if (typeCode.Length > 3 || (await queries.GetPhoneTypesAsync(ct)).All(t => !string.Equals(t.Code.Trim(), typeCode, StringComparison.OrdinalIgnoreCase)))
        {
            errors.Add(TypeCodeField, ErrorMessages.PhoneTypeInvalid);
        }
        else if (await queries.HasPhoneOfTypeAsync(employee.EmployeeId, typeCode, excludePhoneId, ct))
        {
            errors.Add(TypeCodeField, ErrorMessages.PhoneTypeDuplicate);
        }

        var entered = request.Number?.Trim() ?? string.Empty;
        var number = string.Empty;
        if (entered.Length == 0)
        {
            errors.Add(NumberField, PhoneNumberRules.Required("Phone Number"));
        }
        else if (!PhoneNumberRules.MatchesMask(entered, employee.PhoneMask))
        {
            errors.Add(NumberField, string.Format(CultureInfo.CurrentCulture, ErrorMessages.PhoneNumberInvalid, employee.PhoneMask?.Trim()));
        }
        else
        {
            number = PhoneNumberRules.Normalize(entered, employee.Country, employee.UsTerritoryIndicator);
            if (number.Length == 0)
            {
                errors.Add(NumberField, PhoneNumberRules.Required("Phone Number"));
            }
            else if (number.Length > ProfileService.NumberMaxLength)
            {
                errors.Add(NumberField, PhoneNumberRules.TooLong(ProfileService.NumberMaxLength));
            }
        }

        var extension = string.IsNullOrWhiteSpace(request.Extension) ? null : request.Extension.Trim();
        if (extension is { Length: > ProfileService.ExtensionMaxLength })
        {
            errors.Add(ExtensionField, PhoneNumberRules.TooLong(ProfileService.ExtensionMaxLength));
        }

        // A carrier id of 0 is "no carrier" (usp_employee_i_u_emp_phone: udf_SET_NULL_INT).
        int? carrierId = request.CarrierId is > 0 ? request.CarrierId : null;
        if (carrierId is not null && (await queries.GetCarriersAsync(ct)).All(c => c.CarrierId != carrierId))
        {
            errors.Add(CarrierField, ErrorMessages.PhoneCarrierNotFound);
        }

        if (request.Priority is < 0 or > byte.MaxValue)
        {
            errors.Add(PriorityField, ErrorMessages.PhonePriorityRange);
        }

        return errors.ToError() is { } invalid
            ? new CheckedPhone(null, invalid)
            : new CheckedPhone(new EmployeePhoneValues(typeCode, number, extension, carrierId, (byte?)request.Priority), null);
    }

    private sealed record CheckedPhone(EmployeePhoneValues? Values, Error? Error);
}
