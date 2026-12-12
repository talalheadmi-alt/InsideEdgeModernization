using System.Globalization;
using Acuative.InsideEdge.Application.Common.Resources;
using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Interfaces.Identity;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.AutomatedReports.Services;
using Acuative.InsideEdge.Application.Setup.Inventory.Contracts;
using Acuative.InsideEdge.Application.Setup.Inventory.Persistence;
using Acuative.InsideEdge.Application.Setup.Shared;
using Acuative.InsideEdge.Application.Setup.Vendors.Contracts;
using Acuative.InsideEdge.Application.Setup.Vendors.Persistence;
using Acuative.InsideEdge.Domain.Common;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.Domain.Setup.Vendors;
using Acuative.InsideEdge.SharedKernel.Results;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Vendors.Services;

/// <summary>
/// Vendors (legacy Vendor\Vendor.cs, VendorComponent and usp_vendor_i_u_vendor_details). No delete: a vendor is
/// deactivated with ActiveInd. Requests are normalised like the legacy screen (upper-case text boxes, trimmed values,
/// empty text as null, the masked zip, phone and federal tax ID without their separators, Active checked on a new
/// record), then the field validators run, then the save checks of btnSave_Click: an active type, terms code and
/// country, the zip and phone filling the masks of the country, valid e-mail addresses (comma separated), and no
/// Product Only type while employees are assigned (legacy message 816). Entered Date is the server date of the insert
/// and never changes; the phone extension is not on the screen and stays as stored.
/// </summary>
public sealed class VendorService(
    IUnitOfWork unitOfWork,
    IReadRepository<Vendor> reader,
    IValidator<CreateVendorRequest> createValidator,
    IValidator<UpdateVendorRequest> updateValidator,
    IVendorQueries queries,
    IWarehouseQueries addressQueries,
    IPermissionService permissions,
    ICurrentUser currentUser,
    TimeProvider timeProvider)
    : GenericService<Vendor, VendorDto, CreateVendorRequest, UpdateVendorRequest>(unitOfWork, reader, createValidator, updateValidator), IVendorService
{
    public const int MaxLastNameSearch = 30;

    public override async Task<Result<VendorDto>> CreateAsync(CreateVendorRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        await NormalizeAsync(request, isCreate: true, ct);
        return await base.CreateAsync(request, ct);
    }

    public override async Task<Result<VendorDto>> UpdateAsync(object[] key, UpdateVendorRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        await NormalizeAsync(request, isCreate: false, ct);
        return await base.UpdateAsync(key, request, ct);
    }

    public Task<IReadOnlyList<VendorCodeOption>> GetVendorTypesAsync(CancellationToken ct = default) => queries.GetVendorTypesAsync(ct);

    public Task<IReadOnlyList<VendorCodeOption>> GetTermsAsync(CancellationToken ct = default) => queries.GetTermsAsync(ct);

    public Task<IReadOnlyList<WarehouseCountryOption>> GetCountriesAsync(CancellationToken ct = default) => addressQueries.GetCountriesAsync(ct);

    public Task<IReadOnlyList<WarehouseStateOption>> GetStatesAsync(string? country, CancellationToken ct = default) =>
        addressQueries.GetStatesAsync(Upper(country), ct);

    public async Task<IReadOnlyList<VendorEmployeeMatch>> FindByEmployeeAsync(int? empId, string? lastName, CancellationToken ct = default)
    {
        var prefix = Clean(lastName);
        if (prefix is { Length: > MaxLastNameSearch })
        {
            prefix = prefix[..MaxLastNameSearch];
        }

        if (empId is not > 0 && prefix is null)
        {
            return [];
        }

        return await queries.FindVendorsByEmployeeAsync(empId is > 0 ? empId : null, empId is > 0 ? null : prefix, ct);
    }

    public async Task<VendorOptions> GetOptionsAsync(CancellationToken ct = default)
    {
        if (currentUser.EmployeeId is not { } employeeId)
        {
            return new VendorOptions(nameof(PermissionLevel.None), nameof(PermissionLevel.None));
        }

        var employees = await permissions.GetOperationLevelAsync(employeeId, LegacyMenus.Vendor, LegacyMenus.VendorEmployeeOperation, ct);
        var contacts = await permissions.GetOperationLevelAsync(employeeId, LegacyMenus.Vendor, LegacyMenus.VendorContactOperation, ct);
        return new VendorOptions(employees.ToString(), contacts.ToString());
    }

    protected override Task<Error?> ValidateCreateAsync(CreateVendorRequest request, CancellationToken ct) =>
        CheckAsync(request, existing: null, ct);

    protected override Task<Error?> ValidateUpdateAsync(Vendor existing, UpdateVendorRequest request, CancellationToken ct) =>
        CheckAsync(request, existing, ct);

    /// <summary>Legacy AddVendor: "Entered Date" is the server date of the new record.</summary>
    protected override Task<Error?> OnCreatingAsync(Vendor entity, CreateVendorRequest request, CancellationToken ct)
    {
        entity.EnteredDt = timeProvider.GetLocalNow().Date;
        return Task.FromResult<Error?>(null);
    }

    /// <summary>Legacy save normalisation. On create a missing ActiveInd is 'Y' (the check box is checked on a new record).</summary>
    internal static void Normalize(IVendorRequest request, string? zipMask, string? phoneMask, bool isCreate)
    {
        request.VndrName = Upper(request.VndrName);
        request.VndrTypeCd = Upper(request.VndrTypeCd);
        request.TermsCd = Upper(request.TermsCd);
        request.VndrAddr1 = Upper(request.VndrAddr1);
        request.VndrAddr2 = Upper(request.VndrAddr2);
        request.VndrCity = Upper(request.VndrCity);
        request.VndrState = Upper(request.VndrState);
        request.VndrCountry = Upper(request.VndrCountry);
        request.VndrZip = Upper(MaskRules.RemoveLiterals(Clean(request.VndrZip), zipMask));
        request.VndrPhoneNum = MaskRules.NormalizePhone(Clean(request.VndrPhoneNum), phoneMask);
        request.VndrCustId = Upper(request.VndrCustId);
        request.AcctngVndrCd = Upper(request.AcctngVndrCd);
        request.FedTaxId = Clean(Clean(request.FedTaxId)?.Replace("-", string.Empty, StringComparison.Ordinal));
        request.VndrWebAddr = Clean(request.VndrWebAddr);
        request.VndrEmail = Clean(request.VndrEmail);
        request.VndrOrdEmail = Clean(request.VndrOrdEmail);
        request.ActiveInd = Upper(request.ActiveInd) ?? (isCreate ? ActiveFlag.Yes : null);
    }

    private async Task NormalizeAsync(IVendorRequest request, bool isCreate, CancellationToken ct)
    {
        var country = Upper(request.VndrCountry);
        var facts = country is null ? null : await queries.FindCountryAsync(country, ct);
        Normalize(request, facts?.ZipMask, facts?.PhoneMask, isCreate);
    }

    private async Task<Error?> CheckAsync(IVendorRequest request, Vendor? existing, CancellationToken ct)
    {
        var errors = new FieldErrors();
        var type = request.VndrTypeCd!;
        if (!Unchanged(existing?.VndrTypeCd, type) && !(await queries.GetVendorTypesAsync(ct)).Any(t => Same(t.Code, type)))
        {
            errors.Add(nameof(IVendorRequest.VndrTypeCd), ErrorMessages.VendorTypeNotActive);
        }

        if (!Unchanged(existing?.TermsCd, request.TermsCd) && !(await queries.GetTermsAsync(ct)).Any(t => Same(t.Code, request.TermsCd)))
        {
            errors.Add(nameof(IVendorRequest.TermsCd), ErrorMessages.TermsNotActive);
        }

        var country = await queries.FindCountryAsync(request.VndrCountry!, ct);
        if (country is null || (!country.IsActive && !Unchanged(existing?.VndrCountry, request.VndrCountry)))
        {
            errors.Add(nameof(IVendorRequest.VndrCountry), ErrorMessages.CountryNotActive);
        }
        else
        {
            if (!MaskRules.Matches(request.VndrZip, country.ZipMask))
            {
                errors.Add(nameof(IVendorRequest.VndrZip), Format(ErrorMessages.ZipCodeInvalid, country.ZipMask));
            }

            if (!MaskRules.Matches(request.VndrPhoneNum, country.PhoneMask))
            {
                errors.Add(nameof(IVendorRequest.VndrPhoneNum), Format(ErrorMessages.PhoneNumberInvalid, country.PhoneMask));
            }
        }

        CheckEmails(errors, nameof(IVendorRequest.VndrEmail), request.VndrEmail);
        CheckEmails(errors, nameof(IVendorRequest.VndrOrdEmail), request.VndrOrdEmail);

        if (existing is not null && Same(type, VendorText.ProductOnlyType) && await queries.CountEmployeesAsync(existing.VndrId, ct) > 0)
        {
            errors.Add(nameof(IVendorRequest.VndrTypeCd), ErrorMessages.VendorProductOnlyHasEmployees);
        }

        return errors.ToError();
    }

    /// <summary>Legacy validateEmail: every non-empty item of the comma separated list is a valid address.</summary>
    internal static void CheckEmails(FieldErrors errors, string field, string? list)
    {
        foreach (var address in SplitEmails(list))
        {
            if (!AutomatedReportChecks.IsEmail(address))
            {
                errors.Add(field, Format(ErrorMessages.InvalidEmailAddress, address));
            }
        }
    }

    internal static IEnumerable<string> SplitEmails(string? list) =>
        (list ?? string.Empty).Split(VendorText.EmailSeparator, StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

    private static bool Unchanged(string? stored, string? value) => stored is not null && Same(stored, value);

    private static bool Same(string? left, string? right) =>
        string.Equals(left?.Trim(), right?.Trim(), StringComparison.OrdinalIgnoreCase);

    private static string Format(string message, string? argument) =>
        string.Format(CultureInfo.CurrentCulture, message, argument?.Trim());

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string? Upper(string? value) => Clean(value)?.ToUpperInvariant();
}
