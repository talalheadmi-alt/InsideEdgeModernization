using Acuative.InsideEdge.Application.Setup.Sites.Contracts;

namespace Acuative.InsideEdge.Application.Setup.Sites.Persistence;

/// <summary>The country columns the site and site contact save checks use (null masks accept any value).</summary>
public sealed record SiteCountryFacts(string CountryCode, string? ZipMask, string? PhoneMask, string UsTerritoryInd, bool IsActive);

/// <summary>A Cherwell client (chw_approved_clients) found by its client code, active or not.</summary>
public sealed record SiteClientFacts(int ClientId, string ClientUid, string? ClientName, bool IsActive);

/// <summary>Read-only queries of the Sites screen and its Site Contacts, Site Comments and Site History popups.</summary>
public interface ISiteQueries
{
    /// <summary>The number of sites the search finds.</summary>
    Task<int> CountAsync(SiteSearchCriteria criteria, CancellationToken ct = default);

    /// <summary>One page of the sites the search finds, in the legacy order of the search option unless a sort is given.</summary>
    Task<IReadOnlyList<SiteSummaryDto>> SearchAsync(SiteSearchCriteria criteria, CancellationToken ct = default);

    Task<SiteDto?> FindAsync(int siteId, CancellationToken ct = default);

    /// <summary>site_locked_ind ('Y' or 'N') of the site, or null when the site does not exist.</summary>
    Task<string?> FindLockedIndAsync(int siteId, CancellationToken ct = default);

    Task<SiteCountryFacts?> FindCountryAsync(string country, CancellationToken ct = default);

    /// <summary>Active countries (legacy AddressComponent.GetAllCountries), ordered by name.</summary>
    Task<IReadOnlyList<SiteCountryOption>> GetCountriesAsync(CancellationToken ct = default);

    /// <summary>Countries that have at least one site (legacy SQL_ALL_COUNTRY_WITH_SITES, active or not).</summary>
    Task<IReadOnlyList<SiteCodeOption>> GetSearchCountriesAsync(CancellationToken ct = default);

    /// <summary>Active Cherwell clients (legacy GetCherwellClients("Y")), ordered by name.</summary>
    Task<IReadOnlyList<SiteClientOption>> GetClientsAsync(CancellationToken ct = default);

    Task<SiteClientFacts?> FindClientAsync(string clientUid, CancellationToken ct = default);

    /// <summary>The statuses of usp_get_client_site_status: the client's list when it has one, otherwise every active SITE status.</summary>
    Task<IReadOnlyList<SiteLookupCode>> GetStatusesAsync(int clientId, string clientUid, CancellationToken ct = default);

    /// <summary>The types of usp_get_client_site_type: the client's list when it has one, otherwise every active site type.</summary>
    Task<IReadOnlyList<SiteLookupCode>> GetSiteTypesAsync(int clientId, string clientUid, CancellationToken ct = default);

    /// <summary>The active client banners of usp_get_client_site_businesses (active_only 'Y').</summary>
    Task<IReadOnlyList<SiteBusinessOption>> GetBusinessesAsync(int clientId, string clientUid, CancellationToken ct = default);

    /// <summary>The cities of a zip: zipcode_canada for Canada, otherwise zipcode_us by the first five digits.</summary>
    Task<IReadOnlyList<SiteCityOption>> FindCitiesAsync(string zip, bool canada, CancellationToken ct = default);

    /// <summary>The region and dispatch zone usp_site will store for the zip and country.</summary>
    Task<SiteZoneFacts> GetZoneAsync(string zip, string country, CancellationToken ct = default);

    /// <summary>Another site whose site_client row has the location code, or null.</summary>
    Task<SiteLocationMatch?> FindLocationCodeAsync(string locationCode, int excludeSiteId, CancellationToken ct = default);

    Task<IReadOnlyList<SiteContactSummary>> GetContactsAsync(int siteId, CancellationToken ct = default);

    /// <summary>The contact when it belongs to the site; null otherwise.</summary>
    Task<SiteContactDto?> FindContactAsync(int siteId, int contactId, CancellationToken ct = default);

    /// <summary>Active contact types without the order contact types (O-*), ordered by code.</summary>
    Task<IReadOnlyList<SiteCodeOption>> GetContactTypesAsync(CancellationToken ct = default);

    /// <summary>The first comment row of the site (legacy SiteComponent.GetComments over v_site_comments), or null.</summary>
    Task<SiteCommentDto?> FindCommentAsync(int siteId, CancellationToken ct = default);

    /// <summary>The site_chg rows of the site, oldest first (the clustered key order the legacy grid showed).</summary>
    Task<IReadOnlyList<SiteHistoryEntry>> GetHistoryAsync(int siteId, CancellationToken ct = default);
}

/// <summary>
/// Writes of the Sites screen (legacy usp_site), of its Site Contacts popup (usp_site_contacts, usp_contact_phone_num)
/// and of its Site Comments popup (usp_site_comments).
/// </summary>
public interface ISiteStore
{
    /// <summary>
    /// Runs usp_site: inserts when SiteId is 0, otherwise updates the site when its curr_timestamp still matches.
    /// Returns the site id; throws ConcurrencyConflictException when the site was changed or deleted since it was read.
    /// </summary>
    Task<int> SaveAsync(SiteSaveValues values, byte[]? rowVersion, int userId, CancellationToken ct = default);

    /// <summary>Inserts the contact and its site_contact row; returns the new contact_id.</summary>
    Task<int> InsertContactAsync(int siteId, SiteContactValues values, int userId, CancellationToken ct = default);

    /// <summary>Updates the contact when its curr_timestamp still matches; throws ConcurrencyConflictException otherwise.</summary>
    Task UpdateContactAsync(int contactId, SiteContactValues values, byte[] rowVersion, int userId, CancellationToken ct = default);

    /// <summary>
    /// Deletes the site_contact row, the phone numbers and the contact. Throws ReferenceConstraintException when another
    /// record still uses the contact.
    /// </summary>
    Task DeleteContactAsync(int siteId, int contactId, CancellationToken ct = default);

    /// <summary>Applies the phone list of a contact: deletes the numbers left out, updates (matching curr_timestamp) and inserts.</summary>
    Task SavePhonesAsync(int contactId, IReadOnlyList<SiteContactPhoneValues> phones, int userId, CancellationToken ct = default);

    /// <summary>
    /// Runs usp_site_comments in mode A: inserts the SITE comment when the site has none, otherwise updates it when its
    /// curr_timestamp still matches the rowVersion; throws ConcurrencyConflictException when it does not.
    /// </summary>
    Task SaveCommentAsync(int siteId, string comments, byte[]? rowVersion, int userId, CancellationToken ct = default);

    /// <summary>Runs usp_site_comments in mode D: deletes the comments of the site.</summary>
    Task DeleteCommentAsync(int siteId, int userId, CancellationToken ct = default);
}
