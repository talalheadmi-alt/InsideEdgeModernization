using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Acuative.InsideEdge.Application.Common.Resources;

namespace Acuative.InsideEdge.Application.Setup.Vendors.Contracts;

/// <summary>One vendor. [NotMapped] properties are display values filled by the read repository.</summary>
public sealed class VendorDto
{
    public int VndrId { get; set; }

    public string VndrName { get; set; } = string.Empty;

    public string? VndrAddr1 { get; set; }

    public string? VndrAddr2 { get; set; }

    public string? VndrCity { get; set; }

    public string? VndrState { get; set; }

    public string? VndrZip { get; set; }

    public string VndrCountry { get; set; } = string.Empty;

    public string VndrPhoneNum { get; set; } = string.Empty;

    public string? VndrPhoneExt { get; set; }

    public string ActiveInd { get; set; } = string.Empty;

    public string TermsCd { get; set; } = string.Empty;

    public DateTime EnteredDt { get; set; }

    public string? VndrEmail { get; set; }

    public string? VndrOrdEmail { get; set; }

    public string? AcctngVndrCd { get; set; }

    public string VndrTypeCd { get; set; } = string.Empty;

    public string? VndrCustId { get; set; }

    public string? VndrWebAddr { get; set; }

    public string? FedTaxId { get; set; }

    public int LastUpdateUserId { get; set; }

    public DateTime LastUpdateDt { get; set; }

    public byte[] RowVersion { get; set; } = [];

    /// <summary>Description of <see cref="VndrTypeCd"/>.</summary>
    [NotMapped]
    public string? VndrTypeDesc { get; set; }

    /// <summary>Description of <see cref="TermsCd"/>.</summary>
    [NotMapped]
    public string? TermsCdDesc { get; set; }

    /// <summary>"{emp_id} - {Last}, {First}" of <see cref="LastUpdateUserId"/> (only the id when the employee is unknown).</summary>
    [NotMapped]
    public string? LastUpdateUserName { get; set; }
}

/// <summary>The fields create and update of a vendor share (normalisation and the save checks use them).</summary>
public interface IVendorRequest
{
    string? VndrName { get; set; }

    string? VndrTypeCd { get; set; }

    string? TermsCd { get; set; }

    string? VndrAddr1 { get; set; }

    string? VndrAddr2 { get; set; }

    string? VndrCity { get; set; }

    string? VndrState { get; set; }

    string? VndrZip { get; set; }

    string? VndrCountry { get; set; }

    string? VndrPhoneNum { get; set; }

    string? VndrCustId { get; set; }

    string? AcctngVndrCd { get; set; }

    string? FedTaxId { get; set; }

    string? VndrWebAddr { get; set; }

    string? VndrEmail { get; set; }

    string? VndrOrdEmail { get; set; }

    string? ActiveInd { get; set; }
}

public static class VendorText
{
    /// <summary>Legacy masked text box "##-#######": digits (the separator is not stored).</summary>
    public const string FedTaxIdPattern = "^[0-9 ]*$";

    /// <summary>vndr_type 'P' (Product Only): the legacy screen hides Vendor Employee and refuses the type while employees are assigned.</summary>
    public const string ProductOnlyType = "P";

    /// <summary>Separator of the two e-mail lists (the legacy EmailPopup uses ',').</summary>
    public const char EmailSeparator = ',';
}

/// <summary>New vendor. The id is an identity column; Entered Date is the server date. Text is trimmed and upper-cased like the legacy screen.</summary>
public sealed class CreateVendorRequest : IVendorRequest
{
    [Required, StringLength(30)]
    public string? VndrName { get; set; }

    [Required, StringLength(2)]
    public string? VndrTypeCd { get; set; }

    [Required, StringLength(10)]
    public string? TermsCd { get; set; }

    [StringLength(100)]
    public string? VndrAddr1 { get; set; }

    [StringLength(100)]
    public string? VndrAddr2 { get; set; }

    [StringLength(35)]
    public string? VndrCity { get; set; }

    [StringLength(3)]
    public string? VndrState { get; set; }

    [Required, StringLength(9)]
    public string? VndrZip { get; set; }

    [Required, StringLength(3)]
    public string? VndrCountry { get; set; }

    [Required, StringLength(20)]
    public string? VndrPhoneNum { get; set; }

    [StringLength(30)]
    public string? VndrCustId { get; set; }

    [StringLength(8)]
    public string? AcctngVndrCd { get; set; }

    [StringLength(9)]
    [RegularExpression(VendorText.FedTaxIdPattern, ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.FederalTaxIdInvalid))]
    public string? FedTaxId { get; set; }

    [StringLength(50)]
    public string? VndrWebAddr { get; set; }

    [StringLength(200)]
    public string? VndrEmail { get; set; }

    [StringLength(200)]
    public string? VndrOrdEmail { get; set; }

    [StringLength(1), RegularExpression("^[YN]$", ErrorMessage = "Use Y or N.")]
    public string? ActiveInd { get; set; }
}

/// <summary>Changes to a vendor (the id is in the route). Send the rowVersion you read.</summary>
public sealed class UpdateVendorRequest : IVendorRequest
{
    [Required, StringLength(30)]
    public string? VndrName { get; set; }

    [Required, StringLength(2)]
    public string? VndrTypeCd { get; set; }

    [Required, StringLength(10)]
    public string? TermsCd { get; set; }

    [StringLength(100)]
    public string? VndrAddr1 { get; set; }

    [StringLength(100)]
    public string? VndrAddr2 { get; set; }

    [StringLength(35)]
    public string? VndrCity { get; set; }

    [StringLength(3)]
    public string? VndrState { get; set; }

    [Required, StringLength(9)]
    public string? VndrZip { get; set; }

    [Required, StringLength(3)]
    public string? VndrCountry { get; set; }

    [Required, StringLength(20)]
    public string? VndrPhoneNum { get; set; }

    [StringLength(30)]
    public string? VndrCustId { get; set; }

    [StringLength(8)]
    public string? AcctngVndrCd { get; set; }

    [StringLength(9)]
    [RegularExpression(VendorText.FedTaxIdPattern, ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.FederalTaxIdInvalid))]
    public string? FedTaxId { get; set; }

    [StringLength(50)]
    public string? VndrWebAddr { get; set; }

    [StringLength(200)]
    public string? VndrEmail { get; set; }

    [StringLength(200)]
    public string? VndrOrdEmail { get; set; }

    [StringLength(1), RegularExpression("^[YN]$", ErrorMessage = "Use Y or N.")]
    public string? ActiveInd { get; set; }

    [Required]
    public byte[]? RowVersion { get; set; }
}

/// <summary>An active vendor type (vndr_type) or terms code (terms_of_billing) of the dropdowns.</summary>
public sealed record VendorCodeOption(string Code, string Description);

/// <summary>
/// What the user may do on the Vendor screen besides View/Update: the legacy sub-form permissions "Vendor Employee" and
/// "Vendor Contact" (Update, View or None).
/// </summary>
public sealed record VendorOptions(string EmployeePermission, string ContactPermission);

/// <summary>A vendor found by one of its employees (legacy search by Employee ID or Employee Last Name).</summary>
public sealed record VendorEmployeeMatch(int VndrId, string VndrName, int EmpId, string? EmpLastName, string? EmpFirstName);

/// <summary>An employee assigned to a vendor (vndr_emp).</summary>
public sealed record VendorEmployeeDto(
    int VndrId,
    int EmpId,
    string? EmpLastName,
    string? EmpFirstName,
    string? EmpTypeCd,
    int LastUpdateUserId,
    DateTime LastUpdateDt,
    string? LastUpdateUserName,
    byte[] RowVersion);

/// <summary>An employee that can be assigned: active consultant of type TECH or TS (legacy STR_VNDR_ALLEMP).</summary>
public sealed record VendorEmployeeCandidate(int EmpId, string? EmpLastName, string? EmpFirstName, string? EmpTypeCd, int? VndrId);

public sealed class AddVendorEmployeeRequest
{
    [Required]
    public int? EmpId { get; set; }
}

/// <summary>A vendor contact of the summary grid (contact types other than V-R, the vendor resources).</summary>
public sealed record VendorContactSummary(
    int ContactId,
    string? ContactFirstName,
    string? ContactLastName,
    string? TitleDesc,
    string? VndrUserId,
    string ContactTypeCd,
    string? ContactTypeDesc,
    string? ContactEmailAddr,
    string? ContactEmailAddrExternal,
    string? PrimaryPhone,
    string ActiveInd);

/// <summary>A phone number of a contact (contact_phone_num). Types P (Primary), P2 (Primary 2) and F (Fax).</summary>
public sealed class VendorContactPhoneDto
{
    public int ContactPhoneNumId { get; set; }

    public string ContactPhoneTypeInd { get; set; } = string.Empty;

    public string ContactPhoneNum { get; set; } = string.Empty;

    public string? ContactPhoneExt { get; set; }

    public byte[] RowVersion { get; set; } = [];
}

/// <summary>One vendor contact with its phone numbers.</summary>
public sealed class VendorContactDto
{
    public int ContactId { get; set; }

    public int VndrId { get; set; }

    public string? ContactFirstName { get; set; }

    public string? ContactLastName { get; set; }

    public string ContactTypeCd { get; set; } = string.Empty;

    public string? TitleDesc { get; set; }

    public string? VndrUserId { get; set; }

    public string? ContactEmailAddr { get; set; }

    public string? ContactEmailAddrExternal { get; set; }

    public string? ContactAddr1 { get; set; }

    public string? ContactAddr2 { get; set; }

    public string? ContactCity { get; set; }

    public string? ContactState { get; set; }

    public string? ContactZip { get; set; }

    public string ContactCountry { get; set; } = string.Empty;

    public string ActiveInd { get; set; } = string.Empty;

    public int LastUpdateUserId { get; set; }

    public DateTime LastUpdateDt { get; set; }

    public string? LastUpdateUserName { get; set; }

    public byte[] RowVersion { get; set; } = [];

    public IReadOnlyList<VendorContactPhoneDto> Phones { get; set; } = [];
}

/// <summary>A phone row of a contact save: an id of 0 is a new number; existing numbers send the rowVersion they read.</summary>
public sealed class VendorContactPhoneRequest
{
    public int ContactPhoneNumId { get; set; }

    public string? ContactPhoneTypeInd { get; set; }

    public string? ContactPhoneNum { get; set; }

    public string? ContactPhoneExt { get; set; }

    public byte[]? RowVersion { get; set; }
}

/// <summary>
/// A vendor contact and its complete phone list (numbers left out are deleted, like the legacy grid). Updates send the
/// contact's rowVersion.
/// </summary>
public sealed class SaveVendorContactRequest
{
    public string? ContactFirstName { get; set; }

    public string? ContactLastName { get; set; }

    public string? ContactTypeCd { get; set; }

    public string? TitleDesc { get; set; }

    public string? VndrUserId { get; set; }

    public string? ContactEmailAddr { get; set; }

    public string? ContactEmailAddrExternal { get; set; }

    public string? ContactAddr1 { get; set; }

    public string? ContactAddr2 { get; set; }

    public string? ContactCity { get; set; }

    public string? ContactState { get; set; }

    public string? ContactZip { get; set; }

    public string? ContactCountry { get; set; }

    public string? ActiveInd { get; set; }

    public byte[]? RowVersion { get; set; }

    public IReadOnlyList<VendorContactPhoneRequest>? Phones { get; set; }
}

/// <summary>Validated values of a contact save (the store writes them as they are).</summary>
public sealed record VendorContactValues(
    string FirstName,
    string LastName,
    string ContactTypeCd,
    string? TitleDesc,
    string? VndrUserId,
    string? EmailAddr,
    string? EmailAddrExternal,
    string? Addr1,
    string? Addr2,
    string? City,
    string? State,
    string? Zip,
    string Country,
    string ActiveInd);

/// <summary>Validated phone row of a contact save.</summary>
public sealed record VendorContactPhoneValues(int ContactPhoneNumId, string TypeInd, string Number, string? Extension, byte[]? RowVersion);

/// <summary>A contact type of the vendor contact dropdown (active, without the order contact types).</summary>
public sealed record ContactTypeOption(string Code, string Description);
