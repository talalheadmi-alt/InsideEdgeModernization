using System.Globalization;
using Acuative.InsideEdge.Application.Common.Exceptions;
using Acuative.InsideEdge.Application.Common.Resources;
using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Interfaces.Identity;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Shared;
using Acuative.InsideEdge.Application.Setup.Vendors.Contracts;
using Acuative.InsideEdge.Application.Setup.Vendors.Persistence;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.Application.Setup.Vendors.Services;

/// <summary>
/// The Vendor Employee popup (legacy Vendor\Vendor_Employee.cs and usp_vendor_i_u_vndr_emp). Employees come from the
/// legacy list of active consultants of type TECH or TS; an employee belongs to one vendor only (legacy message 845)
/// and once per vendor (817). Product Only vendors (type P) have no employees: the legacy screen hides the button.
/// Removing an assignment matches its curr_timestamp. The legacy grid also let the employee id of a row be overwritten;
/// here that is a remove and an add.
/// </summary>
public sealed class VendorEmployeeService(
    IUnitOfWork unitOfWork,
    IVendorQueries queries,
    IVendorStore store,
    ICurrentUser currentUser) : IVendorEmployeeService
{
    public async Task<Result<IReadOnlyList<VendorEmployeeDto>>> GetAsync(int vndrId, CancellationToken ct = default)
    {
        if (await queries.FindVendorTypeAsync(vndrId, ct) is null)
        {
            return GenericErrors.NotFound;
        }

        return Result<IReadOnlyList<VendorEmployeeDto>>.Success(await queries.GetEmployeesAsync(vndrId, ct));
    }

    public Task<IReadOnlyList<VendorEmployeeCandidate>> GetCandidatesAsync(CancellationToken ct = default) =>
        queries.GetEmployeeCandidatesAsync(ct);

    public async Task<Result<VendorEmployeeDto>> AddAsync(int vndrId, AddVendorEmployeeRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (currentUser.EmployeeId is not { } userId)
        {
            return AuthErrors.NotAuthenticated;
        }

        var type = await queries.FindVendorTypeAsync(vndrId, ct);
        if (type is null)
        {
            return GenericErrors.NotFound;
        }

        const string field = nameof(AddVendorEmployeeRequest.EmpId);
        if (request.EmpId is not { } empId || empId <= 0)
        {
            return ObjectValidator.Field(field, PhoneNumberRules.Required("Employee"));
        }

        if (string.Equals(type, VendorText.ProductOnlyType, StringComparison.OrdinalIgnoreCase))
        {
            return ObjectValidator.Field(field, ErrorMessages.VendorProductOnlyNoEmployees);
        }

        if (!await queries.IsEligibleEmployeeAsync(empId, ct))
        {
            return ObjectValidator.Field(field, Format(ErrorMessages.VendorEmployeeNotEligible, empId));
        }

        if (await queries.FindVendorOfEmployeeAsync(empId, ct) is { } assigned)
        {
            return assigned == vndrId
                ? ObjectValidator.Field(field, Format(ErrorMessages.VendorEmployeeAlreadyAssigned, empId))
                : ObjectValidator.Field(field, Format(ErrorMessages.VendorEmployeeAssignedElsewhere, empId, assigned));
        }

        try
        {
            await unitOfWork.ExecuteInTransactionAsync(token => store.InsertEmployeeAsync(vndrId, empId, userId, token), ct: ct);
        }
        catch (DuplicateKeyException)
        {
            return ObjectValidator.Field(field, Format(ErrorMessages.VendorEmployeeAlreadyAssigned, empId));
        }
        catch (ReferenceConstraintException)
        {
            return GenericErrors.InvalidReference;
        }

        var saved = (await queries.GetEmployeesAsync(vndrId, ct)).FirstOrDefault(e => e.EmpId == empId);
        return saved is null ? GenericErrors.NotFound : saved;
    }

    public async Task<Result> RemoveAsync(int vndrId, int empId, byte[]? rowVersion, CancellationToken ct = default)
    {
        if (rowVersion is not { Length: > 0 })
        {
            return GenericErrors.RowVersionRequired;
        }

        if (!(await queries.GetEmployeesAsync(vndrId, ct)).Any(e => e.EmpId == empId))
        {
            return GenericErrors.NotFound;
        }

        try
        {
            await unitOfWork.ExecuteInTransactionAsync(token => store.DeleteEmployeeAsync(vndrId, empId, rowVersion, token), ct: ct);
        }
        catch (ConcurrencyConflictException)
        {
            return GenericErrors.ConcurrencyConflict;
        }

        return Result.Success();
    }

    private static string Format(string message, params object[] arguments) =>
        string.Format(CultureInfo.CurrentCulture, message, arguments);
}
