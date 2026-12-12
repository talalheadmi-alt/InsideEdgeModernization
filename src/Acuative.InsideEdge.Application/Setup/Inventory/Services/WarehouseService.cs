using System.Globalization;
using Acuative.InsideEdge.Application.Common.Resources;
using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Inventory.Contracts;
using Acuative.InsideEdge.Application.Setup.Inventory.Persistence;
using Acuative.InsideEdge.Domain.Common;
using Acuative.InsideEdge.Domain.Setup.Geography;
using Acuative.InsideEdge.Domain.Setup.Inventory;
using Acuative.InsideEdge.SharedKernel.Results;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Inventory.Services;

/// <summary>
/// Warehouses (legacy Warehouse screen and usp_i_u_save_warehouse). No delete: a warehouse is deactivated with ActiveInd.
/// Requests are normalised like the legacy save (upper case, trimmed, empty text and 0 ids as null), then the field
/// validators run, then the rules that read the database.
/// </summary>
public sealed class WarehouseService(
    IUnitOfWork unitOfWork,
    IReadRepository<Warehouse> reader,
    IValidator<CreateWarehouseRequest> createValidator,
    IValidator<UpdateWarehouseRequest> updateValidator,
    IWarehouseQueries queries)
    : GenericService<Warehouse, WarehouseDto, CreateWarehouseRequest, UpdateWarehouseRequest>(unitOfWork, reader, createValidator, updateValidator), IWarehouseService
{
    /// <summary>emp_emp_type.emp_type_cd a depot employee must have.</summary>
    public const string TechEmployeeType = "TECH";

    public override Task<Result<WarehouseDto>> CreateAsync(CreateWarehouseRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        Normalize(request, isCreate: true);
        return base.CreateAsync(request, ct);
    }

    public override Task<Result<WarehouseDto>> UpdateAsync(object[] key, UpdateWarehouseRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        Normalize(request, isCreate: false);
        return base.UpdateAsync(key, request, ct);
    }

    public async Task<Result<IReadOnlyList<SubWarehouseDto>>> GetSubWarehousesAsync(int whseId, CancellationToken ct = default)
    {
        if (await queries.FindWarehouseAsync(whseId, ct) is null)
        {
            return GenericErrors.NotFound;
        }

        return Result<IReadOnlyList<SubWarehouseDto>>.Success(await queries.GetSubWarehousesAsync(whseId, ct));
    }

    public Task<IReadOnlyList<ParentWarehouseOption>> GetParentWarehousesAsync(CancellationToken ct = default) =>
        queries.GetParentWarehousesAsync(ct);

    public Task<IReadOnlyList<WarehouseEmployeeOption>> GetEmployeesAsync(CancellationToken ct = default) =>
        queries.GetEmployeesAsync(ct);

    public Task<IReadOnlyList<WarehouseCountryOption>> GetCountriesAsync(CancellationToken ct = default) =>
        queries.GetCountriesAsync(ct);

    public Task<IReadOnlyList<WarehouseStateOption>> GetStatesAsync(string? country, CancellationToken ct = default) =>
        queries.GetStatesAsync(Upper(country), ct);

    protected override Task<Error?> ValidateCreateAsync(CreateWarehouseRequest request, CancellationToken ct) =>
        CheckRulesAsync(
            whseId: null,
            new Values(request.WhseCountry!, request.TestroomInd ?? ActiveFlag.No, request.DepotInd ?? ActiveFlag.No, request.EmpId, request.ParentWhseId),
            ct);

    protected override Task<Error?> ValidateUpdateAsync(Warehouse existing, UpdateWarehouseRequest request, CancellationToken ct) =>
        CheckRulesAsync(
            existing.WhseId,
            new Values(
                request.WhseCountry!,
                request.TestroomInd ?? existing.TestroomInd.Trim(),
                request.DepotInd ?? existing.DepotInd.Trim(),
                request.EmpId,
                request.ParentWhseId),
            ct);

    /// <summary>Legacy save normalisation. On create, missing flags get their defaults (active Y, test room and depot N).</summary>
    internal static void Normalize(IWarehouseRequest request, bool isCreate)
    {
        request.WhseLocation = Upper(request.WhseLocation);
        request.WhseDesc = Upper(request.WhseDesc);
        request.WhseAddr1 = Upper(request.WhseAddr1);
        request.WhseAddr2 = Upper(request.WhseAddr2);
        request.WhseCity = Upper(request.WhseCity);
        request.WhseState = Upper(request.WhseState);
        request.WhseCountry = Upper(request.WhseCountry);
        request.WhseZip = Clean(request.WhseZip);
        request.WhsePhoneNum = Clean(request.WhsePhoneNum);
        request.Comments = Clean(request.Comments);
        request.EmpId = request.EmpId is > 0 ? request.EmpId : null;
        request.ParentWhseId = request.ParentWhseId is > 0 ? request.ParentWhseId : null;
        request.ActiveInd = Upper(request.ActiveInd) ?? (isCreate ? ActiveFlag.Yes : null);
        request.TestroomInd = Upper(request.TestroomInd) ?? (isCreate ? ActiveFlag.No : null);
        request.DepotInd = Upper(request.DepotInd) ?? (isCreate ? ActiveFlag.No : null);
    }

    private async Task<Error?> CheckRulesAsync(int? whseId, Values values, CancellationToken ct)
    {
        var errors = new FieldErrors();
        var isDepot = values.DepotInd == ActiveFlag.Yes;
        var isTestRoom = values.TestroomInd == ActiveFlag.Yes;

        if (!await queries.IsActiveCountryAsync(values.Country, ct))
        {
            errors.Add(nameof(IWarehouseRequest.WhseCountry), ErrorMessages.CountryNotActive);
        }

        if (isDepot && isTestRoom)
        {
            errors.Add(nameof(IWarehouseRequest.TestroomInd), ErrorMessages.WarehouseDepotAndTestRoom);
        }

        EmployeeFacts? employee = null;
        if (values.EmpId is { } empId)
        {
            employee = await queries.FindEmployeeAsync(empId, ct);
            if (employee is null)
            {
                errors.Add(nameof(IWarehouseRequest.EmpId), ErrorMessages.EmployeeNotFound);
            }
        }

        if (isDepot)
        {
            if (values.EmpId is null)
            {
                errors.Add(nameof(IWarehouseRequest.EmpId), ErrorMessages.WarehouseDepotEmployeeRequired);
            }
            else if (employee is not null && !employee.TypeCodes.Contains(TechEmployeeType, StringComparer.OrdinalIgnoreCase))
            {
                errors.Add(nameof(IWarehouseRequest.EmpId), ErrorMessages.WarehouseDepotEmployeeNotTech);
            }

            if (values.ParentWhseId is not null)
            {
                errors.Add(nameof(IWarehouseRequest.ParentWhseId), ErrorMessages.WarehouseDepotHasParent);
            }
        }
        else if (employee is not null
                 && await queries.FindOtherNonDepotWarehouseAsync(employee.EmpId, whseId, ct) is { } assignedTo)
        {
            errors.Add(
                nameof(IWarehouseRequest.EmpId),
                string.Format(CultureInfo.CurrentCulture, ErrorMessages.WarehouseEmployeeAssigned, employee.EmpId, assignedTo));
        }

        var parentIsValid = false;
        if (values.ParentWhseId is { } parentId)
        {
            if (parentId == whseId)
            {
                errors.Add(nameof(IWarehouseRequest.ParentWhseId), ErrorMessages.WarehouseParentIsSelf);
            }
            else if (await queries.FindWarehouseAsync(parentId, ct) is not { } parent)
            {
                errors.Add(nameof(IWarehouseRequest.ParentWhseId), ErrorMessages.WarehouseParentNotFound);
            }
            else if (!parent.IsActiveParent)
            {
                errors.Add(nameof(IWarehouseRequest.ParentWhseId), ErrorMessages.WarehouseParentInvalid);
            }
            else
            {
                parentIsValid = true;
            }
        }

        if (isTestRoom && !isDepot)
        {
            if (values.ParentWhseId is null)
            {
                errors.Add(nameof(IWarehouseRequest.TestroomInd), ErrorMessages.WarehouseTestRoomParentRequired);
            }
            else if (parentIsValid && await queries.CountTestRoomsAsync(values.ParentWhseId.Value, whseId, ct) > 0)
            {
                errors.Add(nameof(IWarehouseRequest.TestroomInd), ErrorMessages.WarehouseTestRoomExists);
            }
        }

        return errors.ToError();
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string? Upper(string? value) => Clean(value)?.ToUpperInvariant();

    /// <summary>The values the rules check: the request, with the stored flags where an update leaves them out.</summary>
    private sealed record Values(string Country, string TestroomInd, string DepotInd, int? EmpId, int? ParentWhseId);
}
