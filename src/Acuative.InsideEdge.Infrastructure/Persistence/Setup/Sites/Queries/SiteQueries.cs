using System.Data;
using System.Globalization;
using System.Linq.Expressions;
using System.Runtime.ExceptionServices;
using Acuative.InsideEdge.Application.Common.Exceptions;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Sites.Contracts;
using Acuative.InsideEdge.Application.Setup.Sites.Persistence;
using Acuative.InsideEdge.Domain.Setup.Geography;
using Acuative.InsideEdge.Domain.Setup.ReferenceCodes;
using Acuative.InsideEdge.Domain.Setup.Sites;
using Acuative.InsideEdge.Infrastructure.Persistence.Repositories;
using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Sites.Queries;

/// <summary>
/// Queries of the Sites screen and its Site Contacts, Site Comments and Site History popups over the legacy
/// site, site_client, country, status, site_type, site_business, client_site_*, chw_approved_clients, zone,
/// zipcode_us, zipcode_canada, contact, site_contact, contact_phone_num, site_comments and site_chg tables (shared with
/// the running WinForms application; no schema change). They are LINQ queries on the tables EF maps. A site is saved by
/// the legacy procedure usp_site, so the rows (site_chg history, site_client, region and dispatch zone) are the ones the
/// WinForms screen writes; a site comment is saved by usp_site_comments. The site contact writes are the statements of
/// usp_site_contacts and usp_contact_phone_num, matching curr_timestamp where the legacy procedures do.
/// </summary>
public sealed class SiteQueries(IDapperContext dapper, AppDbContext context) : ISiteQueries, ISiteStore
{
    /// <summary>The order contact types (O-*): the legacy ContactScreen shows them on the order screen only.</summary>
    private static readonly string[] OrderContactTypes = ["O-P", "O-T", "O-R"];

    /// <summary>
    /// usp_site with the parameters of the legacy SiteComponent.SaveSiteDetails (no @site_phone_ext; @zone and
    /// @dispatch_zone are computed by the procedure from the zip and country). Kept as a batch: @last_update_dt is the
    /// database clock (GETDATE()), which a CommandType.StoredProcedure call cannot pass.
    /// </summary>
    private const string SaveSiteSql =
        "DECLARE @sql_message varchar(100), @final_site_id int, @now datetime = GETDATE(); " +
        "EXEC [dbo].[usp_site] @site_id = @siteId, @site_name = @siteName, @site_addr_1 = @addr1, @site_addr_2 = @addr2, @site_city = @city, " +
        "@site_state = @state, @site_zip = @zip, @site_phone_num = @phone, @site_country = @country, @store_num = @storeNum, @zone = 0, " +
        "@entered_by = @userId, @status_cd = @statusCd, @status_type_ind = 'SITE', @last_update_userid = @userId, @last_update_dt = @now, " +
        "@curr_timestamp = @rowVersion, @sql_message = @sql_message OUTPUT, @final_site_id = @final_site_id OUTPUT, @active_ind = @active, " +
        "@dispatch_zone = 0, @site_business_id = @businessId, @ca_location_cd = @locationCd, @site_type_cd = @typeCd, @site_locked_ind = @locked, " +
        "@client_uid = @clientUid, @nickname = @nickname, @cust_site_cd = @custSiteCd, @incident_emails = @incidentEmails; " +
        "SELECT @final_site_id AS SiteId, RTRIM(@sql_message) AS Message;";

    /// <summary>usp_site_comments with the parameters of the legacy SiteComponent.SaveSiteComment (comment type SITE).</summary>
    private const string SaveCommentProcedure = "dbo.usp_site_comments";

    /// <summary>The sort keys of the result grid and their site columns.</summary>
    private static readonly Dictionary<string, Expression<Func<SearchRow, string?>>> SortColumns = new(StringComparer.Ordinal)
    {
        ["siteName"] = r => r.Site.SiteName,
        ["siteAddr1"] = r => r.Site.SiteAddress1,
        ["siteCity"] = r => r.Site.SiteCity,
        ["siteState"] = r => r.Site.SiteState,
        ["siteZip"] = r => r.Site.SiteZip,
        ["siteCountry"] = r => r.Site.SiteCountry,
        ["sitePhoneNum"] = r => r.Site.SitePhoneNumber,
        ["storeNum"] = r => r.Site.StoreNumber,
        ["custSiteCd"] = r => r.Site.CustomerSiteCode,
        ["activeInd"] = r => r.Site.ActiveIndicator,
    };

    // ---- Search ----

    public Task<int> CountAsync(SiteSearchCriteria criteria, CancellationToken ct = default) =>
        Filter(criteria).CountAsync(ct);

    public async Task<IReadOnlyList<SiteSummaryDto>> SearchAsync(SiteSearchCriteria criteria, CancellationToken ct = default)
    {
        var joinsClient = JoinsClient(criteria.Mode);
        var ordered = Order(Filter(criteria), criteria);
        var rows = await (
                from row in ordered
                join country in context.Set<Country>() on row.Site.SiteCountry equals country.CountryCode into countries
                from country in countries.DefaultIfEmpty()
                select new SiteSummaryDto
                {
                    SiteId = row.Site.SiteId,
                    SiteName = row.Site.SiteName.TrimEnd(),
                    SiteAddr1 = row.Site.SiteAddress1!.TrimEnd(),
                    SiteAddr2 = row.Site.SiteAddress2!.TrimEnd(),
                    SiteCity = row.Site.SiteCity!.TrimEnd(),
                    SiteState = row.Site.SiteState!.TrimEnd(),
                    SiteZip = row.Site.SiteZip!.TrimEnd(),
                    SiteCountry = row.Site.SiteCountry.TrimEnd(),
                    CountryName = country!.CountryName.TrimEnd(),
                    SitePhoneNum = row.Site.SitePhoneNumber!.TrimEnd(),
                    StoreNum = row.Site.StoreNumber!.TrimEnd(),
                    CustSiteCd = row.Site.CustomerSiteCode!.TrimEnd(),
                    ActiveInd = row.Site.ActiveIndicator,
                    SiteLockedInd = row.Site.SiteLockedIndicator,
                    ZipMask = country.ZipMask!.TrimEnd() == "" ? null : country.ZipMask!.TrimEnd(),
                    PhoneMask = country.PhoneMask!.TrimEnd() == "" ? null : country.PhoneMask!.TrimEnd(),
                    ClientUid = row.ClientUserId,
                    CaLocationCd = row.LocationCode,
                })
            .Skip(criteria.Skip)
            .Take(criteria.PageSize)
            .ToListAsync(ct);
        if (joinsClient || rows.Count == 0)
        {
            return rows;
        }

        // The client code and location code of the page's sites (one site_client row per site).
        var ids = rows.Select(r => r.SiteId).Distinct().ToArray();
        var links = await context.Set<SiteClient>()
            .Where(l => ids.Contains(l.SiteId))
            .OrderBy(l => l.SiteId)
            .ThenBy(l => l.ClientUserId)
            .Select(l => new SiteClientLink(l.SiteId, l.ClientUserId.TrimEnd(), l.CaLocationCode!.TrimEnd()))
            .ToListAsync(ct);
        var first = links.GroupBy(l => l.SiteId).ToDictionary(g => g.Key, g => g.First());
        foreach (var row in rows)
        {
            if (first.TryGetValue(row.SiteId, out var link))
            {
                row.ClientUid = link.ClientUid;
                row.CaLocationCd = link.CaLocationCd;
            }
        }

        return rows;
    }

    private static bool JoinsClient(SiteSearchMode mode) =>
        mode is SiteSearchMode.AssignedClient or SiteSearchMode.LocationCode or SiteSearchMode.SiteCode;

    /// <summary>The rows and WHERE of a search option (legacy SiteComponent SQL_GetSite* queries, prefix LIKE).</summary>
    private IQueryable<SearchRow> Filter(SiteSearchCriteria criteria)
    {
        var sites = context.Set<Site>().Select(s => new SearchRow { Site = s, ClientUserId = null, LocationCode = null });
        var clients =
            from client in context.Set<SiteClient>()
            join site in context.Set<Site>() on client.SiteId equals site.SiteId
            select new SearchRow { Site = site, Client = client, ClientUserId = client.ClientUserId.TrimEnd(), LocationCode = client.CaLocationCode!.TrimEnd() };
        switch (criteria.Mode)
        {
            case SiteSearchMode.SiteId:
                var siteId = int.Parse(criteria.Value, NumberStyles.None, CultureInfo.InvariantCulture);
                return sites.Where(r => r.Site.SiteId == siteId);
            case SiteSearchMode.AssignedClient:
                var clientUserId = Cut(criteria.Value, 40);
                return clients.Where(r => r.Client!.ClientUserId == clientUserId);
            case SiteSearchMode.LocationCode:
                var locationPattern = Prefix(criteria.Value, 50);
                return clients.Where(r => EF.Functions.Like(r.Client!.CaLocationCode, locationPattern, "\\"));
            case SiteSearchMode.SiteCode:
                var codePattern = Prefix(criteria.Value, 20);
                return clients.Where(r => EF.Functions.Like(r.Client!.CustomerSiteCode, codePattern, "\\"));
            case SiteSearchMode.SiteCountry:
                var country = Cut(criteria.Value, 3);
                return sites.Where(r => r.Site.SiteCountry == country);
            case SiteSearchMode.SiteName:
                var namePattern = Prefix(criteria.Value, 50);
                return sites.Where(r => EF.Functions.Like(r.Site.SiteName, namePattern, "\\"));
            case SiteSearchMode.SitePhone:
                var phonePattern = Prefix(criteria.Value, 20);
                return sites.Where(r => EF.Functions.Like(r.Site.SitePhoneNumber, phonePattern, "\\") && r.Site.SitePhoneNumber != "");
            case SiteSearchMode.SiteZip:
                var zipPattern = Prefix(criteria.Value, 10);
                return sites.Where(r => EF.Functions.Like(r.Site.SiteZip, zipPattern, "\\"));
            case SiteSearchMode.StoreNumber:
                var storePattern = Prefix(criteria.Value, 15);
                return sites.Where(r => EF.Functions.Like(r.Site.StoreNumber, storePattern, "\\") && r.Site.StoreNumber != "");
            default:
                throw new ArgumentOutOfRangeException(nameof(criteria), criteria.Mode, "Unknown site search option.");
        }
    }

    /// <summary>The ORDER BY of the search option, or of the grid column the user sorted.</summary>
    private static IOrderedQueryable<SearchRow> Order(IQueryable<SearchRow> rows, SiteSearchCriteria criteria)
    {
        if (criteria.SortBy is { } sortBy)
        {
            // SQL Server refuses a column twice in ORDER BY: the site id only breaks ties of the other columns (ascending).
            if (SortColumns.TryGetValue(sortBy, out var column))
            {
                return (criteria.Descending ? rows.OrderByDescending(column) : rows.OrderBy(column)).ThenBy(r => r.Site.SiteId);
            }

            return criteria.Descending ? rows.OrderByDescending(r => r.Site.SiteId) : rows.OrderBy(r => r.Site.SiteId);
        }

        return criteria.Mode switch
        {
            SiteSearchMode.LocationCode => rows.OrderBy(r => r.Client!.CaLocationCode).ThenBy(r => r.Site.StoreNumber).ThenBy(r => r.Site.SiteId),
            SiteSearchMode.SiteCode => rows.OrderBy(r => r.Client!.CustomerSiteCode).ThenBy(r => r.Site.StoreNumber).ThenBy(r => r.Site.SiteId),
            SiteSearchMode.SiteName => rows.OrderBy(r => r.Site.SiteName).ThenBy(r => r.Site.SiteId),
            SiteSearchMode.SitePhone => rows.OrderBy(r => r.Site.SitePhoneNumber).ThenBy(r => r.Site.SiteId),
            SiteSearchMode.SiteZip => rows.OrderBy(r => r.Site.SiteZip).ThenBy(r => r.Site.SiteName).ThenBy(r => r.Site.SiteId),
            SiteSearchMode.StoreNumber => rows.OrderBy(r => r.Site.StoreNumber).ThenBy(r => r.Site.SiteId),
            _ => rows.OrderBy(r => r.Site.SiteId),
        };
    }

    // ---- Site form ----

    public async Task<SiteDto?> FindAsync(int siteId, CancellationToken ct = default)
    {
        var site = await (
                from s in context.Set<Site>()
                where s.SiteId == siteId
                join country in context.Set<Country>() on s.SiteCountry equals country.CountryCode into countries
                from country in countries.DefaultIfEmpty()
                join status in context.Set<Status>() on new { Code = s.StatusCode, Type = s.StatusTypeIndicator } equals new { Code = status.StatusCd, Type = status.StatusTypeInd } into statuses
                from status in statuses.DefaultIfEmpty()
                join type in context.Set<SiteType>() on s.SiteTypeCode equals type.SiteTypeCode into types
                from type in types.DefaultIfEmpty()
                join business in context.Set<SiteBusiness>() on s.SiteBusinessId equals (int?)business.SiteBusinessId into businesses
                from business in businesses.DefaultIfEmpty()
                join zone in context.Set<Zone>() on s.Zone equals (short?)zone.ZoneId into zones
                from zone in zones.DefaultIfEmpty()
                from client in context.Set<SiteClient>().Where(x => x.SiteId == siteId && x.SiteId == s.SiteId).OrderBy(x => x.ClientUserId).Take(1).DefaultIfEmpty()
                from approved in context.Set<CherwellApprovedClient>()
                    .Where(a => a.ClientUserId == client!.ClientUserId)
                    .OrderBy(a => a.ActiveIndicator == "Y" ? 0 : 1)
                    .ThenBy(a => a.RecordId)
                    .Take(1)
                    .DefaultIfEmpty()
                select new SiteDto
                {
                    SiteId = s.SiteId,
                    SiteName = s.SiteName.TrimEnd(),
                    SiteAddr1 = s.SiteAddress1!.TrimEnd(),
                    SiteAddr2 = s.SiteAddress2!.TrimEnd(),
                    SiteCity = s.SiteCity!.TrimEnd(),
                    SiteState = s.SiteState!.TrimEnd(),
                    SiteZip = s.SiteZip!.TrimEnd(),
                    SiteCountry = s.SiteCountry.TrimEnd(),
                    CountryName = country!.CountryName.TrimEnd(),
                    UsTerritoryInd = (country.UsTerritoryInd!.TrimEnd() == "" ? null : country.UsTerritoryInd!.TrimEnd()) ?? "N",
                    ZipMask = country.ZipMask!.TrimEnd() == "" ? null : country.ZipMask!.TrimEnd(),
                    PhoneMask = country.PhoneMask!.TrimEnd() == "" ? null : country.PhoneMask!.TrimEnd(),
                    SitePhoneNum = s.SitePhoneNumber!.TrimEnd(),
                    StoreNum = s.StoreNumber!.TrimEnd(),
                    CustSiteCd = s.CustomerSiteCode!.TrimEnd(),
                    Nickname = s.Nickname!.TrimEnd(),
                    StatusCd = s.StatusCode.TrimEnd(),
                    StatusDesc = status!.StatusDesc.TrimEnd(),
                    SiteTypeCd = s.SiteTypeCode.TrimEnd(),
                    SiteTypeDesc = type!.SiteTypeDescription.TrimEnd(),
                    SiteBusinessId = s.SiteBusinessId,
                    SiteBusinessDesc = business!.SiteBusinessDescription.TrimEnd(),
                    ActiveInd = s.ActiveIndicator,
                    SiteLockedInd = s.SiteLockedIndicator,
                    ClientUid = client!.ClientUserId.TrimEnd(),
                    ClientId = (int?)approved!.ClientId,
                    ClientName = approved.ClientName!.TrimEnd(),
                    CaLocationCd = client.CaLocationCode!.TrimEnd(),
                    IncidentEmails = client.IncidentEmails,
                    Zone = (int?)s.Zone,
                    ZoneDesc = zone!.ZoneDesc.TrimEnd(),
                    DispatchZone = (int?)s.DispatchZone,
                    Latitude = s.Latitude == null ? null : s.Latitude!.Value.ToString(),
                    Longitude = s.Longitude == null ? null : s.Longitude!.Value.ToString(),
                    EnteredBy = s.EnteredBy,
                    CreatedDt = s.CreatedDateTime,
                    LastUpdateUserId = s.LastUpdateUserId,
                    LastUpdateDt = s.LastUpdateDateTime,
                    RowVersion = s.RowVersion,
                })
            .FirstOrDefaultAsync(ct);
        if (site is null)
        {
            return null;
        }

        var names = await EmployeeNames.LoadAsync(context, [site.EnteredBy, site.LastUpdateUserId], ct);
        site.EnteredByName = EmployeeNames.AuditName(site.EnteredBy, names);
        site.LastUpdateUserName = EmployeeNames.AuditName(site.LastUpdateUserId, names);
        return site;
    }

    public Task<string?> FindLockedIndAsync(int siteId, CancellationToken ct = default) =>
        context.Set<Site>().Where(s => s.SiteId == siteId).Select(s => (string?)s.SiteLockedIndicator).SingleOrDefaultAsync(ct);

    public Task<SiteCountryFacts?> FindCountryAsync(string country, CancellationToken ct = default)
    {
        var code = Cut(country, 3);
        return context.Set<Country>()
            .Where(c => c.CountryCode == code)
            .Select(c => new SiteCountryFacts(
                c.CountryCode.TrimEnd(),
                c.ZipMask!.TrimEnd() == "" ? null : c.ZipMask!.TrimEnd(),
                c.PhoneMask!.TrimEnd() == "" ? null : c.PhoneMask!.TrimEnd(),
                (c.UsTerritoryInd!.TrimEnd() == "" ? null : c.UsTerritoryInd!.TrimEnd()) ?? "N",
                c.ActiveInd == "Y"))
            .FirstOrDefaultAsync(ct);
    }

    public async Task<IReadOnlyList<SiteCountryOption>> GetCountriesAsync(CancellationToken ct = default) =>
        await context.Set<Country>()
            .Where(c => c.ActiveInd == "Y")
            .OrderBy(c => c.CountryName)
            .ThenBy(c => c.CountryCode)
            .Select(c => new SiteCountryOption(
                c.CountryCode.TrimEnd(),
                c.CountryName.TrimEnd(),
                c.ZipMask!.TrimEnd() == "" ? null : c.ZipMask!.TrimEnd(),
                c.PhoneMask!.TrimEnd() == "" ? null : c.PhoneMask!.TrimEnd(),
                (c.UsTerritoryInd!.TrimEnd() == "" ? null : c.UsTerritoryInd!.TrimEnd()) ?? "N"))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<SiteCodeOption>> GetSearchCountriesAsync(CancellationToken ct = default) =>
        await context.Set<Country>()
            .Where(c => context.Set<Site>().Any(s => s.SiteCountry == c.CountryCode))
            .OrderBy(c => c.CountryName)
            .ThenBy(c => c.CountryCode)
            .Select(c => new SiteCodeOption(c.CountryCode.TrimEnd(), c.CountryName.TrimEnd()))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<SiteClientOption>> GetClientsAsync(CancellationToken ct = default) =>
        await context.Set<CherwellApprovedClient>()
            .Where(a => a.ActiveIndicator == "Y")
            .OrderBy(a => a.ClientName)
            .ThenBy(a => a.ClientUserId)
            .Select(a => new SiteClientOption(a.ClientId, a.ClientUserId.TrimEnd(), a.ClientName!.TrimEnd(), a.LocationPrefix.TrimEnd()))
            .ToListAsync(ct);

    public Task<SiteClientFacts?> FindClientAsync(string clientUid, CancellationToken ct = default)
    {
        var code = Cut(clientUid, 40);
        return context.Set<CherwellApprovedClient>()
            .Where(a => a.ClientUserId == code)
            .OrderBy(a => a.ActiveIndicator == "Y" ? 0 : 1)
            .ThenBy(a => a.RecordId)
            .Select(a => new SiteClientFacts(a.ClientId, a.ClientUserId.TrimEnd(), a.ClientName!.TrimEnd(), a.ActiveIndicator == "Y"))
            .FirstOrDefaultAsync(ct);
    }

    /// <summary>The client's active site statuses, or all active site statuses when the client has none (legacy IF EXISTS / ELSE).</summary>
    public async Task<IReadOnlyList<SiteLookupCode>> GetStatusesAsync(int clientId, string clientUid, CancellationToken ct = default)
    {
        var code = Cut(clientUid, 28);
        if (await context.Set<ClientSiteStatus>().AnyAsync(c => c.ClientId == clientId && c.ClientUid == code && c.ActiveInd == "Y", ct))
        {
            return await (
                    from status in context.Set<Status>()
                    join client in context.Set<ClientSiteStatus>()
                        on new { Code = status.StatusCd, Type = status.StatusTypeInd } equals new { Code = client.StatusCd, Type = client.StatusTypeInd }
                    where client.ClientId == clientId && client.ClientUid == code && status.StatusTypeInd == "SITE"
                        && status.ActiveInd == "Y" && client.ActiveInd == "Y"
                    orderby status.StatusDesc
                    select new SiteLookupCode(status.StatusCd.TrimEnd(), status.StatusDesc.TrimEnd(), client.DefaultInd.TrimEnd()))
                .ToListAsync(ct);
        }

        return await context.Set<Status>()
            .Where(s => s.ActiveInd == "Y" && s.StatusTypeInd == "SITE")
            .OrderBy(s => s.StatusDesc)
            .Select(s => new SiteLookupCode(s.StatusCd.TrimEnd(), s.StatusDesc.TrimEnd(), "N"))
            .ToListAsync(ct);
    }

    /// <summary>The client's active site types, or all active site types when the client has none (legacy IF EXISTS / ELSE).</summary>
    public async Task<IReadOnlyList<SiteLookupCode>> GetSiteTypesAsync(int clientId, string clientUid, CancellationToken ct = default)
    {
        var code = Cut(clientUid, 28);
        if (await context.Set<ClientSiteType>().AnyAsync(c => c.ClientId == clientId && c.ClientUid == code && c.ActiveInd == "Y", ct))
        {
            return await (
                    from type in context.Set<SiteType>()
                    join client in context.Set<ClientSiteType>() on type.SiteTypeCode equals client.SiteTypeCd
                    where client.ClientId == clientId && client.ClientUid == code && type.ActiveIndicator == "Y" && client.ActiveInd == "Y"
                    orderby type.SiteTypeDescription
                    select new SiteLookupCode(type.SiteTypeCode.TrimEnd(), type.SiteTypeDescription.TrimEnd(), client.DefaultInd.TrimEnd()))
                .ToListAsync(ct);
        }

        return await context.Set<SiteType>()
            .Where(t => t.ActiveIndicator == "Y")
            .OrderBy(t => t.SiteTypeDescription)
            .Select(t => new SiteLookupCode(t.SiteTypeCode.TrimEnd(), t.SiteTypeDescription.TrimEnd(), "N"))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<SiteBusinessOption>> GetBusinessesAsync(int clientId, string clientUid, CancellationToken ct = default)
    {
        var code = Cut(clientUid, 28);
        return await (
                from client in context.Set<ClientSiteBusiness>()
                join business in context.Set<SiteBusiness>() on client.SiteBusinessId equals business.SiteBusinessId
                where client.ClientId == clientId && client.ClientUserId == code && client.ActiveIndicator == "Y"
                orderby business.SiteBusinessDescription
                select new SiteBusinessOption(client.SiteBusinessId, business.SiteBusinessDescription.TrimEnd()))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<SiteCityOption>> FindCitiesAsync(string zip, bool canada, CancellationToken ct = default)
    {
        if (canada)
        {
            var canadaZip = Cut(zip, 6);
            return await context.Set<ZipCodeCanada>()
                .Where(z => z.Zip == canadaZip)
                .OrderBy(z => z.City)
                .Select(z => new SiteCityOption(z.City.TrimEnd(), z.State.TrimEnd(), false))
                .ToListAsync(ct);
        }

        var usZip = Cut(zip, 5);
        return await context.Set<ZipCodeUs>()
            .Where(z => z.Zip == usZip)
            .OrderBy(z => z.City)
            .Select(z => new SiteCityOption(z.City.TrimEnd(), z.State.TrimEnd(), z.LastLine == "L"))
            .ToListAsync(ct);
    }

    public async Task<SiteZoneFacts> GetZoneAsync(string zip, string country, CancellationToken ct = default)
    {
        var zipCode = Cut(zip, 9);
        var countryCode = Cut(country, 3);

        // Raw anchor row only: EF has no FROM-less SELECT for the scalar functions; the rest is LINQ.
        var row = await context.Database.SqlQuery<int>($"SELECT 1 AS [Value]")
            .Select(_ => new
            {
                Zone = (int?)DatabaseFunctions.GetRegion(zipCode, countryCode),
                ZoneDescription = context.Set<Zone>()
                    .Where(z => (short?)z.ZoneId == DatabaseFunctions.GetRegion(zipCode, countryCode))
                    .Select(z => z.ZoneDesc.TrimEnd())
                    .FirstOrDefault(),
                DispatchZone = (int?)DatabaseFunctions.GetDispatchZone(zipCode, countryCode),
            })
            .FirstOrDefaultAsync(ct);
        return new SiteZoneFacts(row?.Zone, row?.ZoneDescription, row?.DispatchZone);
    }

    public Task<SiteLocationMatch?> FindLocationCodeAsync(string locationCode, int excludeSiteId, CancellationToken ct = default)
    {
        var code = Cut(locationCode, 50);
        return (
                from client in context.Set<SiteClient>()
                join site in context.Set<Site>() on client.SiteId equals site.SiteId into sites
                from site in sites.DefaultIfEmpty()
                where client.CaLocationCode == code && client.SiteId != excludeSiteId
                orderby client.SiteId
                select new SiteLocationMatch(client.SiteId, site!.SiteName.TrimEnd()))
            .FirstOrDefaultAsync(ct);
    }

    // ---- Site contacts ----

    public async Task<IReadOnlyList<SiteContactSummary>> GetContactsAsync(int siteId, CancellationToken ct = default) =>
        await (
                from link in context.Set<SiteContact>()
                join contact in context.Set<Contact>() on link.ContactId equals contact.ContactId
                join type in context.Set<ContactType>() on contact.ContactTypeCode equals type.ContactTypeCd
                where link.SiteId == siteId
                orderby contact.ContactId
                select new SiteContactSummary(
                    contact.ContactId,
                    (contact.ContactFirstName == null && contact.ContactLastName == null ? contact.ContactName : contact.ContactFirstName)!.TrimEnd(),
                    contact.ContactLastName!.TrimEnd(),
                    contact.TitleDescription!.TrimEnd(),
                    contact.VendorUserId!.TrimEnd(),
                    contact.ContactTypeCode.TrimEnd(),
                    type.ContactTypeDesc.TrimEnd(),
                    contact.ContactEmailAddress,
                    contact.ActiveIndicator ?? "Y"))
            .ToListAsync(ct);

    public async Task<SiteContactDto?> FindContactAsync(int siteId, int contactId, CancellationToken ct = default)
    {
        var employees = context.Set<Employee>();
        var contact = await (
                from link in context.Set<SiteContact>()
                join c in context.Set<Contact>() on link.ContactId equals c.ContactId
                where link.SiteId == siteId && link.ContactId == contactId
                select new SiteContactDto
                {
                    ContactId = c.ContactId,
                    SiteId = link.SiteId,
                    ContactFirstName = (c.ContactFirstName == null && c.ContactLastName == null ? c.ContactName : c.ContactFirstName)!.TrimEnd(),
                    ContactLastName = c.ContactLastName!.TrimEnd(),
                    ContactTypeCd = c.ContactTypeCode.TrimEnd(),
                    TitleDesc = c.TitleDescription!.TrimEnd(),
                    VndrUserId = c.VendorUserId!.TrimEnd(),
                    ContactEmailAddr = c.ContactEmailAddress,
                    ContactAddr1 = c.ContactAddress1,
                    ContactAddr2 = c.ContactAddress2,
                    ContactCity = c.ContactCity,
                    ContactState = c.ContactState!.TrimEnd(),
                    ContactZip = c.ContactZip!.TrimEnd(),
                    ContactCountry = c.ContactCountry.TrimEnd(),
                    ActiveInd = c.ActiveIndicator ?? "Y",
                    LastUpdateUserId = c.LastUpdateUserId,
                    LastUpdateDt = c.LastUpdateDateTime,
                    LastUpdateUserName = employees
                        .Where(u => u.EmployeeId == c.LastUpdateUserId)
                        .Select(u => u.EmployeeId.ToString() + " - " + u.LastName.TrimEnd() + ", " + u.FirstName.TrimEnd())
                        .FirstOrDefault(),
                    RowVersion = c.RowVersion,
                })
            .FirstOrDefaultAsync(ct);
        if (contact is null)
        {
            return null;
        }

        contact.Phones = await context.Set<ContactPhone>()
            .Where(p => p.ContactId == contactId)
            .OrderBy(p => p.ContactPhoneNumberId)
            .Select(p => new SiteContactPhoneDto
            {
                ContactPhoneNumId = p.ContactPhoneNumberId,
                ContactPhoneTypeInd = p.ContactPhoneTypeIndicator.TrimEnd(),
                ContactPhoneNum = p.ContactPhoneNumber.TrimEnd(),
                ContactPhoneExt = p.ContactPhoneExtension!.TrimEnd(),
                RowVersion = p.RowVersion,
            })
            .ToListAsync(ct);
        return contact;
    }

    public async Task<IReadOnlyList<SiteCodeOption>> GetContactTypesAsync(CancellationToken ct = default) =>
        await context.Set<ContactType>()
            .Where(t => t.ActiveInd == "Y" && !OrderContactTypes.Contains(t.ContactTypeCd))
            .OrderBy(t => t.ContactTypeCd)
            .Select(t => new SiteCodeOption(t.ContactTypeCd.TrimEnd(), t.ContactTypeDesc.TrimEnd()))
            .ToListAsync(ct);

    // ---- Site comments and history ----

    public Task<SiteCommentDto?> FindCommentAsync(int siteId, CancellationToken ct = default)
    {
        var employees = context.Set<Employee>();
        return context.Set<SiteCommentView>()
            .Where(c => c.SiteId == siteId)
            .OrderBy(c => c.CommentTypeCode)
            .Select(c => new SiteCommentDto
            {
                SiteId = c.SiteId,
                Comments = c.Comments,
                LastUpdateUserId = c.LastUpdateUserId,
                LastUpdateUserName = employees
                    .Where(u => u.EmployeeId == c.LastUpdateUserId)
                    .Select(u => u.EmployeeId.ToString() + " - " + u.LastName.TrimEnd() + ", " + u.FirstName.TrimEnd())
                    .FirstOrDefault(),
                LastUpdateDt = c.LastUpdateDateTime,
                RowVersion = c.RowVersion,
            })
            .FirstOrDefaultAsync(ct);
    }

    /// <summary>Legacy SQL_GetSiteHistory, ordered by the change date.</summary>
    public async Task<IReadOnlyList<SiteHistoryEntry>> GetHistoryAsync(int siteId, CancellationToken ct = default)
    {
        var employees = context.Set<Employee>();
        return await context.Set<SiteChange>()
            .Where(h => h.SiteId == siteId)
            .OrderBy(h => h.LastChangedDateTime)
            .Select(h => new SiteHistoryEntry
            {
                LastChangedDt = h.LastChangedDateTime,
                OldSiteName = h.OldSiteName!.TrimEnd(),
                NewSiteName = h.NewSiteName!.TrimEnd(),
                OldSiteAddr1 = h.OldSiteAddress1!.TrimEnd(),
                NewSiteAddr1 = h.NewSiteAddress1!.TrimEnd(),
                OldSiteCity = h.OldSiteCity!.TrimEnd(),
                NewSiteCity = h.NewSiteCity!.TrimEnd(),
                OldSiteState = h.OldSiteState!.TrimEnd(),
                NewSiteState = h.NewSiteState!.TrimEnd(),
                OldSiteZip = h.OldSiteZip!.TrimEnd(),
                NewSiteZip = h.NewSiteZip!.TrimEnd(),
                OldStoreNum = h.OldStoreNumber!.TrimEnd(),
                NewStoreNum = h.NewStoreNumber!.TrimEnd(),
                OldSitePhoneNum = h.OldSitePhoneNumber!.TrimEnd(),
                NewSitePhoneNum = h.NewSitePhoneNumber!.TrimEnd(),
                OldSiteCountry = h.OldSiteCountry!.TrimEnd(),
                NewSiteCountry = h.NewSiteCountry!.TrimEnd(),
                OldStatusCd = h.OldStatusCode!.TrimEnd(),
                NewStatusCd = h.NewStatusCode!.TrimEnd(),
                ReasonCd = h.ReasonCode!.TrimEnd(),
                LastUpdateUserId = h.LastUpdateUserId,
                LastUpdatedBy = employees
                    .Where(u => u.EmployeeId == h.LastUpdateUserId)
                    .Select(u => u.EmployeeId.ToString() + " - " + u.LastName.TrimEnd() + ", " + u.FirstName.TrimEnd())
                    .FirstOrDefault(),
                LastUpdateDt = h.LastUpdateDateTime,
                OldActiveInd = h.OldActiveIndicator,
                NewActiveInd = h.NewActiveIndicator,
            })
            .ToListAsync(ct);
    }

    // ---- Writes ----

    public Task<int> SaveAsync(SiteSaveValues values, byte[]? rowVersion, int userId, CancellationToken ct = default) =>
        Translate(async () =>
        {
            // Text is passed as the legacy screen passes it: an empty box is '' (usp_site turns most of them into NULL).
            var parameters = new DynamicParameters();
            parameters.Add("siteId", values.SiteId);
            parameters.Add("siteName", Ansi(values.SiteName, 50));
            parameters.Add("addr1", Ansi(values.SiteAddr1, 100));
            parameters.Add("addr2", Ansi(values.SiteAddr2 ?? string.Empty, 100));
            parameters.Add("city", Ansi(values.SiteCity ?? string.Empty, 35));
            parameters.Add("state", Ansi(values.SiteState ?? string.Empty, 3));
            parameters.Add("zip", Ansi(values.SiteZip, 9));
            parameters.Add("phone", Ansi(values.SitePhoneNum ?? string.Empty, 20));
            parameters.Add("country", Ansi(values.SiteCountry, 3));
            parameters.Add("storeNum", Ansi(values.StoreNum ?? string.Empty, 15));
            parameters.Add("userId", userId);
            parameters.Add("statusCd", Ansi(values.StatusCd, 3));
            parameters.Add("rowVersion", rowVersion, DbType.Binary, size: 8);
            parameters.Add("active", Ansi(values.ActiveInd, 1));
            parameters.Add("businessId", values.SiteBusinessId ?? 0);
            parameters.Add("locationCd", Ansi(values.CaLocationCd ?? string.Empty, 50));
            parameters.Add("typeCd", Ansi(values.SiteTypeCd, 3));
            parameters.Add("locked", Ansi(values.SiteLockedInd, 1));
            parameters.Add("clientUid", Ansi(values.ClientUid ?? string.Empty, 40));
            parameters.Add("nickname", Ansi(values.Nickname ?? string.Empty, 50));
            parameters.Add("custSiteCd", Ansi(values.CustSiteCd ?? string.Empty, 20));
            parameters.Add("incidentEmails", Ansi(values.IncidentEmails ?? string.Empty, 200));

            var outcome = (await dapper.QueryAsync<SaveOutcome>(SaveSiteSql, parameters, ct: ct)).FirstOrDefault()
                ?? throw new InvalidOperationException("usp_site returned no result.");
            return outcome.Message switch
            {
                "INSERT" or "UPDATE" when outcome.SiteId is > 0 => outcome.SiteId.Value,

                // The site was deleted after it was read; usp_site may already have written site_client, so roll back.
                "NO OPERATION DONE" => throw new ConcurrencyConflictException("The site was deleted since it was read."),
                _ => throw new InvalidOperationException($"usp_site did not save the site ({outcome.Message})."),
            };
        });

    /// <summary>The contact, then its site_contact link (two statements, as usp_site_contacts runs them), with one date.</summary>
    public Task<int> InsertContactAsync(int siteId, SiteContactValues values, int userId, CancellationToken ct = default) =>
        Translate(async () =>
        {
            var now = await DatabaseNowAsync(ct);
            var contact = new Contact
            {
                ContactFirstName = Cut(values.FirstName, 30),
                ContactLastName = Cut(values.LastName, 30),
                ContactCountry = Cut(values.Country, 3)!,
                ContactAddress1 = Cut(values.Addr1, 100),
                ContactTypeCode = Cut(values.ContactTypeCd, 3)!,
                ContactAddress2 = Cut(values.Addr2, 100),
                ContactCity = Cut(values.City, 35),
                ContactState = Cut(values.State, 3),
                ContactZip = Cut(values.Zip, 9),
                ContactEmailAddress = Cut(values.EmailAddr, 50),
                TitleDescription = Cut(values.TitleDesc, 50),
                LastUpdateUserId = userId,
                LastUpdateDateTime = now,
                VendorUserId = Cut(values.VndrUserId, 20),
                ActiveIndicator = Cut(values.ActiveInd, 1),
            };
            await InsertAsync(contact, ct);
            await InsertAsync(new SiteContact { SiteId = siteId, ContactId = contact.ContactId, LastUpdateUserId = userId, LastUpdateDateTime = now }, ct);
            return contact.ContactId;
        });

    public Task UpdateContactAsync(int contactId, SiteContactValues values, byte[] rowVersion, int userId, CancellationToken ct = default) =>
        Translate(async () =>
        {
            var firstName = Cut(values.FirstName, 30);
            var lastName = Cut(values.LastName, 30);
            var country = Cut(values.Country, 3)!;
            var address1 = Cut(values.Addr1, 100);
            var typeCode = Cut(values.ContactTypeCd, 3)!;
            var address2 = Cut(values.Addr2, 100);
            var city = Cut(values.City, 35);
            var state = Cut(values.State, 3);
            var zip = Cut(values.Zip, 9);
            var email = Cut(values.EmailAddr, 50);
            var title = Cut(values.TitleDesc, 50);
            var vendorUserId = Cut(values.VndrUserId, 20);
            var active = Cut(values.ActiveInd, 1);
            var updated = await context.Set<Contact>()
                .Where(c => c.ContactId == contactId && c.RowVersion == rowVersion)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(c => c.ContactFirstName, firstName)
                        .SetProperty(c => c.ContactLastName, lastName)
                        .SetProperty(c => c.ContactCountry, country)
                        .SetProperty(c => c.ContactAddress1, address1)
                        .SetProperty(c => c.ContactTypeCode, typeCode)
                        .SetProperty(c => c.ContactAddress2, address2)
                        .SetProperty(c => c.ContactCity, city)
                        .SetProperty(c => c.ContactState, state)
                        .SetProperty(c => c.ContactZip, zip)
                        .SetProperty(c => c.ContactEmailAddress, email)
                        .SetProperty(c => c.TitleDescription, title)
                        .SetProperty(c => c.LastUpdateUserId, userId)
                        .SetProperty(c => c.LastUpdateDateTime, c => DateTime.Now)
                        .SetProperty(c => c.VendorUserId, vendorUserId)
                        .SetProperty(c => c.ActiveIndicator, active),
                    ct);
            return updated > 0 ? updated : throw new ConcurrencyConflictException("The contact was changed or deleted since it was read.");
        });

    /// <summary>The site link, the phones, then the contact (three statements in this order, as usp_site_contacts runs them).</summary>
    public Task DeleteContactAsync(int siteId, int contactId, CancellationToken ct = default) =>
        Translate(async () =>
            await context.Set<SiteContact>().Where(l => l.SiteId == siteId && l.ContactId == contactId).ExecuteDeleteAsync(ct)
            + await context.Set<ContactPhone>().Where(p => p.ContactId == contactId).ExecuteDeleteAsync(ct)
            + await context.Set<Contact>().Where(c => c.ContactId == contactId).ExecuteDeleteAsync(ct));

    public Task SavePhonesAsync(int contactId, IReadOnlyList<SiteContactPhoneValues> phones, int userId, CancellationToken ct = default) =>
        Translate(async () =>
        {
            var keep = phones.Where(p => p.ContactPhoneNumId > 0).Select(p => p.ContactPhoneNumId).ToArray();
            await context.Set<ContactPhone>()
                .Where(p => p.ContactId == contactId && !keep.Contains(p.ContactPhoneNumberId))
                .ExecuteDeleteAsync(ct);

            foreach (var phone in phones)
            {
                var type = Cut(phone.TypeInd, 3)!;
                var number = Cut(phone.Number, 20)!;
                var extension = Cut(phone.Extension, 10);
                if (phone.ContactPhoneNumId > 0)
                {
                    var id = phone.ContactPhoneNumId;
                    var rowVersion = phone.RowVersion;

                    // curr_timestamp = NULL matches no row, so a phone without a rowVersion is a conflict.
                    var updated = rowVersion is null
                        ? 0
                        : await context.Set<ContactPhone>()
                            .Where(p => p.ContactPhoneNumberId == id && p.ContactId == contactId && p.RowVersion == rowVersion)
                            .ExecuteUpdateAsync(
                                setters => setters
                                    .SetProperty(p => p.ContactPhoneNumber, number)
                                    .SetProperty(p => p.ContactPhoneTypeIndicator, type)
                                    .SetProperty(p => p.ContactPhoneExtension, extension)
                                    .SetProperty(p => p.LastUpdateUserId, userId)
                                    .SetProperty(p => p.LastUpdateDateTime, p => DateTime.Now),
                                ct);
                    if (updated == 0)
                    {
                        throw new ConcurrencyConflictException("A phone number of the contact was changed or deleted since it was read.");
                    }
                }
                else
                {
                    await InsertAsync(
                        new ContactPhone
                        {
                            ContactId = contactId,
                            ContactPhoneNumber = number,
                            ContactPhoneTypeIndicator = type,
                            ContactPhoneExtension = extension,
                            LastUpdateUserId = userId,
                            LastUpdateDateTime = await DatabaseNowAsync(ct),
                        },
                        ct);
                }
            }

            return phones.Count;
        });

    public Task SaveCommentAsync(int siteId, string comments, byte[]? rowVersion, int userId, CancellationToken ct = default) =>
        Translate(async () =>
        {
            // Error 50010 (a changed comment, or a comment added by someone else) is raised by the procedure.
            var message = await RunCommentProcedureAsync(siteId, comments, rowVersion, userId, "A", ct);
            return message switch
            {
                // INCORRECT UPDATE: several comment rows of the site were updated; the legacy screen saved it as well.
                "INSERT" or "UPDATE" or "INCORRECT UPDATE" => 1,
                _ => throw new InvalidOperationException($"usp_site_comments did not save the comment ({message})."),
            };
        });

    public Task DeleteCommentAsync(int siteId, int userId, CancellationToken ct = default) =>
        Translate(async () =>
        {
            var message = await RunCommentProcedureAsync(siteId, string.Empty, rowVersion: null, userId, "D", ct);
            return message == "DELETE" ? 1 : throw new InvalidOperationException($"usp_site_comments did not delete the comment ({message}).");
        });

    private async Task<string?> RunCommentProcedureAsync(int siteId, string comments, byte[]? rowVersion, int userId, string mode, CancellationToken ct)
    {
        var parameters = new DynamicParameters();
        parameters.Add("site_id", siteId);
        parameters.Add("comment_type_cd", Ansi(SiteText.CommentTypeCd, 16));
        parameters.Add("comments", Ansi(comments, SiteText.CommentMaxLength));
        parameters.Add("last_update_userid", userId);
        parameters.Add("sql_message", dbType: DbType.AnsiString, direction: ParameterDirection.Output, size: 100);
        parameters.Add("Mode", Ansi(mode, 1));
        parameters.Add("curr_timestamp", rowVersion, DbType.Binary, size: 8);
        await dapper.ExecuteAsync(SaveCommentProcedure, parameters, CommandType.StoredProcedure, ct);

        // RTRIM of the legacy batch: trailing spaces only.
        return parameters.Get<string?>("sql_message")?.TrimEnd(' ');
    }

    /// <summary>Inserts one row (its own statement) and stops tracking it, so the request's shared context keeps nothing.</summary>
    private async Task InsertAsync<TEntity>(TEntity entity, CancellationToken ct)
        where TEntity : class
    {
        context.Add(entity);
        try
        {
            await context.SaveChangesAsync(ct);
        }
        finally
        {
            context.Entry(entity).State = EntityState.Detached;
        }
    }

    /// <summary>The database clock (GETDATE()) the legacy INSERT statements wrote; raw because EF has no FROM-less SELECT.</summary>
    private Task<DateTime> DatabaseNowAsync(CancellationToken ct) =>
        context.Database.SqlQuery<DateTime>($"SELECT GETDATE() AS [Value]").SingleAsync(ct);

    /// <summary>The LIKE pattern of a prefix search, sized like the legacy parameter.</summary>
    private static string Prefix(string value, int length) => Cut(EscapeLike(value) + "%", (length * 2) + 1)!;

    private static string EscapeLike(string value) =>
        value.Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal)
            .Replace("[", "\\[", StringComparison.Ordinal);

    /// <summary>The value cut to the legacy parameter size (the sized ANSI parameter truncated longer text silently).</summary>
    private static string? Cut(string? value, int length) => value is { Length: var size } && size > length ? value[..length] : value;

    private static DbString Ansi(string? value, int length) => new() { Value = value, IsAnsi = true, Length = length };

    /// <summary>SQL errors as the application's exceptions (duplicate key, foreign key, legacy concurrency error 50010).</summary>
    private static async Task<T> Translate<T>(Func<Task<T>> action)
    {
        try
        {
            return await action();
        }
        catch (SqlException ex) when (Map(ex) is { } mapped)
        {
            throw mapped;
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException sql)
        {
            // An EF insert wraps the SqlException: surface what the plain statement surfaced.
            if (Map(sql) is { } mapped)
            {
                throw mapped;
            }

            ExceptionDispatchInfo.Capture(sql).Throw();
            throw;
        }
    }

    private static Exception? Map(SqlException exception) =>
        Is(exception, 2601, 2627) ? new DuplicateKeyException("A row with the same key already exists.", exception)
        : Is(exception, 547) ? new ReferenceConstraintException("A foreign key rejected the change.", exception)
        : exception.Message.Contains("50010", StringComparison.Ordinal) ? new ConcurrencyConflictException("The row was changed since it was read.", exception)
        : null;

    private static bool Is(SqlException exception, params int[] numbers) =>
        numbers.Contains(exception.Number)
        || numbers.Any(n => exception.Message.StartsWith(n.ToString(CultureInfo.InvariantCulture) + ":", StringComparison.Ordinal));

    /// <summary>A site of a search, with its site_client row when the search option joins it.</summary>
    private sealed class SearchRow
    {
        public Site Site { get; init; } = null!;

        public SiteClient? Client { get; init; }

        public string? ClientUserId { get; init; }

        public string? LocationCode { get; init; }
    }

    private sealed class SaveOutcome
    {
        public int? SiteId { get; set; }

        public string? Message { get; set; }
    }
}
