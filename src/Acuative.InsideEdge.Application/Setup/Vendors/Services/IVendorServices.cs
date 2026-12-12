using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Setup.Inventory.Contracts;
using Acuative.InsideEdge.Application.Setup.Vendors.Contracts;
using Acuative.InsideEdge.Domain.Setup.Vendors;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.Application.Setup.Vendors.Services;

/// <summary>The Vendor screen (legacy menu "Vendor"): vendors and the dropdowns of its form.</summary>
public interface IVendorService : IGenericService<Vendor, VendorDto, CreateVendorRequest, UpdateVendorRequest>
{
    Task<IReadOnlyList<VendorCodeOption>> GetVendorTypesAsync(CancellationToken ct = default);

    Task<IReadOnlyList<VendorCodeOption>> GetTermsAsync(CancellationToken ct = default);

    Task<IReadOnlyList<WarehouseCountryOption>> GetCountriesAsync(CancellationToken ct = default);

    Task<IReadOnlyList<WarehouseStateOption>> GetStatesAsync(string? country, CancellationToken ct = default);

    /// <summary>Legacy search by Employee ID or Employee Last Name (first letters).</summary>
    Task<IReadOnlyList<VendorEmployeeMatch>> FindByEmployeeAsync(int? empId, string? lastName, CancellationToken ct = default);

    /// <summary>The signed-in user's sub-form permissions of the screen.</summary>
    Task<VendorOptions> GetOptionsAsync(CancellationToken ct = default);
}

/// <summary>The Vendor Employee popup (vndr_emp): the technicians of a vendor.</summary>
public interface IVendorEmployeeService
{
    Task<Result<IReadOnlyList<VendorEmployeeDto>>> GetAsync(int vndrId, CancellationToken ct = default);

    Task<IReadOnlyList<VendorEmployeeCandidate>> GetCandidatesAsync(CancellationToken ct = default);

    Task<Result<VendorEmployeeDto>> AddAsync(int vndrId, AddVendorEmployeeRequest request, CancellationToken ct = default);

    Task<Result> RemoveAsync(int vndrId, int empId, byte[]? rowVersion, CancellationToken ct = default);
}

/// <summary>The Vendor Contact popup (contact, vndr_contact and contact_phone_num), without the vendor resources (V-R).</summary>
public interface IVendorContactService
{
    Task<Result<IReadOnlyList<VendorContactSummary>>> GetAllAsync(int vndrId, CancellationToken ct = default);

    Task<Result<VendorContactDto>> GetAsync(int vndrId, int contactId, CancellationToken ct = default);

    Task<IReadOnlyList<ContactTypeOption>> GetContactTypesAsync(CancellationToken ct = default);

    Task<Result<VendorContactDto>> CreateAsync(int vndrId, SaveVendorContactRequest request, CancellationToken ct = default);

    Task<Result<VendorContactDto>> UpdateAsync(int vndrId, int contactId, SaveVendorContactRequest request, CancellationToken ct = default);

    Task<Result> DeleteAsync(int vndrId, int contactId, CancellationToken ct = default);
}
