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
using Acuative.InsideEdge.Domain.Common;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.Application.Setup.Vendors.Services;

/// <summary>
/// The Vendor Contact popup (legacy CommonScreens\ContactScreen.cs in VendorContact mode, usp_vendor_i_u_vendor_contacts
/// and usp_contact_phone_num). The list leaves out the vendor resources (type V-R), like STR_VENDOR_CONTACT.
/// ValidateForSave: first and last name and an active contact type are required (not the order types O-*), the country
/// is required and active, a zip is optional but fills the zip mask when entered, the e-mail lists are comma separated
/// valid addresses, and every phone row has a type (P, P2 or F, each once) and a number that fills the phone mask; the
/// number is stored with digits only for the US, Canada and US territories. Text boxes are upper case except the e-mail
/// addresses. A change matches curr_timestamp. Delete is refused while a purchase order uses the contact (legacy 824).
/// </summary>
public sealed class VendorContactService(
    IUnitOfWork unitOfWork,
    IVendorQueries queries,
    IVendorStore store,
    ICurrentUser currentUser) : IVendorContactService
{
    public const int NameMaxLength = 30;
    public const int TitleMaxLength = 50;
    public const int VendorUserIdMaxLength = 20;
    public const int EmailMaxLength = 50;
    public const int AddressMaxLength = 100;
    public const int CityMaxLength = 35;
    public const int StateMaxLength = 3;
    public const int ZipMaxLength = 9;
    public const int PhoneMaxLength = 20;
    public const int ExtensionMaxLength = 10;

    /// <summary>The PHONETYPESITE list of the legacy BusinessData.xml (value, display text).</summary>
    public static IReadOnlyList<(string Code, string Name)> PhoneTypes { get; } = [("P", "PRIMARY"), ("P2", "PRIMARY2"), ("F", "FAX")];

    public async Task<Result<IReadOnlyList<VendorContactSummary>>> GetAllAsync(int vndrId, CancellationToken ct = default)
    {
        if (await queries.FindVendorTypeAsync(vndrId, ct) is null)
        {
            return GenericErrors.NotFound;
        }

        return Result<IReadOnlyList<VendorContactSummary>>.Success(await queries.GetContactsAsync(vndrId, ct));
    }

    public async Task<Result<VendorContactDto>> GetAsync(int vndrId, int contactId, CancellationToken ct = default)
    {
        var contact = await queries.FindContactAsync(vndrId, contactId, ct);
        return contact is null ? GenericErrors.NotFound : contact;
    }

    public Task<IReadOnlyList<ContactTypeOption>> GetContactTypesAsync(CancellationToken ct = default) => queries.GetContactTypesAsync(ct);

    public async Task<Result<VendorContactDto>> CreateAsync(int vndrId, SaveVendorContactRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (currentUser.EmployeeId is not { } userId)
        {
            return AuthErrors.NotAuthenticated;
        }

        if (await queries.FindVendorTypeAsync(vndrId, ct) is null)
        {
            return GenericErrors.NotFound;
        }

        var (values, phones, invalid) = await ParseAsync(request, isCreate: true, ct);
        if (invalid is not null)
        {
            return invalid;
        }

        int contactId;
        try
        {
            contactId = await unitOfWork.ExecuteInTransactionAsync(
                async token =>
                {
                    var id = await store.InsertContactAsync(vndrId, values!, userId, token);
                    await store.SavePhonesAsync(id, phones, userId, token);
                    return id;
                },
                ct: ct);
        }
        catch (ReferenceConstraintException)
        {
            return GenericErrors.InvalidReference;
        }

        return await GetAsync(vndrId, contactId, ct);
    }

    public async Task<Result<VendorContactDto>> UpdateAsync(int vndrId, int contactId, SaveVendorContactRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (currentUser.EmployeeId is not { } userId)
        {
            return AuthErrors.NotAuthenticated;
        }

        if (await queries.FindContactAsync(vndrId, contactId, ct) is null)
        {
            return GenericErrors.NotFound;
        }

        if (request.RowVersion is not { Length: > 0 })
        {
            return GenericErrors.RowVersionRequired;
        }

        var (values, phones, invalid) = await ParseAsync(request, isCreate: false, ct);
        if (invalid is not null)
        {
            return invalid;
        }

        try
        {
            await unitOfWork.ExecuteInTransactionAsync(
                async token =>
                {
                    await store.UpdateContactAsync(contactId, values!, request.RowVersion, userId, token);
                    await store.SavePhonesAsync(contactId, phones, userId, token);
                },
                ct: ct);
        }
        catch (ConcurrencyConflictException)
        {
            return GenericErrors.ConcurrencyConflict;
        }
        catch (ReferenceConstraintException)
        {
            return GenericErrors.InvalidReference;
        }

        return await GetAsync(vndrId, contactId, ct);
    }

    public async Task<Result> DeleteAsync(int vndrId, int contactId, CancellationToken ct = default)
    {
        if (await queries.FindContactAsync(vndrId, contactId, ct) is null)
        {
            return GenericErrors.NotFound;
        }

        bool deleted;
        try
        {
            deleted = await unitOfWork.ExecuteInTransactionAsync(token => store.DeleteContactAsync(vndrId, contactId, token), ct: ct);
        }
        catch (ReferenceConstraintException)
        {
            return Error.Conflict("vendor_contact.in_use", ErrorMessages.VendorContactInUse);
        }

        return deleted ? Result.Success() : Error.Conflict("vendor_contact.in_use", ErrorMessages.VendorContactInUse);
    }

    private async Task<(VendorContactValues? Values, IReadOnlyList<VendorContactPhoneValues> Phones, Error? Invalid)> ParseAsync(
        SaveVendorContactRequest request, bool isCreate, CancellationToken ct)
    {
        var errors = new FieldErrors();
        var firstName = Text(errors, nameof(request.ContactFirstName), request.ContactFirstName, "First Name", NameMaxLength, required: true, upper: true);
        var lastName = Text(errors, nameof(request.ContactLastName), request.ContactLastName, "Last Name", NameMaxLength, required: true, upper: true);
        var typeCd = Text(errors, nameof(request.ContactTypeCd), request.ContactTypeCd, "Contact Type", 3, required: true, upper: true);
        var title = Text(errors, nameof(request.TitleDesc), request.TitleDesc, "Title", TitleMaxLength, required: false, upper: true);
        var vendorUserId = Text(errors, nameof(request.VndrUserId), request.VndrUserId, "Vendor User ID", VendorUserIdMaxLength, required: false, upper: true);
        var email = Text(errors, nameof(request.ContactEmailAddr), request.ContactEmailAddr, "Email Address", EmailMaxLength, required: false, upper: false);
        var external = Text(errors, nameof(request.ContactEmailAddrExternal), request.ContactEmailAddrExternal, "External Email Address", EmailMaxLength, required: false, upper: false);
        var addr1 = Text(errors, nameof(request.ContactAddr1), request.ContactAddr1, "Address 1", AddressMaxLength, required: false, upper: true);
        var addr2 = Text(errors, nameof(request.ContactAddr2), request.ContactAddr2, "Address 2", AddressMaxLength, required: false, upper: true);
        var city = Text(errors, nameof(request.ContactCity), request.ContactCity, "City", CityMaxLength, required: false, upper: true);
        var state = Text(errors, nameof(request.ContactState), request.ContactState, "State", StateMaxLength, required: false, upper: true);
        var countryCode = Text(errors, nameof(request.ContactCountry), request.ContactCountry, "Country", 3, required: true, upper: true);
        var active = (request.ActiveInd ?? (isCreate ? ActiveFlag.Yes : ActiveFlag.Yes)).Trim().ToUpperInvariant();
        if (active is not (ActiveFlag.Yes or ActiveFlag.No))
        {
            errors.Add(nameof(request.ActiveInd), "Use Y or N.");
        }

        VendorService.CheckEmails(errors, nameof(request.ContactEmailAddr), email);
        VendorService.CheckEmails(errors, nameof(request.ContactEmailAddrExternal), external);

        if (typeCd is not null && !(await queries.GetContactTypesAsync(ct)).Any(t => string.Equals(t.Code, typeCd, StringComparison.OrdinalIgnoreCase)))
        {
            errors.Add(nameof(request.ContactTypeCd), ErrorMessages.ContactTypeNotActive);
        }

        CountryMaskFacts? country = null;
        if (countryCode is not null)
        {
            country = await queries.FindCountryAsync(countryCode, ct);
            if (country is not { IsActive: true })
            {
                errors.Add(nameof(request.ContactCountry), ErrorMessages.CountryNotActive);
                country = null;
            }
        }

        var zip = Upper(MaskRules.RemoveLiterals(Clean(request.ContactZip), country?.ZipMask));
        if (zip is { Length: > ZipMaxLength })
        {
            errors.Add(nameof(request.ContactZip), PhoneNumberRules.TooLong(ZipMaxLength));
        }
        else if (zip is not null && country is not null && !MaskRules.Matches(zip, country.ZipMask))
        {
            errors.Add(nameof(request.ContactZip), Format(ErrorMessages.ZipCodeInvalid, country.ZipMask));
        }

        var phones = ParsePhones(errors, request.Phones ?? [], country);
        if (errors.ToError() is { } invalid)
        {
            return (null, [], invalid);
        }

        var values = new VendorContactValues(
            firstName!, lastName!, typeCd!, title, vendorUserId, email, external, addr1, addr2, city, state, zip, countryCode!, active);
        return (values, phones, null);
    }

    private static List<VendorContactPhoneValues> ParsePhones(FieldErrors errors, IReadOnlyList<VendorContactPhoneRequest> rows, CountryMaskFacts? country)
    {
        const string field = nameof(SaveVendorContactRequest.Phones);
        var phones = new List<VendorContactPhoneValues>();
        var types = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var row in rows)
        {
            var type = Clean(row.ContactPhoneTypeInd)?.ToUpperInvariant();
            if (type is null || !PhoneTypes.Any(t => t.Code == type))
            {
                errors.Add(field, ErrorMessages.PhoneTypeInvalid);
                continue;
            }

            if (!types.Add(type))
            {
                errors.Add(field, ErrorMessages.PhoneTypeDuplicate);
                continue;
            }

            var entered = Clean(row.ContactPhoneNum);
            if (entered is null)
            {
                errors.Add(field, PhoneNumberRules.Required("Phone Number"));
                continue;
            }

            if (country is not null && !PhoneNumberRules.MatchesMask(entered, country.PhoneMask))
            {
                errors.Add(field, Format(ErrorMessages.PhoneNumberInvalid, country.PhoneMask));
                continue;
            }

            var number = PhoneNumberRules.Normalize(entered, country?.CountryCode, country?.UsTerritoryInd);
            var extension = Clean(row.ContactPhoneExt);
            if (number.Length > PhoneMaxLength || extension is { Length: > ExtensionMaxLength })
            {
                errors.Add(field, PhoneNumberRules.TooLong(number.Length > PhoneMaxLength ? PhoneMaxLength : ExtensionMaxLength));
                continue;
            }

            if (row.ContactPhoneNumId > 0 && row.RowVersion is not { Length: > 0 })
            {
                errors.Add(field, ErrorMessages.RecordRowVersionRequired);
                continue;
            }

            phones.Add(new VendorContactPhoneValues(Math.Max(row.ContactPhoneNumId, 0), type, number, extension, row.RowVersion));
        }

        return phones;
    }

    private static string? Text(FieldErrors errors, string field, string? value, string label, int maxLength, bool required, bool upper)
    {
        var text = upper ? Upper(value) : Clean(value);
        if (text is null)
        {
            if (required)
            {
                errors.Add(field, PhoneNumberRules.Required(label));
            }

            return null;
        }

        if (text.Length > maxLength)
        {
            errors.Add(field, PhoneNumberRules.TooLong(maxLength));
        }

        return text;
    }

    private static string Format(string message, string? argument) => string.Format(CultureInfo.CurrentCulture, message, argument?.Trim());

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string? Upper(string? value) => Clean(value)?.ToUpperInvariant();
}
