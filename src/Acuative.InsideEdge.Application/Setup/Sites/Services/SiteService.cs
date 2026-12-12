using System.Globalization;
using Acuative.InsideEdge.Application.Common.Exceptions;
using Acuative.InsideEdge.Application.Common.Resources;
using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Interfaces.Identity;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Shared;
using Acuative.InsideEdge.Application.Setup.Sites.Contracts;
using Acuative.InsideEdge.Application.Setup.Sites.Persistence;
using Acuative.InsideEdge.Domain.Common;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.SharedKernel.Results;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Sites.Services;

/// <summary>
/// Sites (legacy Site\SitesMaint.cs, SiteComponent and usp_site). No delete: a site is deactivated with Active.
/// <para>
/// Search: the nine Search By options of the legacy Search Site bar with their minimum lengths (SearchDetails), paged on
/// the server because dbo.site has half a million rows.
/// </para>
/// <para>
/// Save (ValidateSite and SetSiteDetails): text boxes are trimmed and upper case; Site Name, Address 1, Zip Code,
/// Country, Site Status and Site Type are required; the zip of the United States and its territories has 5 or 9 digits
/// and, like the legacy address control, a changed zip must be in zipcode_us (zipcode_canada for Canada) and gives the
/// city and state; a US zip of a territory makes the territory the site country; an entered phone fills the phone mask
/// of the country; the status and type come from the assigned client's lists (all active ones without a list); Client
/// Banner, Location Code and Incident Emails need an assigned client; a location code is used by one site only (legacy
/// message 1016). Only users with the sub-form permission "Edit Locked Sites" can lock a site, and a locked site keeps
/// its values: those users can only unlock it, everyone else is refused. The row is written by usp_site, which also
/// computes the region and dispatch zone, keeps the site_chg history and the site_client row. An inactive client or
/// country already stored on the site may stay (the legacy screen would silently drop an inactive client).
/// </para>
/// </summary>
public sealed class SiteService(
    IUnitOfWork unitOfWork,
    IValidator<CreateSiteRequest> createValidator,
    IValidator<UpdateSiteRequest> updateValidator,
    ISiteQueries queries,
    ISiteStore store,
    IPermissionService permissions,
    ICurrentUser currentUser) : ISiteService
{
    public const int DefaultPageSize = 25;
    public const int MaxPageSize = 100;

    /// <summary>The phone mask of a country without one (legacy mskTxtPhNo default).</summary>
    public const string DefaultPhoneMask = "####################";

    /// <summary>Columns the result list can be sorted by (the site id breaks ties).</summary>
    public static IReadOnlyList<string> SortKeys { get; } =
        ["siteId", "siteName", "siteAddr1", "siteCity", "siteState", "siteZip", "siteCountry", "sitePhoneNum", "storeNum", "custSiteCd", "activeInd"];

    public async Task<Result<PagedResult<SiteSummaryDto>>> SearchAsync(SiteSearchRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var (criteria, error) = ParseSearch(request);
        if (error is not null)
        {
            return error;
        }

        var total = await queries.CountAsync(criteria!, ct);
        IReadOnlyList<SiteSummaryDto> items = total == 0 ? [] : await queries.SearchAsync(criteria!, ct);
        return new PagedResult<SiteSummaryDto>(items, criteria!.Page, criteria.PageSize, total);
    }

    public async Task<Result<SiteDto>> GetAsync(int siteId, CancellationToken ct = default)
    {
        var site = await queries.FindAsync(siteId, ct);
        return site is null ? GenericErrors.NotFound : site;
    }

    public async Task<Result<SiteDto>> CreateAsync(CreateSiteRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (currentUser.EmployeeId is not { } userId)
        {
            return AuthErrors.NotAuthenticated;
        }

        var country = await NormalizeAsync(request, isCreate: true, ct);
        if ((await createValidator.ValidateAsync(request, ct)).ToError() is { } invalid)
        {
            return invalid;
        }

        var (values, error) = await CheckAsync(request, country, existing: null, await CanEditLockedAsync(ct), ct);
        return error ?? await SaveAsync(values!, rowVersion: null, userId, ct);
    }

    public async Task<Result<SiteDto>> UpdateAsync(int siteId, UpdateSiteRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (currentUser.EmployeeId is not { } userId)
        {
            return AuthErrors.NotAuthenticated;
        }

        var existing = await queries.FindAsync(siteId, ct);
        if (existing is null)
        {
            return GenericErrors.NotFound;
        }

        var country = await NormalizeAsync(request, isCreate: false, ct);
        if ((await updateValidator.ValidateAsync(request, ct)).ToError() is { } invalid)
        {
            return invalid;
        }

        var canEditLocked = await CanEditLockedAsync(ct);
        if (IsYes(existing.SiteLockedInd))
        {
            // Legacy DisableGroupbox: the fields of a locked site are read-only; Edit Locked Sites can still uncheck Locked.
            return canEditLocked
                ? await SaveAsync(StoredValues(existing, request.SiteLockedInd ?? existing.SiteLockedInd), request.RowVersion, userId, ct)
                : Error.Conflict("site.locked", ErrorMessages.SiteLocked);
        }

        var (values, error) = await CheckAsync(request, country, existing, canEditLocked, ct);
        return error ?? await SaveAsync(values!, request.RowVersion, userId, ct);
    }

    public async Task<SiteOptions> GetOptionsAsync(CancellationToken ct = default) => new((await EditLockedLevelAsync(ct)).ToString());

    public Task<IReadOnlyList<SiteCountryOption>> GetCountriesAsync(CancellationToken ct = default) => queries.GetCountriesAsync(ct);

    public Task<IReadOnlyList<SiteCodeOption>> GetSearchCountriesAsync(CancellationToken ct = default) => queries.GetSearchCountriesAsync(ct);

    public Task<IReadOnlyList<SiteClientOption>> GetClientsAsync(CancellationToken ct = default) => queries.GetClientsAsync(ct);

    public async Task<SiteClientCodes> GetClientCodesAsync(string? clientUid, CancellationToken ct = default)
    {
        var uid = Clean(clientUid);
        var client = uid is null ? null : await queries.FindClientAsync(uid, ct);
        var (clientId, code) = client is null ? (0, string.Empty) : (client.ClientId, client.ClientUid);
        var statuses = await queries.GetStatusesAsync(clientId, code, ct);
        var types = await queries.GetSiteTypesAsync(clientId, code, ct);
        IReadOnlyList<SiteBusinessOption> businesses = client is null ? [] : await queries.GetBusinessesAsync(clientId, code, ct);
        return new SiteClientCodes(statuses, types, businesses, DefaultCode(statuses, SiteText.DefaultStatusCd), DefaultCode(types, SiteText.DefaultSiteTypeCd));
    }

    public async Task<Result<SiteZipLookup>> LookupZipAsync(string? zip, string? country, CancellationToken ct = default)
    {
        var errors = new FieldErrors();
        var code = Upper(country);
        var facts = code is null ? null : await queries.FindCountryAsync(code, ct);
        if (code is null)
        {
            errors.Add("Country", PhoneNumberRules.Required("Country"));
        }
        else if (facts is null)
        {
            errors.Add("Country", ErrorMessages.CountryNotActive);
        }

        var cleaned = CleanZip(zip);
        if (cleaned is null)
        {
            errors.Add("Zip", PhoneNumberRules.Required("Zip Code"));
        }
        else if (facts is not null && ZipShapeError(cleaned, facts) is { } shape)
        {
            errors.Add("Zip", shape);
        }

        if (errors.ToError() is { } invalid)
        {
            return invalid;
        }

        IReadOnlyList<SiteCityOption> cities = [];
        if (IsZipLookupCountry(facts!))
        {
            cities = await queries.FindCitiesAsync(LookupZip(cleaned!, facts!), IsCanada(facts!), ct);
            if (cities.Count == 0)
            {
                errors.Add("Zip", ErrorMessages.SiteZipNotFound);
                return errors.ToError()!;
            }
        }

        var zone = await queries.GetZoneAsync(cleaned!, facts!.CountryCode, ct);
        return new SiteZipLookup(cleaned!, cities, zone.Zone, zone.ZoneDesc, zone.DispatchZone);
    }

    /// <summary>Legacy btnSiteHistory_Click / SiteHistory.cs: every site_chg row of the site, read-only.</summary>
    public async Task<Result<IReadOnlyList<SiteHistoryEntry>>> GetHistoryAsync(int siteId, CancellationToken ct = default)
    {
        if (await queries.FindLockedIndAsync(siteId, ct) is null)
        {
            return GenericErrors.NotFound;
        }

        return Result<IReadOnlyList<SiteHistoryEntry>>.Success(await queries.GetHistoryAsync(siteId, ct));
    }

    /// <summary>The search option, its value and the page; the errors use the request property names.</summary>
    public static (SiteSearchCriteria? Criteria, Error? Error) ParseSearch(SiteSearchRequest request)
    {
        var errors = new FieldErrors();
        var name = Enum.GetNames<SiteSearchMode>().FirstOrDefault(n => string.Equals(n, request.SearchBy?.Trim(), StringComparison.OrdinalIgnoreCase));
        if (name is null)
        {
            errors.Add(nameof(SiteSearchRequest.SearchBy), ErrorMessages.SiteSearchModeInvalid);
            return (null, errors.ToError());
        }

        var mode = Enum.Parse<SiteSearchMode>(name);
        var value = CleanSearchValue(mode, request.Search);
        var (min, max) = SearchLength(mode);
        if (value is null)
        {
            errors.Add(nameof(SiteSearchRequest.Search), ErrorMessages.SiteSearchValueRequired);
        }
        else if (value.Length > max)
        {
            errors.Add(nameof(SiteSearchRequest.Search), PhoneNumberRules.TooLong(max));
        }
        else if (mode == SiteSearchMode.SiteId && (!value.All(char.IsAsciiDigit) || !int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var id) || id <= 0))
        {
            errors.Add(nameof(SiteSearchRequest.Search), ErrorMessages.SiteIdInvalid);
        }
        else if (value.Length < min)
        {
            errors.Add(nameof(SiteSearchRequest.Search), Format(ErrorMessages.SiteSearchTooShort, min, SearchLabel(mode)));
        }

        if (errors.ToError() is { } invalid)
        {
            return (null, invalid);
        }

        var page = request.Page is > 0 ? request.Page.Value : 1;
        var pageSize = request.PageSize is > 0 and <= MaxPageSize ? request.PageSize.Value : DefaultPageSize;
        var sortBy = SortKeys.FirstOrDefault(k => string.Equals(k, request.SortBy?.Trim(), StringComparison.OrdinalIgnoreCase));
        return (new SiteSearchCriteria(mode, value!, page, pageSize, sortBy, sortBy is not null && request.Desc), null);
    }

    /// <summary>Minimum (legacy SearchDetails) and maximum (legacy txtSearch.MaxLength) length of the search value.</summary>
    internal static (int Min, int Max) SearchLength(SiteSearchMode mode) => mode switch
    {
        SiteSearchMode.SiteId => (1, 10),
        SiteSearchMode.SiteName => (2, SiteText.SiteNameMaxLength),
        SiteSearchMode.SiteCode => (2, SiteText.SiteCodeMaxLength),
        SiteSearchMode.LocationCode => (2, SiteText.LocationCodeMaxLength),
        SiteSearchMode.SiteZip => (2, 10),
        SiteSearchMode.SiteCountry => (2, SiteText.CountryMaxLength),
        SiteSearchMode.AssignedClient => (2, SiteText.ClientUidMaxLength),
        SiteSearchMode.StoreNumber => (1, SiteText.StoreNumMaxLength),
        SiteSearchMode.SitePhone => (1, 10),
        _ => (1, 10),
    };

    /// <summary>The caption of the search option in the legacy Search By list.</summary>
    internal static string SearchLabel(SiteSearchMode mode) => mode switch
    {
        SiteSearchMode.SiteId => "Site ID",
        SiteSearchMode.AssignedClient => "Assigned Client",
        SiteSearchMode.LocationCode => "Location Code",
        SiteSearchMode.SiteCode => "Site Code",
        SiteSearchMode.SiteCountry => "Site Country",
        SiteSearchMode.SiteName => "Site Name",
        SiteSearchMode.SitePhone => "Site Phone #",
        SiteSearchMode.SiteZip => "Site Zip Code",
        SiteSearchMode.StoreNumber => "Store Number",
        _ => mode.ToString(),
    };

    /// <summary>Legacy search box: Site ID and Site Phone # take digits only; zips are stored without spaces and separators.</summary>
    internal static string? CleanSearchValue(SiteSearchMode mode, string? value) => mode switch
    {
        SiteSearchMode.SitePhone => Clean(new string((value ?? string.Empty).Where(char.IsAsciiDigit).ToArray())),
        SiteSearchMode.SiteZip => CleanZip(value),
        SiteSearchMode.AssignedClient => Clean(value),
        _ => Upper(value),
    };

    /// <summary>Legacy save normalisation. On create a missing Active is 'Y' (checked on New) and Locked is 'N'.</summary>
    internal static void Normalize(ISiteRequest request, string? phoneMask, bool isCreate)
    {
        request.SiteName = Upper(request.SiteName);
        request.SiteAddr1 = Upper(request.SiteAddr1);
        request.SiteAddr2 = Upper(request.SiteAddr2);
        request.SiteCity = Upper(request.SiteCity);
        request.SiteState = Upper(request.SiteState);
        request.SiteCountry = Upper(request.SiteCountry);
        request.SiteZip = CleanZip(request.SiteZip);
        request.SitePhoneNum = MaskRules.NormalizePhone(Clean(request.SitePhoneNum), phoneMask ?? DefaultPhoneMask);
        request.StoreNum = Upper(request.StoreNum);
        request.CustSiteCd = Upper(request.CustSiteCd);
        request.Nickname = Upper(request.Nickname);
        request.StatusCd = Upper(request.StatusCd);
        request.SiteTypeCd = Upper(request.SiteTypeCd);
        request.SiteBusinessId = request.SiteBusinessId is > 0 ? request.SiteBusinessId : null;
        request.ClientUid = Clean(request.ClientUid);
        request.CaLocationCd = Upper(request.CaLocationCd);
        request.IncidentEmails = NormalizeEmails(request.IncidentEmails);
        request.ActiveInd = Upper(request.ActiveInd) ?? (isCreate ? ActiveFlag.Yes : null);
        request.SiteLockedInd = Upper(request.SiteLockedInd) ?? (isCreate ? ActiveFlag.No : null);
    }

    /// <summary>
    /// Legacy TAutoCompleteBox (Delimiter ',', AllowSpace false, SpaceAfterDelimiter): a space is a separator, empty
    /// items are dropped and the addresses are joined with ", ".
    /// </summary>
    public static string? NormalizeEmails(string? list)
    {
        var items = (list ?? string.Empty).Split([SiteText.EmailSeparator, ' ', '\t', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return items.Length == 0 ? null : string.Join(SiteText.EmailSeparator + " ", items);
    }

    /// <summary>The legacy zip text box keeps letters and digits only (RemoveSpecialChar) and stores them upper case.</summary>
    internal static string? CleanZip(string? zip) => Upper(new string((zip ?? string.Empty).Where(char.IsLetterOrDigit).ToArray()));

    /// <summary>The zip does not fill the mask of the country, or a US (territory) zip has not 5 or 9 digits (legacy 8032, 1094).</summary>
    internal static string? ZipShapeError(string zip, SiteCountryFacts country)
    {
        if (!MaskRules.Matches(zip, country.ZipMask))
        {
            return Format(ErrorMessages.ZipCodeInvalid, country.ZipMask);
        }

        return IsUnitedStatesZip(country) && zip.Length is not (5 or 9) ? ErrorMessages.SiteZipDigits : null;
    }

    /// <summary>The countries whose zip the legacy address control looks up: United States, Canada and US territories.</summary>
    internal static bool IsZipLookupCountry(SiteCountryFacts country) => IsCanada(country) || IsUnitedStatesZip(country);

    internal static bool IsCanada(SiteCountryFacts country) => Same(country.CountryCode, "CA");

    private static bool IsUnitedStatesZip(SiteCountryFacts country) =>
        !IsCanada(country) && (Same(country.CountryCode, "US") || IsYes(country.UsTerritoryInd));

    /// <summary>zipcode_us is searched by the first five digits, zipcode_canada by the whole code.</summary>
    internal static string LookupZip(string zip, SiteCountryFacts country) => IsCanada(country) || zip.Length <= 5 ? zip : zip[..5];

    /// <summary>The client's default (default_ind 'Y'), else the legacy default code when the list has it.</summary>
    internal static string? DefaultCode(IReadOnlyList<SiteLookupCode> codes, string fallback) =>
        codes.FirstOrDefault(c => IsYes(c.DefaultInd))?.Code ?? codes.FirstOrDefault(c => Same(c.Code, fallback))?.Code;

    /// <summary>The stored values of a locked site with the new Locked flag (the only field a locked site lets change).</summary>
    internal static SiteSaveValues StoredValues(SiteDto site, string lockedInd) => new(
        site.SiteId,
        site.SiteName,
        site.SiteAddr1 ?? string.Empty,
        site.SiteAddr2,
        site.SiteCity,
        site.SiteState,
        site.SiteZip ?? string.Empty,
        site.SitePhoneNum,
        site.SiteCountry,
        site.StoreNum,
        site.StatusCd,
        site.SiteTypeCd,
        site.SiteBusinessId,
        site.CaLocationCd,
        lockedInd,
        site.ClientUid,
        site.Nickname,
        site.CustSiteCd,
        site.IncidentEmails,
        site.ActiveInd);

    private async Task<SiteCountryFacts?> NormalizeAsync(ISiteRequest request, bool isCreate, CancellationToken ct)
    {
        var code = Upper(request.SiteCountry);
        var country = code is null ? null : await queries.FindCountryAsync(code, ct);
        Normalize(request, country?.PhoneMask, isCreate);
        return country;
    }

    private async Task<(SiteSaveValues? Values, Error? Error)> CheckAsync(
        ISiteRequest request, SiteCountryFacts? country, SiteDto? existing, bool canEditLocked, CancellationToken ct)
    {
        var errors = new FieldErrors();
        var lockedInd = request.SiteLockedInd ?? existing?.SiteLockedInd ?? ActiveFlag.No;
        if (IsYes(lockedInd) && !canEditLocked)
        {
            errors.Add(nameof(ISiteRequest.SiteLockedInd), ErrorMessages.SiteLockPermission);
        }

        var countryCode = request.SiteCountry!;
        var zip = request.SiteZip!;
        var city = request.SiteCity;
        var state = request.SiteState;
        if (country is null || (!country.IsActive && !Unchanged(existing?.SiteCountry, countryCode)))
        {
            errors.Add(nameof(ISiteRequest.SiteCountry), ErrorMessages.CountryNotActive);
        }
        else
        {
            if (ZipShapeError(zip, country) is { } zipError)
            {
                errors.Add(nameof(ISiteRequest.SiteZip), zipError);
            }
            else if (IsZipLookupCountry(country) && AddressChanged(existing, countryCode, zip, city, state))
            {
                // Legacy AddressControl.LoadZipCode: the zip gives the city and state; several cities need a choice.
                var cities = await queries.FindCitiesAsync(LookupZip(zip, country), IsCanada(country), ct);
                var match = cities.Count == 1 ? cities[0] : cities.FirstOrDefault(c => Same(c.City, city));
                if (cities.Count == 0)
                {
                    errors.Add(nameof(ISiteRequest.SiteZip), ErrorMessages.SiteZipNotFound);
                }
                else if (match is null)
                {
                    errors.Add(nameof(ISiteRequest.SiteCity), ErrorMessages.SiteCityNotInZip);
                }
                else
                {
                    city = match.City;
                    state = match.State;
                }
            }

            var phoneMask = country.PhoneMask ?? DefaultPhoneMask;
            if (request.SitePhoneNum is { } phone && !MaskRules.Matches(phone, phoneMask))
            {
                errors.Add(nameof(ISiteRequest.SitePhoneNum), Format(ErrorMessages.PhoneNumberInvalid, phoneMask));
            }

            // Legacy SetSiteDetails (Task#3154): a US territory as the state of a US (territory) zip is the site country.
            if (IsYes(country.UsTerritoryInd) && state is not null && !Same(state, countryCode)
                && await queries.FindCountryAsync(state, ct) is { IsActive: true } territory && IsYes(territory.UsTerritoryInd))
            {
                countryCode = territory.CountryCode;
            }
        }

        var clientUid = request.ClientUid;
        var clientUnchanged = existing is not null && Same(existing.ClientUid ?? string.Empty, clientUid ?? string.Empty);
        SiteClientFacts? client = null;
        if (clientUid is not null)
        {
            client = await queries.FindClientAsync(clientUid, ct);
            if (!clientUnchanged && client is not { IsActive: true })
            {
                errors.Add(nameof(ISiteRequest.ClientUid), ErrorMessages.SiteClientNotActive);
            }

            clientUid = client?.ClientUid ?? clientUid;
        }

        // Legacy PopulateSiteStatus / PopulateSiteType / PopulateSiteBusiness: the dropdowns hold the lists of the client
        // (every active status and type without one); a stored code outside the list shows blank and must be chosen again.
        var clientId = client?.ClientId ?? 0;
        var lookupUid = client?.ClientUid ?? clientUid ?? string.Empty;
        if (!(await queries.GetStatusesAsync(clientId, lookupUid, ct)).Any(s => Same(s.Code, request.StatusCd)))
        {
            errors.Add(nameof(ISiteRequest.StatusCd), ErrorMessages.SiteStatusNotAllowed);
        }

        if (!(await queries.GetSiteTypesAsync(clientId, lookupUid, ct)).Any(t => Same(t.Code, request.SiteTypeCd)))
        {
            errors.Add(nameof(ISiteRequest.SiteTypeCd), ErrorMessages.SiteTypeNotAllowed);
        }

        // Legacy mcmbCherwellClient_SelectedIndexChanged: Client Banner, Location Code and Incident Emails need a client
        // (usp_site deletes the site_client row without one).
        int? businessId = null;
        string? locationCode = null;
        string? incidentEmails = null;
        if (clientUid is not null)
        {
            businessId = request.SiteBusinessId;
            if (businessId is { } id && !(await queries.GetBusinessesAsync(clientId, lookupUid, ct)).Any(b => b.SiteBusinessId == id))
            {
                errors.Add(nameof(ISiteRequest.SiteBusinessId), ErrorMessages.SiteBusinessNotAllowed);
            }

            locationCode = request.CaLocationCd;
            incidentEmails = request.IncidentEmails;
            if (locationCode is not null && await queries.FindLocationCodeAsync(locationCode, existing?.SiteId ?? 0, ct) is { } duplicate)
            {
                errors.Add(nameof(ISiteRequest.CaLocationCd), Format(ErrorMessages.SiteLocationCodeDuplicate, locationCode, duplicate.SiteId, duplicate.SiteName));
            }
        }

        if (errors.ToError() is { } invalid)
        {
            return (null, invalid);
        }

        return (new SiteSaveValues(
            existing?.SiteId ?? 0,
            request.SiteName!,
            request.SiteAddr1!,
            request.SiteAddr2,
            city,
            state,
            zip,
            request.SitePhoneNum,
            countryCode,
            request.StoreNum,
            request.StatusCd!,
            request.SiteTypeCd!,
            businessId,
            locationCode,
            lockedInd,
            clientUid,
            request.Nickname,
            request.CustSiteCd,
            incidentEmails,
            request.ActiveInd ?? existing?.ActiveInd ?? ActiveFlag.Yes), null);
    }

    private async Task<Result<SiteDto>> SaveAsync(SiteSaveValues values, byte[]? rowVersion, int userId, CancellationToken ct)
    {
        int siteId;
        try
        {
            siteId = await unitOfWork.ExecuteInTransactionAsync(token => store.SaveAsync(values, rowVersion, userId, token), ct: ct);
        }
        catch (ConcurrencyConflictException)
        {
            return GenericErrors.ConcurrencyConflict;
        }
        catch (DuplicateKeyException)
        {
            return GenericErrors.Duplicate;
        }
        catch (ReferenceConstraintException)
        {
            return GenericErrors.InvalidReference;
        }

        return siteId > 0 ? await GetAsync(siteId, ct) : GenericErrors.NotFound;
    }

    private async Task<bool> CanEditLockedAsync(CancellationToken ct) => await EditLockedLevelAsync(ct) == PermissionLevel.Update;

    private async Task<PermissionLevel> EditLockedLevelAsync(CancellationToken ct) =>
        currentUser.EmployeeId is { } employeeId
            ? await permissions.GetOperationLevelAsync(employeeId, LegacyMenus.Site, LegacyMenus.SiteEditLockedSitesOperation, ct)
            : PermissionLevel.None;

    /// <summary>Legacy LoadZipCode looks the zip up only when it changed (or the country, city or state changed).</summary>
    private static bool AddressChanged(SiteDto? existing, string country, string zip, string? city, string? state) =>
        existing is null
        || !Same(existing.SiteCountry, country)
        || !Same(existing.SiteZip, zip)
        || !Same(existing.SiteCity ?? string.Empty, city ?? string.Empty)
        || !Same(existing.SiteState ?? string.Empty, state ?? string.Empty);

    private static bool Unchanged(string? stored, string? value) => stored is not null && Same(stored, value);

    private static bool IsYes(string? value) => Same(value, ActiveFlag.Yes);

    private static bool Same(string? left, string? right) =>
        string.Equals(left?.Trim(), right?.Trim(), StringComparison.OrdinalIgnoreCase);

    private static string Format(string message, params object?[] arguments) => string.Format(CultureInfo.CurrentCulture, message, arguments);

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string? Upper(string? value) => Clean(value)?.ToUpperInvariant();
}
