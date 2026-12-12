using Acuative.InsideEdge.Application.Setup.Vendors.Contracts;

namespace Acuative.InsideEdge.Application.Setup.Vendors.Persistence;

/// <summary>The country columns the vendor and vendor contact save checks use (null masks accept any value).</summary>
public sealed record CountryMaskFacts(string CountryCode, string? ZipMask, string? PhoneMask, string? UsTerritoryInd, bool IsActive);

/// <summary>Read-only queries of the Vendor screen and its Vendor Employee and Vendor Contact popups.</summary>
public interface IVendorQueries
{
    Task<CountryMaskFacts?> FindCountryAsync(string country, CancellationToken ct = default);

    Task<IReadOnlyList<VendorCodeOption>> GetVendorTypesAsync(CancellationToken ct = default);

    Task<IReadOnlyList<VendorCodeOption>> GetTermsAsync(CancellationToken ct = default);

    /// <summary>All vendor types and terms codes with their descriptions (the list shows inactive ones too).</summary>
    Task<IReadOnlyDictionary<string, string>> GetVendorTypeNamesAsync(CancellationToken ct = default);

    Task<IReadOnlyDictionary<string, string>> GetTermsNamesAsync(CancellationToken ct = default);

    /// <summary>The vendor type code (trimmed), or null when the vendor does not exist.</summary>
    Task<string?> FindVendorTypeAsync(int vndrId, CancellationToken ct = default);

    Task<int> CountEmployeesAsync(int vndrId, CancellationToken ct = default);

    Task<IReadOnlyList<VendorEmployeeDto>> GetEmployeesAsync(int vndrId, CancellationToken ct = default);

    /// <summary>Active consultants of type TECH or TS, with the vendor they are assigned to (if any).</summary>
    Task<IReadOnlyList<VendorEmployeeCandidate>> GetEmployeeCandidatesAsync(CancellationToken ct = default);

    Task<bool> IsEligibleEmployeeAsync(int empId, CancellationToken ct = default);

    /// <summary>The vendor the employee is assigned to, or null.</summary>
    Task<int?> FindVendorOfEmployeeAsync(int empId, CancellationToken ct = default);

    /// <summary>Vendors of an employee id, or of employees whose last name starts with the text (at most 200 rows).</summary>
    Task<IReadOnlyList<VendorEmployeeMatch>> FindVendorsByEmployeeAsync(int? empId, string? lastNamePrefix, CancellationToken ct = default);

    Task<IReadOnlyList<VendorContactSummary>> GetContactsAsync(int vndrId, CancellationToken ct = default);

    /// <summary>The contact when it belongs to the vendor and is not a vendor resource (V-R); null otherwise.</summary>
    Task<VendorContactDto?> FindContactAsync(int vndrId, int contactId, CancellationToken ct = default);

    Task<IReadOnlyList<ContactTypeOption>> GetContactTypesAsync(CancellationToken ct = default);
}

/// <summary>Writes of the Vendor Employee and Vendor Contact popups (legacy usp_vendor_i_u_vndr_emp, usp_vendor_i_u_vendor_contacts, usp_contact_phone_num).</summary>
public interface IVendorStore
{
    Task InsertEmployeeAsync(int vndrId, int empId, int userId, CancellationToken ct = default);

    /// <summary>Deletes the assignment when its curr_timestamp still matches; throws ConcurrencyConflictException otherwise.</summary>
    Task DeleteEmployeeAsync(int vndrId, int empId, byte[] rowVersion, CancellationToken ct = default);

    /// <summary>Inserts the contact and its vndr_contact row; returns the new contact_id.</summary>
    Task<int> InsertContactAsync(int vndrId, VendorContactValues values, int userId, CancellationToken ct = default);

    /// <summary>Updates the contact when its curr_timestamp still matches; throws ConcurrencyConflictException otherwise.</summary>
    Task UpdateContactAsync(int contactId, VendorContactValues values, byte[] rowVersion, int userId, CancellationToken ct = default);

    /// <summary>
    /// Deletes the vndr_contact row, the phone numbers and the contact. Returns false when a purchase order uses the
    /// contact (legacy "Not Deleted"), and then deletes nothing.
    /// </summary>
    Task<bool> DeleteContactAsync(int vndrId, int contactId, CancellationToken ct = default);

    /// <summary>Applies the phone list of a contact: deletes the numbers left out, updates (matching curr_timestamp) and inserts.</summary>
    Task SavePhonesAsync(int contactId, IReadOnlyList<VendorContactPhoneValues> phones, int userId, CancellationToken ct = default);
}
