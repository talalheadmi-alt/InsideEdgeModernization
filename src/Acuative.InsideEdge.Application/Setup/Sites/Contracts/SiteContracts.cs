namespace Acuative.InsideEdge.Application.Setup.Sites.Contracts;

/// <summary>Constants of the Sites screen (legacy SitesMaint.cs, SiteComponent and usp_site).</summary>
public static class SiteText
{
    /// <summary>site.status_type_ind of every site (legacy SetSiteDetails).</summary>
    public const string StatusTypeInd = "SITE";

    /// <summary>Status of a new site when the client has no default status (legacy PopulateSiteStatus, NORMAL).</summary>
    public const string DefaultStatusCd = "N";

    /// <summary>Site type of a new site when the client has no default type (legacy PopulateSiteType, SITE).</summary>
    public const string DefaultSiteTypeCd = "STE";

    /// <summary>Country of a new site (legacy clearAddress).</summary>
    public const string DefaultCountry = "US";

    /// <summary>Separator of the incident e-mail list (legacy TAutoCompleteBox Delimiter).</summary>
    public const char EmailSeparator = ',';

    public const int SiteNameMaxLength = 50;
    public const int AddressMaxLength = 100;
    public const int CityMaxLength = 35;
    public const int StateMaxLength = 3;
    public const int ZipMaxLength = 9;
    public const int CountryMaxLength = 3;
    public const int PhoneMaxLength = 20;
    public const int StoreNumMaxLength = 15;
    public const int SiteCodeMaxLength = 20;
    public const int NicknameMaxLength = 50;
    public const int CodeMaxLength = 3;
    public const int ClientUidMaxLength = 40;
    public const int LocationCodeMaxLength = 50;
    public const int IncidentEmailsMaxLength = 200;

    /// <summary>Characters the legacy Store # and Site Code text boxes refuse (TAlphanumericTextBox.InvalidChars).</summary>
    public const string CodeInvalidCharacters = "!\"#$%&'()*+,/:;<=>?@[\\]^`{|}~";

    /// <summary>site_comments.comment_type_cd the legacy Site Comments popup writes.</summary>
    public const string CommentTypeCd = "SITE";

    /// <summary>Legacy txtComment.MaxLength (site_comments.comments varchar(3000)).</summary>
    public const int CommentMaxLength = 3000;
}

/// <summary>The "Search By" options of the legacy screen (searchSite.ColumnsForSearchByCombo), in the legacy order.</summary>
public enum SiteSearchMode
{
    SiteId,
    AssignedClient,
    LocationCode,
    SiteCode,
    SiteCountry,
    SiteName,
    SitePhone,
    SiteZip,
    StoreNumber,
}

/// <summary>One search of the Search Site bar. The value is a client code for AssignedClient and a country code for SiteCountry.</summary>
public sealed class SiteSearchRequest
{
    public string? SearchBy { get; set; }

    public string? Search { get; set; }

    public int? Page { get; set; }

    public int? PageSize { get; set; }

    public string? SortBy { get; set; }

    public bool Desc { get; set; }
}

/// <summary>A validated search: the mode, the cleaned value and the page (the store turns it into SQL).</summary>
public sealed record SiteSearchCriteria(SiteSearchMode Mode, string Value, int Page, int PageSize, string? SortBy, bool Descending)
{
    public int Skip => (Page - 1) * PageSize;
}

/// <summary>A site of the search results (legacy SearchPopUp columns).</summary>
public sealed class SiteSummaryDto
{
    public int SiteId { get; set; }

    public string SiteName { get; set; } = string.Empty;

    public string? SiteAddr1 { get; set; }

    public string? SiteAddr2 { get; set; }

    public string? SiteCity { get; set; }

    public string? SiteState { get; set; }

    public string? SiteZip { get; set; }

    public string SiteCountry { get; set; } = string.Empty;

    public string? CountryName { get; set; }

    public string? SitePhoneNum { get; set; }

    public string? StoreNum { get; set; }

    /// <summary>"Site Code" (site.cust_site_cd).</summary>
    public string? CustSiteCd { get; set; }

    /// <summary>"Client Code" of the assigned Cherwell client (site_client.client_uid).</summary>
    public string? ClientUid { get; set; }

    /// <summary>"Location Code" (site_client.ca_location_cd).</summary>
    public string? CaLocationCd { get; set; }

    public string ActiveInd { get; set; } = string.Empty;

    public string SiteLockedInd { get; set; } = string.Empty;

    /// <summary>The country's zip mask, to show the zip as the legacy popup does.</summary>
    public string? ZipMask { get; set; }

    /// <summary>The country's phone mask, to show the phone as the legacy popup does.</summary>
    public string? PhoneMask { get; set; }
}

/// <summary>The site_client columns shown in the search results.</summary>
public sealed record SiteClientLink(int SiteId, string? ClientUid, string? CaLocationCd);

/// <summary>One site with the display values of the legacy form (legacy SQL_GetSiteDet).</summary>
public sealed class SiteDto
{
    public int SiteId { get; set; }

    public string SiteName { get; set; } = string.Empty;

    public string? SiteAddr1 { get; set; }

    public string? SiteAddr2 { get; set; }

    public string? SiteCity { get; set; }

    public string? SiteState { get; set; }

    public string? SiteZip { get; set; }

    public string SiteCountry { get; set; } = string.Empty;

    public string? CountryName { get; set; }

    public string UsTerritoryInd { get; set; } = "N";

    public string? ZipMask { get; set; }

    public string? PhoneMask { get; set; }

    public string? SitePhoneNum { get; set; }

    public string? StoreNum { get; set; }

    /// <summary>"Site Code".</summary>
    public string? CustSiteCd { get; set; }

    /// <summary>"Client Site Name".</summary>
    public string? Nickname { get; set; }

    public string StatusCd { get; set; } = string.Empty;

    public string? StatusDesc { get; set; }

    public string SiteTypeCd { get; set; } = string.Empty;

    public string? SiteTypeDesc { get; set; }

    /// <summary>"Client Banner" (site_business).</summary>
    public int? SiteBusinessId { get; set; }

    public string? SiteBusinessDesc { get; set; }

    public string ActiveInd { get; set; } = string.Empty;

    public string SiteLockedInd { get; set; } = string.Empty;

    /// <summary>"Assigned Client" / "Client Code" (site_client.client_uid).</summary>
    public string? ClientUid { get; set; }

    public int? ClientId { get; set; }

    public string? ClientName { get; set; }

    /// <summary>"Location Code" (site_client.ca_location_cd).</summary>
    public string? CaLocationCd { get; set; }

    /// <summary>"Incident Emails" (site_client.incident_emails).</summary>
    public string? IncidentEmails { get; set; }

    /// <summary>The region (site.zone, computed by usp_site from the zip).</summary>
    public int? Zone { get; set; }

    /// <summary>"Region" text (zone.zone_desc).</summary>
    public string? ZoneDesc { get; set; }

    /// <summary>"Zone" (site.dispatch_zone, computed by usp_site from the zip).</summary>
    public int? DispatchZone { get; set; }

    public string? Latitude { get; set; }

    public string? Longitude { get; set; }

    public int EnteredBy { get; set; }

    public string? EnteredByName { get; set; }

    /// <summary>"Entered Date" (site.created_dt).</summary>
    public DateTime CreatedDt { get; set; }

    public int LastUpdateUserId { get; set; }

    public string? LastUpdateUserName { get; set; }

    public DateTime LastUpdateDt { get; set; }

    public byte[] RowVersion { get; set; } = [];
}

/// <summary>The fields create and update of a site share (normalisation and the save checks use them).</summary>
public interface ISiteRequest
{
    string? SiteName { get; set; }

    string? SiteAddr1 { get; set; }

    string? SiteAddr2 { get; set; }

    string? SiteCity { get; set; }

    string? SiteState { get; set; }

    string? SiteZip { get; set; }

    string? SiteCountry { get; set; }

    string? SitePhoneNum { get; set; }

    string? StoreNum { get; set; }

    string? CustSiteCd { get; set; }

    string? Nickname { get; set; }

    string? StatusCd { get; set; }

    string? SiteTypeCd { get; set; }

    int? SiteBusinessId { get; set; }

    string? ClientUid { get; set; }

    string? CaLocationCd { get; set; }

    string? IncidentEmails { get; set; }

    string? ActiveInd { get; set; }

    string? SiteLockedInd { get; set; }
}

/// <summary>New site. The id is an identity column; Region and Zone are computed from the zip by usp_site.</summary>
public sealed class CreateSiteRequest : ISiteRequest
{
    public string? SiteName { get; set; }

    public string? SiteAddr1 { get; set; }

    public string? SiteAddr2 { get; set; }

    public string? SiteCity { get; set; }

    public string? SiteState { get; set; }

    public string? SiteZip { get; set; }

    public string? SiteCountry { get; set; }

    public string? SitePhoneNum { get; set; }

    public string? StoreNum { get; set; }

    public string? CustSiteCd { get; set; }

    public string? Nickname { get; set; }

    public string? StatusCd { get; set; }

    public string? SiteTypeCd { get; set; }

    public int? SiteBusinessId { get; set; }

    public string? ClientUid { get; set; }

    public string? CaLocationCd { get; set; }

    public string? IncidentEmails { get; set; }

    public string? ActiveInd { get; set; }

    public string? SiteLockedInd { get; set; }
}

/// <summary>Changes to a site (the id is in the route). Send the rowVersion you read.</summary>
public sealed class UpdateSiteRequest : ISiteRequest
{
    public string? SiteName { get; set; }

    public string? SiteAddr1 { get; set; }

    public string? SiteAddr2 { get; set; }

    public string? SiteCity { get; set; }

    public string? SiteState { get; set; }

    public string? SiteZip { get; set; }

    public string? SiteCountry { get; set; }

    public string? SitePhoneNum { get; set; }

    public string? StoreNum { get; set; }

    public string? CustSiteCd { get; set; }

    public string? Nickname { get; set; }

    public string? StatusCd { get; set; }

    public string? SiteTypeCd { get; set; }

    public int? SiteBusinessId { get; set; }

    public string? ClientUid { get; set; }

    public string? CaLocationCd { get; set; }

    public string? IncidentEmails { get; set; }

    public string? ActiveInd { get; set; }

    public string? SiteLockedInd { get; set; }

    public byte[]? RowVersion { get; set; }
}

/// <summary>The values usp_site writes (validated and normalised; SiteId 0 inserts a site).</summary>
public sealed record SiteSaveValues(
    int SiteId,
    string SiteName,
    string SiteAddr1,
    string? SiteAddr2,
    string? SiteCity,
    string? SiteState,
    string SiteZip,
    string? SitePhoneNum,
    string SiteCountry,
    string? StoreNum,
    string StatusCd,
    string SiteTypeCd,
    int? SiteBusinessId,
    string? CaLocationCd,
    string SiteLockedInd,
    string? ClientUid,
    string? Nickname,
    string? CustSiteCd,
    string? IncidentEmails,
    string ActiveInd);

/// <summary>
/// What the user may do on the Sites screen besides View/Update: the legacy sub-form permission "Edit Locked Sites"
/// (Update, View or None). Only Update enables the Locked check box.
/// </summary>
public sealed record SiteOptions(string EditLockedSitesPermission);

/// <summary>An active country of the address (legacy AddressControl.LoadControl) with its masks and US territory flag.</summary>
public sealed record SiteCountryOption(string CountryCode, string CountryName, string? ZipMask, string? PhoneMask, string UsTerritoryInd);

/// <summary>A code and its description (the countries of the Site Country search, contact types).</summary>
public sealed record SiteCodeOption(string Code, string Description);

/// <summary>An active Cherwell client (chw_approved_clients): the legacy columns Client ID, Client Name, Client Code, Client Prefix.</summary>
public sealed record SiteClientOption(int ClientId, string ClientUid, string? ClientName, string? LocationPrefix);

/// <summary>A site status or site type of the client lists; DefaultInd is 'Y' on the client's default.</summary>
public sealed record SiteLookupCode(string Code, string Description, string DefaultInd);

/// <summary>An active client banner (client_site_business / site_business) of a client.</summary>
public sealed record SiteBusinessOption(int SiteBusinessId, string Description);

/// <summary>
/// The dropdowns that depend on the assigned client (legacy PopulateSiteStatus, PopulateSiteType, PopulateSiteBusiness),
/// with the defaults a new site or a client change selects.
/// </summary>
public sealed record SiteClientCodes(
    IReadOnlyList<SiteLookupCode> Statuses,
    IReadOnlyList<SiteLookupCode> Types,
    IReadOnlyList<SiteBusinessOption> Businesses,
    string? DefaultStatusCd,
    string? DefaultSiteTypeCd);

/// <summary>A city of a zip code (zipcode_us or zipcode_canada); Preferred is the USPS last-line city.</summary>
public sealed record SiteCityOption(string City, string State, bool Preferred);

/// <summary>The region and dispatch zone usp_site computes for a zip (dbo.f_get_region, dbo.f_get_dispatch_zone).</summary>
public sealed record SiteZoneFacts(int? Zone, string? ZoneDesc, int? DispatchZone);

/// <summary>
/// The legacy address control after a zip is entered: the cities of the zip (United States, US territories and Canada)
/// and the Region and Zone the site will get.
/// </summary>
public sealed record SiteZipLookup(string Zip, IReadOnlyList<SiteCityOption> Cities, int? Zone, string? ZoneDesc, int? DispatchZone);

/// <summary>A site that already uses a location code (legacy IsDuplicateLocationCode and GetSiteName).</summary>
public sealed record SiteLocationMatch(int SiteId, string? SiteName);

/// <summary>A site contact of the summary grid (legacy ContactScreen in SiteContact mode).</summary>
public sealed record SiteContactSummary(
    int ContactId,
    string? ContactFirstName,
    string? ContactLastName,
    string? TitleDesc,
    string? VndrUserId,
    string ContactTypeCd,
    string? ContactTypeDesc,
    string? ContactEmailAddr,
    string ActiveInd);

/// <summary>A phone number of a site contact (contact_phone_num). Types P (Primary), P2 (Primary 2) and F (Fax).</summary>
public sealed class SiteContactPhoneDto
{
    public int ContactPhoneNumId { get; set; }

    public string ContactPhoneTypeInd { get; set; } = string.Empty;

    public string ContactPhoneNum { get; set; } = string.Empty;

    public string? ContactPhoneExt { get; set; }

    public byte[] RowVersion { get; set; } = [];
}

/// <summary>One site contact with its phone numbers.</summary>
public sealed class SiteContactDto
{
    public int ContactId { get; set; }

    public int SiteId { get; set; }

    public string? ContactFirstName { get; set; }

    public string? ContactLastName { get; set; }

    public string ContactTypeCd { get; set; } = string.Empty;

    public string? TitleDesc { get; set; }

    public string? VndrUserId { get; set; }

    public string? ContactEmailAddr { get; set; }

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

    public IReadOnlyList<SiteContactPhoneDto> Phones { get; set; } = [];
}

/// <summary>A phone row of a contact save: an id of 0 is a new number; existing numbers send the rowVersion they read.</summary>
public sealed class SiteContactPhoneRequest
{
    public int ContactPhoneNumId { get; set; }

    public string? ContactPhoneTypeInd { get; set; }

    public string? ContactPhoneNum { get; set; }

    public string? ContactPhoneExt { get; set; }

    public byte[]? RowVersion { get; set; }
}

/// <summary>
/// A site contact and its complete phone list (numbers left out are deleted, like the legacy grid). Updates send the
/// contact's rowVersion. The legacy site contact has no external e-mail address.
/// </summary>
public sealed class SaveSiteContactRequest
{
    public string? ContactFirstName { get; set; }

    public string? ContactLastName { get; set; }

    public string? ContactTypeCd { get; set; }

    public string? TitleDesc { get; set; }

    public string? VndrUserId { get; set; }

    public string? ContactEmailAddr { get; set; }

    public string? ContactAddr1 { get; set; }

    public string? ContactAddr2 { get; set; }

    public string? ContactCity { get; set; }

    public string? ContactState { get; set; }

    public string? ContactZip { get; set; }

    public string? ContactCountry { get; set; }

    public string? ActiveInd { get; set; }

    public byte[]? RowVersion { get; set; }

    public IReadOnlyList<SiteContactPhoneRequest>? Phones { get; set; }
}

/// <summary>Validated values of a site contact save (the store writes them as they are).</summary>
public sealed record SiteContactValues(
    string FirstName,
    string LastName,
    string ContactTypeCd,
    string? TitleDesc,
    string? VndrUserId,
    string? EmailAddr,
    string? Addr1,
    string? Addr2,
    string? City,
    string? State,
    string? Zip,
    string Country,
    string ActiveInd);

/// <summary>Validated phone row of a site contact save.</summary>
public sealed record SiteContactPhoneValues(int ContactPhoneNumId, string TypeInd, string Number, string? Extension, byte[]? RowVersion);

/// <summary>
/// The comment of a site (legacy Site Comments popup, the site_comments row). A site without a comment has no text, no
/// "Last Updated" values and no rowVersion.
/// </summary>
public sealed class SiteCommentDto
{
    public int SiteId { get; set; }

    public string? Comments { get; set; }

    public int? LastUpdateUserId { get; set; }

    /// <summary>"Last Updated By" (emp_id - last name, first name).</summary>
    public string? LastUpdateUserName { get; set; }

    /// <summary>"Last Updated Date".</summary>
    public DateTime? LastUpdateDt { get; set; }

    /// <summary>curr_timestamp of the comment; null when the site has no comment.</summary>
    public byte[]? RowVersion { get; set; }
}

/// <summary>The text of a site comment. A change of an existing comment sends the rowVersion it read; the first comment sends none.</summary>
public sealed class SaveSiteCommentRequest
{
    public string? Comments { get; set; }

    public byte[]? RowVersion { get; set; }
}

/// <summary>One change of a site (legacy Site History popup over site_chg, the rows usp_site writes).</summary>
public sealed class SiteHistoryEntry
{
    /// <summary>When the change was made (site_chg key with the site id).</summary>
    public DateTime LastChangedDt { get; set; }

    public string? OldSiteName { get; set; }

    public string? NewSiteName { get; set; }

    public string? OldSiteAddr1 { get; set; }

    public string? NewSiteAddr1 { get; set; }

    public string? OldSiteCity { get; set; }

    public string? NewSiteCity { get; set; }

    public string? OldSiteState { get; set; }

    public string? NewSiteState { get; set; }

    public string? OldSiteZip { get; set; }

    public string? NewSiteZip { get; set; }

    public string? OldStoreNum { get; set; }

    public string? NewStoreNum { get; set; }

    public string? OldSitePhoneNum { get; set; }

    public string? NewSitePhoneNum { get; set; }

    public string? OldSiteCountry { get; set; }

    public string? NewSiteCountry { get; set; }

    public string? OldStatusCd { get; set; }

    public string? NewStatusCd { get; set; }

    public string? ReasonCd { get; set; }

    public int LastUpdateUserId { get; set; }

    /// <summary>"Last Updated By" (emp_id - last name, first name).</summary>
    public string? LastUpdatedBy { get; set; }

    /// <summary>"Last Update Date".</summary>
    public DateTime LastUpdateDt { get; set; }

    public string? OldActiveInd { get; set; }

    public string? NewActiveInd { get; set; }
}
