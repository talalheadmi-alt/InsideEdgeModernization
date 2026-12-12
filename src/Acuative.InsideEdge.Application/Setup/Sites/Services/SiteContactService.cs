using System.Globalization;
using Acuative.InsideEdge.Application.Common.Exceptions;
using Acuative.InsideEdge.Application.Common.Resources;
using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Interfaces.Identity;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.AutomatedReports.Services;
using Acuative.InsideEdge.Application.Setup.Shared;
using Acuative.InsideEdge.Application.Setup.Sites.Contracts;
using Acuative.InsideEdge.Application.Setup.Sites.Persistence;
using Acuative.InsideEdge.Domain.Common;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.Application.Setup.Sites.Services;

/// <summary>
/// The Site Contacts popup (legacy CommonScreens\ContactScreen.cs in SiteContact mode, SiteContactComponent,
/// usp_site_contacts and usp_contact_phone_num). The list shows every contact linked by site_contact. ValidateForSave:
/// first and last name and an active contact type are required (not the order types O-*), the country is required and
/// active, a zip is optional but fills the zip mask when entered, the e-mail address is a comma separated list of valid
/// addresses, and every phone row has a type (P, P2 or F, each once) and a number that fills the phone mask; the number
/// is stored with digits only for the US, Canada and US territories and the extension keeps its digits. Text boxes are
/// upper case except the e-mail address. A change matches curr_timestamp. The popup is read-only for a locked site
/// (legacy GetFormMode). Delete removes the site link, the phone numbers and the contact, and is refused while another
/// record still uses the contact.
/// </summary>
public sealed class SiteContactService(
    IUnitOfWork unitOfWork,
    ISiteQueries queries,
    ISiteStore store,
    ICurrentUser currentUser) : ISiteContactService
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

    public async Task<Result<IReadOnlyList<SiteContactSummary>>> GetAllAsync(int siteId, CancellationToken ct = default)
    {
        if (await queries.FindLockedIndAsync(siteId, ct) is null)
        {
            return GenericErrors.NotFound;
        }

        return Result<IReadOnlyList<SiteContactSummary>>.Success(await queries.GetContactsAsync(siteId, ct));
    }

    public async Task<Result<SiteContactDto>> GetAsync(int siteId, int contactId, CancellationToken ct = default)
    {
        var contact = await queries.FindContactAsync(siteId, contactId, ct);
        return contact is null ? GenericErrors.NotFound : contact;
    }

    public Task<IReadOnlyList<SiteCodeOption>> GetContactTypesAsync(CancellationToken ct = default) => queries.GetContactTypesAsync(ct);

    public async Task<Result<SiteContactDto>> CreateAsync(int siteId, SaveSiteContactRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (currentUser.EmployeeId is not { } userId)
        {
            return AuthErrors.NotAuthenticated;
        }

        if (await WritableSiteErrorAsync(siteId, ct) is { } siteError)
        {
            return siteError;
        }

        var (values, phones, invalid) = await ParseAsync(request, existing: null, ct);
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
                    var id = await store.InsertContactAsync(siteId, values!, userId, token);
                    await store.SavePhonesAsync(id, phones, userId, token);
                    return id;
                },
                ct: ct);
        }
        catch (ReferenceConstraintException)
        {
            return GenericErrors.InvalidReference;
        }

        return await GetAsync(siteId, contactId, ct);
    }

    public async Task<Result<SiteContactDto>> UpdateAsync(int siteId, int contactId, SaveSiteContactRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (currentUser.EmployeeId is not { } userId)
        {
            return AuthErrors.NotAuthenticated;
        }

        if (await WritableSiteErrorAsync(siteId, ct) is { } siteError)
        {
            return siteError;
        }

        if (await queries.FindContactAsync(siteId, contactId, ct) is not { } existing)
        {
            return GenericErrors.NotFound;
        }

        if (request.RowVersion is not { Length: > 0 })
        {
            return GenericErrors.RowVersionRequired;
        }

        var (values, phones, invalid) = await ParseAsync(request, existing, ct);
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

        return await GetAsync(siteId, contactId, ct);
    }

    public async Task<Result> DeleteAsync(int siteId, int contactId, CancellationToken ct = default)
    {
        if (await WritableSiteErrorAsync(siteId, ct) is { } siteError)
        {
            return siteError;
        }

        if (await queries.FindContactAsync(siteId, contactId, ct) is null)
        {
            return GenericErrors.NotFound;
        }

        try
        {
            await unitOfWork.ExecuteInTransactionAsync(token => store.DeleteContactAsync(siteId, contactId, token), ct: ct);
        }
        catch (ReferenceConstraintException)
        {
            return Error.Conflict("site_contact.in_use", ErrorMessages.SiteContactInUse);
        }

        return Result.Success();
    }

    /// <summary>Not found for an unknown site; a conflict for a locked site (its Contacts popup is read-only).</summary>
    private async Task<Error?> WritableSiteErrorAsync(int siteId, CancellationToken ct) =>
        await queries.FindLockedIndAsync(siteId, ct) switch
        {
            null => GenericErrors.NotFound,
            { } locked when string.Equals(locked.Trim(), ActiveFlag.Yes, StringComparison.OrdinalIgnoreCase) => Error.Conflict("site.locked", ErrorMessages.SiteContactsLocked),
            _ => null,
        };

    /// <summary>The legacy address control looks a zip up only when the country, zip, city or state changed.</summary>
    private static bool AddressChanged(SiteContactDto? existing, string country, string zip, string? city, string? state) =>
        existing is null
        || !Same(existing.ContactCountry, country)
        || !Same(existing.ContactZip, zip)
        || !Same(existing.ContactCity, city)
        || !Same(existing.ContactState, state);

    private static bool Same(string? left, string? right) =>
        string.Equals((left ?? string.Empty).Trim(), (right ?? string.Empty).Trim(), StringComparison.OrdinalIgnoreCase);

    private async Task<(SiteContactValues? Values, IReadOnlyList<SiteContactPhoneValues> Phones, Error? Invalid)> ParseAsync(
        SaveSiteContactRequest request, SiteContactDto? existing, CancellationToken ct)
    {
        var errors = new FieldErrors();
        var firstName = Text(errors, nameof(request.ContactFirstName), request.ContactFirstName, "First Name", NameMaxLength, required: true, upper: true);
        var lastName = Text(errors, nameof(request.ContactLastName), request.ContactLastName, "Last Name", NameMaxLength, required: true, upper: true);
        var typeCd = Text(errors, nameof(request.ContactTypeCd), request.ContactTypeCd, "Contact Type", 3, required: true, upper: true);
        var title = Text(errors, nameof(request.TitleDesc), request.TitleDesc, "Title", TitleMaxLength, required: false, upper: true);
        var vendorUserId = Text(errors, nameof(request.VndrUserId), request.VndrUserId, "Vendor User ID", VendorUserIdMaxLength, required: false, upper: true);
        var email = Text(errors, nameof(request.ContactEmailAddr), request.ContactEmailAddr, "Email Address", EmailMaxLength, required: false, upper: false);
        var addr1 = Text(errors, nameof(request.ContactAddr1), request.ContactAddr1, "Address 1", AddressMaxLength, required: false, upper: true);
        var addr2 = Text(errors, nameof(request.ContactAddr2), request.ContactAddr2, "Address 2", AddressMaxLength, required: false, upper: true);
        var city = Text(errors, nameof(request.ContactCity), request.ContactCity, "City", CityMaxLength, required: false, upper: true);
        var state = Text(errors, nameof(request.ContactState), request.ContactState, "State", StateMaxLength, required: false, upper: true);
        var countryCode = Text(errors, nameof(request.ContactCountry), request.ContactCountry, "Country", 3, required: true, upper: true);
        var active = Clean(request.ActiveInd)?.ToUpperInvariant() ?? ActiveFlag.Yes;
        if (active is not (ActiveFlag.Yes or ActiveFlag.No))
        {
            errors.Add(nameof(request.ActiveInd), ErrorMessages.SiteFlagInvalid);
        }

        CheckEmails(errors, nameof(request.ContactEmailAddr), email);

        if (typeCd is not null && !(await queries.GetContactTypesAsync(ct)).Any(t => string.Equals(t.Code, typeCd, StringComparison.OrdinalIgnoreCase)))
        {
            errors.Add(nameof(request.ContactTypeCd), ErrorMessages.ContactTypeNotActive);
        }

        SiteCountryFacts? country = null;
        if (countryCode is not null)
        {
            country = await queries.FindCountryAsync(countryCode, ct);
            if (country is not { IsActive: true })
            {
                errors.Add(nameof(request.ContactCountry), ErrorMessages.CountryNotActive);
                country = null;
            }
        }

        var zip = SiteService.CleanZip(request.ContactZip);
        if (zip is { Length: > ZipMaxLength })
        {
            errors.Add(nameof(request.ContactZip), PhoneNumberRules.TooLong(ZipMaxLength));
        }
        else if (zip is not null && country is not null)
        {
            if (SiteService.ZipShapeError(zip, country) is { } zipError)
            {
                errors.Add(nameof(request.ContactZip), zipError);
            }
            else if (SiteService.IsZipLookupCountry(country) && AddressChanged(existing, country.CountryCode, zip, city, state))
            {
                // Legacy AddressControl.LoadZipCode: an entered zip gives the city and state; several cities need a choice.
                var cities = await queries.FindCitiesAsync(SiteService.LookupZip(zip, country), SiteService.IsCanada(country), ct);
                var match = cities.Count == 1 ? cities[0] : cities.FirstOrDefault(c => string.Equals(c.City, city, StringComparison.OrdinalIgnoreCase));
                if (cities.Count == 0)
                {
                    errors.Add(nameof(request.ContactZip), ErrorMessages.SiteZipNotFound);
                }
                else if (match is null)
                {
                    errors.Add(nameof(request.ContactCity), ErrorMessages.SiteCityNotInZip);
                }
                else
                {
                    city = match.City;
                    state = match.State;
                }
            }
        }

        var phones = ParsePhones(errors, request.Phones ?? [], country);
        if (errors.ToError() is { } invalid)
        {
            return (null, [], invalid);
        }

        var values = new SiteContactValues(firstName!, lastName!, typeCd!, title, vendorUserId, email, addr1, addr2, city, state, zip, countryCode!, active);
        return (values, phones, null);
    }

    /// <summary>Legacy ContactScreen.ValidateForSave: every non-empty item of the comma separated list is a valid address.</summary>
    internal static void CheckEmails(FieldErrors errors, string field, string? list)
    {
        foreach (var address in (list ?? string.Empty).Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            if (!AutomatedReportChecks.IsEmail(address))
            {
                errors.Add(field, Format(ErrorMessages.InvalidEmailAddress, address));
            }
        }
    }

    private static List<SiteContactPhoneValues> ParsePhones(FieldErrors errors, IReadOnlyList<SiteContactPhoneRequest> rows, SiteCountryFacts? country)
    {
        const string field = nameof(SaveSiteContactRequest.Phones);
        var phones = new List<SiteContactPhoneValues>();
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

            // Legacy PhExtTextChanged keeps the digits of the extension.
            var extension = Clean(new string((row.ContactPhoneExt ?? string.Empty).Where(char.IsAsciiDigit).ToArray()));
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

            phones.Add(new SiteContactPhoneValues(Math.Max(row.ContactPhoneNumId, 0), type, number, extension, row.RowVersion));
        }

        return phones;
    }

    private static string? Text(FieldErrors errors, string field, string? value, string label, int maxLength, bool required, bool upper)
    {
        var text = upper ? Clean(value)?.ToUpperInvariant() : Clean(value);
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
}
