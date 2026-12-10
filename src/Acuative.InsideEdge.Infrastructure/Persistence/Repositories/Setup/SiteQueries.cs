using System.Data;
using System.Globalization;
using Acuative.InsideEdge.Application.Common.Exceptions;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Dapper;
using Microsoft.Data.SqlClient;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Repositories.Setup;

/// <summary>
/// Parameterized SQL of the Sites screen and its Site Contacts, Site Comments and Site History popups over the legacy
/// site, site_client, country, status, site_type, site_business, client_site_*, chw_approved_clients, zone,
/// zipcode_us, zipcode_canada, contact, site_contact, contact_phone_num, site_comments and site_chg tables (shared with
/// the running WinForms application; no schema change). A site is saved by the legacy procedure usp_site, so the rows
/// (site_chg history, site_client, region and dispatch zone) are the ones the WinForms screen writes; a site comment is
/// saved by usp_site_comments. The site contact writes are the statements of usp_site_contacts and
/// usp_contact_phone_num, matching curr_timestamp where the legacy procedures do.
/// </summary>
public sealed class SiteQueries(IDapperContext dapper) : ISiteQueries, ISiteStore
{
    /// <summary>The order contact types (O-*): the legacy ContactScreen shows them on the order screen only.</summary>
    private static readonly string[] OrderContactTypes = ["O-P", "O-T", "O-R"];

    private const string SummaryColumns =
        "s.[site_id] AS SiteId, RTRIM(s.[site_name]) AS SiteName, RTRIM(s.[site_addr_1]) AS SiteAddr1, RTRIM(s.[site_addr_2]) AS SiteAddr2, " +
        "RTRIM(s.[site_city]) AS SiteCity, RTRIM(s.[site_state]) AS SiteState, RTRIM(s.[site_zip]) AS SiteZip, RTRIM(s.[site_country]) AS SiteCountry, " +
        "RTRIM(c.[country_name]) AS CountryName, RTRIM(s.[site_phone_num]) AS SitePhoneNum, RTRIM(s.[store_num]) AS StoreNum, " +
        "RTRIM(s.[cust_site_cd]) AS CustSiteCd, s.[active_ind] AS ActiveInd, ISNULL(s.[site_locked_ind], 'N') AS SiteLockedInd, " +
        "NULLIF(RTRIM(c.[zip_mask]), '') AS ZipMask, NULLIF(RTRIM(c.[phone_mask]), '') AS PhoneMask";

    private const string FromSite = "FROM [dbo].[site] s";

    private const string FromSiteClient = "FROM [dbo].[site_client] sc INNER JOIN [dbo].[site] s ON s.[site_id] = sc.[site_id]";

    private const string UserName =
        "(SELECT CONVERT(varchar(11), u.[emp_id]) + ' - ' + RTRIM(u.[emp_last_name]) + ', ' + RTRIM(u.[emp_first_name]) FROM [dbo].[employee] u WHERE u.[emp_id] = {0}.[last_update_userid])";

    /// <summary>
    /// usp_site with the parameters of the legacy SiteComponent.SaveSiteDetails (no @site_phone_ext; @zone and
    /// @dispatch_zone are computed by the procedure from the zip and country).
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
    private const string SaveCommentSql =
        "DECLARE @sql_message varchar(100); " +
        "EXEC [dbo].[usp_site_comments] @site_id = @siteId, @comment_type_cd = @typeCd, @comments = @comments, @last_update_userid = @userId, " +
        "@sql_message = @sql_message OUTPUT, @Mode = @mode, @curr_timestamp = @rowVersion; " +
        "SELECT RTRIM(@sql_message);";

    // ---- Search ----

    public async Task<int> CountAsync(SiteSearchCriteria criteria, CancellationToken ct = default)
    {
        var search = Build(criteria);
        return await dapper.ExecuteScalarAsync<int>($"SELECT COUNT(*) {search.From} WHERE {search.Where};", search.Parameters, ct: ct);
    }

    public async Task<IReadOnlyList<SiteSummaryDto>> SearchAsync(SiteSearchCriteria criteria, CancellationToken ct = default)
    {
        var search = Build(criteria);
        search.Parameters.Add("skip", criteria.Skip);
        search.Parameters.Add("take", criteria.PageSize);
        var clientColumns = search.JoinsClient ? ", RTRIM(sc.[client_uid]) AS ClientUid, RTRIM(sc.[ca_location_cd]) AS CaLocationCd" : string.Empty;
        var rows = await dapper.QueryAsync<SiteSummaryDto>(
            $"SELECT {SummaryColumns}{clientColumns} {search.From} LEFT JOIN [dbo].[country] c ON c.[country] = s.[site_country] " +
            $"WHERE {search.Where} ORDER BY {search.OrderBy} OFFSET @skip ROWS FETCH NEXT @take ROWS ONLY;",
            search.Parameters,
            ct: ct);
        if (search.JoinsClient || rows.Count == 0)
        {
            return rows;
        }

        // The client code and location code of the page's sites (one site_client row per site).
        var links = await dapper.QueryAsync<SiteClientLink>(
            "SELECT [site_id] AS SiteId, RTRIM([client_uid]) AS ClientUid, RTRIM([ca_location_cd]) AS CaLocationCd " +
            "FROM [dbo].[site_client] WHERE [site_id] IN @ids ORDER BY [site_id], [client_uid];",
            new { ids = rows.Select(r => r.SiteId).Distinct().ToArray() },
            ct: ct);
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

    /// <summary>The FROM, WHERE and ORDER BY of a search option (legacy SiteComponent SQL_GetSite* queries, prefix LIKE).</summary>
    internal static SiteSearchSql Build(SiteSearchCriteria criteria)
    {
        var parameters = new DynamicParameters();
        SiteSearchSql search;
        switch (criteria.Mode)
        {
            case SiteSearchMode.SiteId:
                parameters.Add("siteId", int.Parse(criteria.Value, NumberStyles.None, CultureInfo.InvariantCulture));
                search = new SiteSearchSql(FromSite, "s.[site_id] = @siteId", "s.[site_id]", parameters, JoinsClient: false);
                break;
            case SiteSearchMode.AssignedClient:
                parameters.Add("value", Ansi(criteria.Value, 40));
                search = new SiteSearchSql(FromSiteClient, "sc.[client_uid] = @value", "s.[site_id]", parameters, JoinsClient: true);
                break;
            case SiteSearchMode.LocationCode:
                parameters.Add("value", Prefix(criteria.Value, 50));
                search = new SiteSearchSql(FromSiteClient, "sc.[ca_location_cd] LIKE @value ESCAPE '\\'", "sc.[ca_location_cd], s.[store_num], s.[site_id]", parameters, JoinsClient: true);
                break;
            case SiteSearchMode.SiteCode:
                parameters.Add("value", Prefix(criteria.Value, 20));
                search = new SiteSearchSql(FromSiteClient, "sc.[cust_site_cd] LIKE @value ESCAPE '\\'", "sc.[cust_site_cd], s.[store_num], s.[site_id]", parameters, JoinsClient: true);
                break;
            case SiteSearchMode.SiteCountry:
                parameters.Add("value", Ansi(criteria.Value, 3));
                search = new SiteSearchSql(FromSite, "s.[site_country] = @value", "s.[site_id]", parameters, JoinsClient: false);
                break;
            case SiteSearchMode.SiteName:
                parameters.Add("value", Prefix(criteria.Value, 50));
                search = new SiteSearchSql(FromSite, "s.[site_name] LIKE @value ESCAPE '\\'", "s.[site_name], s.[site_id]", parameters, JoinsClient: false);
                break;
            case SiteSearchMode.SitePhone:
                parameters.Add("value", Prefix(criteria.Value, 20));
                search = new SiteSearchSql(FromSite, "s.[site_phone_num] LIKE @value ESCAPE '\\' AND s.[site_phone_num] <> ''", "s.[site_phone_num], s.[site_id]", parameters, JoinsClient: false);
                break;
            case SiteSearchMode.SiteZip:
                parameters.Add("value", Prefix(criteria.Value, 10));
                search = new SiteSearchSql(FromSite, "s.[site_zip] LIKE @value ESCAPE '\\'", "s.[site_zip], s.[site_name], s.[site_id]", parameters, JoinsClient: false);
                break;
            case SiteSearchMode.StoreNumber:
                parameters.Add("value", Prefix(criteria.Value, 15));
                search = new SiteSearchSql(FromSite, "s.[store_num] LIKE @value ESCAPE '\\' AND s.[store_num] <> ''", "s.[store_num], s.[site_id]", parameters, JoinsClient: false);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(criteria), criteria.Mode, "Unknown site search option.");
        }

        return criteria.SortBy is { } sortBy ? search with { OrderBy = SortOrder(sortBy, criteria.Descending) } : search;
    }

    private static string SortOrder(string sortBy, bool descending)
    {
        var direction = descending ? "DESC" : "ASC";
        var column = sortBy switch
        {
            "siteName" => "s.[site_name]",
            "siteAddr1" => "s.[site_addr_1]",
            "siteCity" => "s.[site_city]",
            "siteState" => "s.[site_state]",
            "siteZip" => "s.[site_zip]",
            "siteCountry" => "s.[site_country]",
            "sitePhoneNum" => "s.[site_phone_num]",
            "storeNum" => "s.[store_num]",
            "custSiteCd" => "s.[cust_site_cd]",
            "activeInd" => "s.[active_ind]",
            _ => null,
        };

        // SQL Server refuses a column twice in ORDER BY: the site id only breaks ties of the other columns.
        return column is null ? $"s.[site_id] {direction}" : $"{column} {direction}, s.[site_id]";
    }

    // ---- Site form ----

    public async Task<SiteDto?> FindAsync(int siteId, CancellationToken ct = default)
    {
        var site = (await dapper.QueryAsync<SiteDto>(
            "SELECT s.[site_id] AS SiteId, RTRIM(s.[site_name]) AS SiteName, RTRIM(s.[site_addr_1]) AS SiteAddr1, RTRIM(s.[site_addr_2]) AS SiteAddr2, " +
            "RTRIM(s.[site_city]) AS SiteCity, RTRIM(s.[site_state]) AS SiteState, RTRIM(s.[site_zip]) AS SiteZip, RTRIM(s.[site_country]) AS SiteCountry, " +
            "RTRIM(c.[country_name]) AS CountryName, ISNULL(NULLIF(RTRIM(c.[us_territory_ind]), ''), 'N') AS UsTerritoryInd, " +
            "NULLIF(RTRIM(c.[zip_mask]), '') AS ZipMask, NULLIF(RTRIM(c.[phone_mask]), '') AS PhoneMask, " +
            "RTRIM(s.[site_phone_num]) AS SitePhoneNum, RTRIM(s.[store_num]) AS StoreNum, RTRIM(s.[cust_site_cd]) AS CustSiteCd, RTRIM(s.[nickname]) AS Nickname, " +
            "RTRIM(s.[status_cd]) AS StatusCd, RTRIM(st.[status_desc]) AS StatusDesc, RTRIM(s.[site_type_cd]) AS SiteTypeCd, RTRIM(t.[site_type_desc]) AS SiteTypeDesc, " +
            "s.[site_business_id] AS SiteBusinessId, RTRIM(b.[site_business_desc]) AS SiteBusinessDesc, " +
            "s.[active_ind] AS ActiveInd, ISNULL(s.[site_locked_ind], 'N') AS SiteLockedInd, " +
            "RTRIM(sc.[client_uid]) AS ClientUid, chw.[client_id] AS ClientId, RTRIM(chw.[client_name]) AS ClientName, " +
            "RTRIM(sc.[ca_location_cd]) AS CaLocationCd, sc.[incident_emails] AS IncidentEmails, " +
            "CAST(s.[zone] AS int) AS Zone, RTRIM(z.[zone_desc]) AS ZoneDesc, CAST(s.[dispatch_zone] AS int) AS DispatchZone, " +
            "CONVERT(varchar(20), s.[latitude]) AS Latitude, CONVERT(varchar(20), s.[longitude]) AS Longitude, " +
            "s.[entered_by] AS EnteredBy, CAST(s.[created_dt] AS datetime2) AS CreatedDt, s.[last_update_userid] AS LastUpdateUserId, " +
            "s.[last_update_dt] AS LastUpdateDt, s.[curr_timestamp] AS RowVersion " +
            "FROM [dbo].[site] s " +
            "LEFT JOIN [dbo].[country] c ON c.[country] = s.[site_country] " +
            "LEFT JOIN [dbo].[status] st ON st.[status_cd] = s.[status_cd] AND st.[status_type_ind] = s.[status_type_ind] " +
            "LEFT JOIN [dbo].[site_type] t ON t.[site_type_cd] = s.[site_type_cd] " +
            "LEFT JOIN [dbo].[site_business] b ON b.[site_business_id] = s.[site_business_id] " +
            "LEFT JOIN [dbo].[zone] z ON z.[zone] = s.[zone] " +
            "OUTER APPLY (SELECT TOP (1) x.[client_uid], x.[ca_location_cd], x.[incident_emails] FROM [dbo].[site_client] x " +
            "WHERE x.[site_id] = s.[site_id] ORDER BY x.[client_uid]) sc " +
            "OUTER APPLY (SELECT TOP (1) a.[client_id], a.[client_name] FROM [dbo].[chw_approved_clients] a WHERE a.[client_uid] = sc.[client_uid] " +
            "ORDER BY CASE WHEN a.[active_ind] = 'Y' THEN 0 ELSE 1 END, a.[rec_id]) chw " +
            "WHERE s.[site_id] = @siteId;",
            new { siteId },
            ct: ct)).FirstOrDefault();
        if (site is null)
        {
            return null;
        }

        var names = await EmployeeNames.LoadAsync(dapper, [site.EnteredBy, site.LastUpdateUserId], ct);
        site.EnteredByName = EmployeeNames.AuditName(site.EnteredBy, names);
        site.LastUpdateUserName = EmployeeNames.AuditName(site.LastUpdateUserId, names);
        return site;
    }

    public Task<string?> FindLockedIndAsync(int siteId, CancellationToken ct = default) =>
        dapper.QuerySingleOrDefaultAsync<string?>(
            "SELECT ISNULL([site_locked_ind], 'N') FROM [dbo].[site] WHERE [site_id] = @siteId;", new { siteId }, ct: ct);

    public async Task<SiteCountryFacts?> FindCountryAsync(string country, CancellationToken ct = default) =>
        (await dapper.QueryAsync<SiteCountryFacts>(
            "SELECT RTRIM([country]) AS CountryCode, NULLIF(RTRIM([zip_mask]), '') AS ZipMask, NULLIF(RTRIM([phone_mask]), '') AS PhoneMask, " +
            "ISNULL(NULLIF(RTRIM([us_territory_ind]), ''), 'N') AS UsTerritoryInd, CAST(CASE WHEN [active_ind] = 'Y' THEN 1 ELSE 0 END AS bit) AS IsActive " +
            "FROM [dbo].[country] WHERE [country] = @country;",
            new { country = Ansi(country, 3) },
            ct: ct)).FirstOrDefault();

    public Task<IReadOnlyList<SiteCountryOption>> GetCountriesAsync(CancellationToken ct = default) =>
        dapper.QueryAsync<SiteCountryOption>(
            "SELECT RTRIM([country]) AS CountryCode, RTRIM([country_name]) AS CountryName, NULLIF(RTRIM([zip_mask]), '') AS ZipMask, " +
            "NULLIF(RTRIM([phone_mask]), '') AS PhoneMask, ISNULL(NULLIF(RTRIM([us_territory_ind]), ''), 'N') AS UsTerritoryInd " +
            "FROM [dbo].[country] WHERE [active_ind] = 'Y' ORDER BY [country_name], [country];",
            ct: ct);

    public Task<IReadOnlyList<SiteCodeOption>> GetSearchCountriesAsync(CancellationToken ct = default) =>
        dapper.QueryAsync<SiteCodeOption>(
            "SELECT RTRIM(c.[country]) AS Code, RTRIM(c.[country_name]) AS Description FROM [dbo].[country] c " +
            "WHERE EXISTS (SELECT 1 FROM [dbo].[site] s WHERE s.[site_country] = c.[country]) ORDER BY c.[country_name], c.[country];",
            ct: ct);

    public Task<IReadOnlyList<SiteClientOption>> GetClientsAsync(CancellationToken ct = default) =>
        dapper.QueryAsync<SiteClientOption>(
            "SELECT [client_id] AS ClientId, RTRIM([client_uid]) AS ClientUid, RTRIM([client_name]) AS ClientName, RTRIM([location_prefix]) AS LocationPrefix " +
            "FROM [dbo].[chw_approved_clients] WHERE [active_ind] = 'Y' ORDER BY [client_name], [client_uid];",
            ct: ct);

    public async Task<SiteClientFacts?> FindClientAsync(string clientUid, CancellationToken ct = default) =>
        (await dapper.QueryAsync<SiteClientFacts>(
            "SELECT TOP (1) [client_id] AS ClientId, RTRIM([client_uid]) AS ClientUid, RTRIM([client_name]) AS ClientName, " +
            "CAST(CASE WHEN [active_ind] = 'Y' THEN 1 ELSE 0 END AS bit) AS IsActive " +
            "FROM [dbo].[chw_approved_clients] WHERE [client_uid] = @clientUid ORDER BY CASE WHEN [active_ind] = 'Y' THEN 0 ELSE 1 END, [rec_id];",
            new { clientUid = Ansi(clientUid, 40) },
            ct: ct)).FirstOrDefault();

    public Task<IReadOnlyList<SiteLookupCode>> GetStatusesAsync(int clientId, string clientUid, CancellationToken ct = default) =>
        dapper.QueryAsync<SiteLookupCode>(
            "IF EXISTS (SELECT 1 FROM [dbo].[client_site_status] WHERE [client_id] = @clientId AND [client_uid] = @clientUid AND [active_ind] = 'Y') " +
            "SELECT RTRIM(s.[status_cd]) AS Code, RTRIM(s.[status_desc]) AS Description, ISNULL(RTRIM(css.[default_ind]), 'N') AS DefaultInd " +
            "FROM [dbo].[status] s INNER JOIN [dbo].[client_site_status] css ON s.[status_cd] = css.[status_cd] AND s.[status_type_ind] = css.[status_type_ind] " +
            "WHERE css.[client_id] = @clientId AND css.[client_uid] = @clientUid AND s.[status_type_ind] = 'SITE' AND s.[active_ind] = 'Y' AND css.[active_ind] = 'Y' " +
            "ORDER BY s.[status_desc]; " +
            "ELSE SELECT RTRIM([status_cd]) AS Code, RTRIM([status_desc]) AS Description, 'N' AS DefaultInd " +
            "FROM [dbo].[status] WHERE [active_ind] = 'Y' AND [status_type_ind] = 'SITE' ORDER BY [status_desc];",
            new { clientId, clientUid = Ansi(clientUid, 28) },
            ct: ct);

    public Task<IReadOnlyList<SiteLookupCode>> GetSiteTypesAsync(int clientId, string clientUid, CancellationToken ct = default) =>
        dapper.QueryAsync<SiteLookupCode>(
            "IF EXISTS (SELECT 1 FROM [dbo].[client_site_type] WHERE [client_id] = @clientId AND [client_uid] = @clientUid AND [active_ind] = 'Y') " +
            "SELECT RTRIM(st.[site_type_cd]) AS Code, RTRIM(st.[site_type_desc]) AS Description, ISNULL(RTRIM(cst.[default_ind]), 'N') AS DefaultInd " +
            "FROM [dbo].[site_type] st INNER JOIN [dbo].[client_site_type] cst ON st.[site_type_cd] = cst.[site_type_cd] " +
            "WHERE cst.[client_id] = @clientId AND cst.[client_uid] = @clientUid AND st.[active_ind] = 'Y' AND cst.[active_ind] = 'Y' " +
            "ORDER BY st.[site_type_desc]; " +
            "ELSE SELECT RTRIM([site_type_cd]) AS Code, RTRIM([site_type_desc]) AS Description, 'N' AS DefaultInd " +
            "FROM [dbo].[site_type] WHERE [active_ind] = 'Y' ORDER BY [site_type_desc];",
            new { clientId, clientUid = Ansi(clientUid, 28) },
            ct: ct);

    public Task<IReadOnlyList<SiteBusinessOption>> GetBusinessesAsync(int clientId, string clientUid, CancellationToken ct = default) =>
        dapper.QueryAsync<SiteBusinessOption>(
            "SELECT csb.[site_business_id] AS SiteBusinessId, RTRIM(sb.[site_business_desc]) AS Description " +
            "FROM [dbo].[client_site_business] csb INNER JOIN [dbo].[site_business] sb ON sb.[site_business_id] = csb.[site_business_id] " +
            "WHERE csb.[client_id] = @clientId AND csb.[client_uid] = @clientUid AND csb.[active_ind] = 'Y' ORDER BY sb.[site_business_desc];",
            new { clientId, clientUid = Ansi(clientUid, 28) },
            ct: ct);

    public Task<IReadOnlyList<SiteCityOption>> FindCitiesAsync(string zip, bool canada, CancellationToken ct = default) =>
        canada
            ? dapper.QueryAsync<SiteCityOption>(
                "SELECT RTRIM([city]) AS City, RTRIM([state]) AS State, CAST(0 AS bit) AS Preferred FROM [dbo].[zipcode_canada] WHERE [zip] = @zip ORDER BY [city];",
                new { zip = Ansi(zip, 6) },
                ct: ct)
            : dapper.QueryAsync<SiteCityOption>(
                "SELECT RTRIM([city]) AS City, RTRIM([state]) AS State, CAST(CASE WHEN [last_line] = 'L' THEN 1 ELSE 0 END AS bit) AS Preferred " +
                "FROM [dbo].[zipcode_us] WHERE [zip] = @zip ORDER BY [city];",
                new { zip = Ansi(zip, 5) },
                ct: ct);

    public async Task<SiteZoneFacts> GetZoneAsync(string zip, string country, CancellationToken ct = default)
    {
        var row = (await dapper.QueryAsync<ZoneRow>(
            "SELECT CAST(r.[zone] AS int) AS Zone, RTRIM(z.[zone_desc]) AS ZoneDesc, CAST([dbo].[f_get_dispatch_zone](@zip, @country) AS int) AS DispatchZone " +
            "FROM (SELECT [dbo].[f_get_region](@zip, @country) AS [zone]) r LEFT JOIN [dbo].[zone] z ON z.[zone] = r.[zone];",
            new { zip = Ansi(zip, 9), country = Ansi(country, 3) },
            ct: ct)).FirstOrDefault();
        return new SiteZoneFacts(row?.Zone, row?.ZoneDesc, row?.DispatchZone);
    }

    public async Task<SiteLocationMatch?> FindLocationCodeAsync(string locationCode, int excludeSiteId, CancellationToken ct = default) =>
        (await dapper.QueryAsync<SiteLocationMatch>(
            "SELECT TOP (1) sc.[site_id] AS SiteId, RTRIM(s.[site_name]) AS SiteName FROM [dbo].[site_client] sc " +
            "LEFT JOIN [dbo].[site] s ON s.[site_id] = sc.[site_id] WHERE sc.[ca_location_cd] = @code AND sc.[site_id] <> @siteId ORDER BY sc.[site_id];",
            new { code = Ansi(locationCode, 50), siteId = excludeSiteId },
            ct: ct)).FirstOrDefault();

    // ---- Site contacts ----

    public Task<IReadOnlyList<SiteContactSummary>> GetContactsAsync(int siteId, CancellationToken ct = default) =>
        dapper.QueryAsync<SiteContactSummary>(
            "SELECT c.[contact_id] AS ContactId, " +
            "RTRIM(CASE WHEN c.[contact_first_name] IS NULL AND c.[contact_last_name] IS NULL THEN c.[contact_name] ELSE c.[contact_first_name] END) AS ContactFirstName, " +
            "RTRIM(c.[contact_last_name]) AS ContactLastName, RTRIM(c.[title_desc]) AS TitleDesc, RTRIM(c.[vndr_user_id]) AS VndrUserId, " +
            "RTRIM(c.[contact_type_cd]) AS ContactTypeCd, RTRIM(t.[contact_type_desc]) AS ContactTypeDesc, c.[contact_email_addr] AS ContactEmailAddr, " +
            "ISNULL(c.[active_ind], 'Y') AS ActiveInd " +
            "FROM [dbo].[site_contact] sc INNER JOIN [dbo].[contact] c ON c.[contact_id] = sc.[contact_id] " +
            "INNER JOIN [dbo].[contact_type] t ON t.[contact_type_cd] = c.[contact_type_cd] " +
            "WHERE sc.[site_id] = @siteId ORDER BY c.[contact_id];",
            new { siteId },
            ct: ct);

    public async Task<SiteContactDto?> FindContactAsync(int siteId, int contactId, CancellationToken ct = default)
    {
        var contact = (await dapper.QueryAsync<SiteContactDto>(
            "SELECT c.[contact_id] AS ContactId, sc.[site_id] AS SiteId, " +
            "RTRIM(CASE WHEN c.[contact_first_name] IS NULL AND c.[contact_last_name] IS NULL THEN c.[contact_name] ELSE c.[contact_first_name] END) AS ContactFirstName, " +
            "RTRIM(c.[contact_last_name]) AS ContactLastName, RTRIM(c.[contact_type_cd]) AS ContactTypeCd, RTRIM(c.[title_desc]) AS TitleDesc, " +
            "RTRIM(c.[vndr_user_id]) AS VndrUserId, c.[contact_email_addr] AS ContactEmailAddr, " +
            "c.[contact_addr_1] AS ContactAddr1, c.[contact_addr_2] AS ContactAddr2, c.[contact_city] AS ContactCity, RTRIM(c.[contact_state]) AS ContactState, " +
            "RTRIM(c.[contact_zip]) AS ContactZip, RTRIM(c.[contact_country]) AS ContactCountry, ISNULL(c.[active_ind], 'Y') AS ActiveInd, " +
            "c.[last_update_userid] AS LastUpdateUserId, c.[last_update_dt] AS LastUpdateDt, " + string.Format(CultureInfo.InvariantCulture, UserName, "c") + " AS LastUpdateUserName, " +
            "c.[curr_timestamp] AS RowVersion " +
            "FROM [dbo].[site_contact] sc INNER JOIN [dbo].[contact] c ON c.[contact_id] = sc.[contact_id] " +
            "WHERE sc.[site_id] = @siteId AND sc.[contact_id] = @contactId;",
            new { siteId, contactId },
            ct: ct)).FirstOrDefault();
        if (contact is null)
        {
            return null;
        }

        contact.Phones = await dapper.QueryAsync<SiteContactPhoneDto>(
            "SELECT [contact_phone_num_id] AS ContactPhoneNumId, RTRIM([contact_phone_type_ind]) AS ContactPhoneTypeInd, RTRIM([contact_phone_num]) AS ContactPhoneNum, " +
            "RTRIM([contact_phone_ext]) AS ContactPhoneExt, [curr_timestamp] AS RowVersion " +
            "FROM [dbo].[contact_phone_num] WHERE [contact_id] = @contactId ORDER BY [contact_phone_num_id];",
            new { contactId },
            ct: ct);
        return contact;
    }

    public Task<IReadOnlyList<SiteCodeOption>> GetContactTypesAsync(CancellationToken ct = default) =>
        dapper.QueryAsync<SiteCodeOption>(
            "SELECT RTRIM([contact_type_cd]) AS Code, RTRIM([contact_type_desc]) AS Description FROM [dbo].[contact_type] " +
            "WHERE [active_ind] = 'Y' AND [contact_type_cd] NOT IN @orderTypes ORDER BY [contact_type_cd];",
            new { orderTypes = OrderContactTypes },
            ct: ct);

    // ---- Site comments and history ----

    public async Task<SiteCommentDto?> FindCommentAsync(int siteId, CancellationToken ct = default) =>
        (await dapper.QueryAsync<SiteCommentDto>(
            "SELECT TOP (1) sc.[site_id] AS SiteId, sc.[comments] AS Comments, sc.[last_update_userid] AS LastUpdateUserId, " +
            string.Format(CultureInfo.InvariantCulture, UserName, "sc") + " AS LastUpdateUserName, " +
            "sc.[last_update_dt] AS LastUpdateDt, sc.[curr_timestamp] AS RowVersion " +
            "FROM [dbo].[v_site_comments] sc WHERE sc.[site_id] = @siteId ORDER BY sc.[comment_type_cd];",
            new { siteId },
            ct: ct)).FirstOrDefault();

    /// <summary>Legacy SQL_GetSiteHistory (no ORDER BY, so the rows came in site_chg key order).</summary>
    public Task<IReadOnlyList<SiteHistoryEntry>> GetHistoryAsync(int siteId, CancellationToken ct = default) =>
        dapper.QueryAsync<SiteHistoryEntry>(
            "SELECT h.[last_changed_dt] AS LastChangedDt, RTRIM(h.[old_site_name]) AS OldSiteName, RTRIM(h.[new_site_name]) AS NewSiteName, " +
            "RTRIM(h.[old_site_addr_1]) AS OldSiteAddr1, RTRIM(h.[new_site_addr_1]) AS NewSiteAddr1, " +
            "RTRIM(h.[old_site_city]) AS OldSiteCity, RTRIM(h.[new_site_city]) AS NewSiteCity, " +
            "RTRIM(h.[old_site_state]) AS OldSiteState, RTRIM(h.[new_site_state]) AS NewSiteState, " +
            "RTRIM(h.[old_site_zip]) AS OldSiteZip, RTRIM(h.[new_site_zip]) AS NewSiteZip, " +
            "RTRIM(h.[old_store_num]) AS OldStoreNum, RTRIM(h.[new_store_num]) AS NewStoreNum, " +
            "RTRIM(h.[old_site_phone_num]) AS OldSitePhoneNum, RTRIM(h.[new_site_phone_num]) AS NewSitePhoneNum, " +
            "RTRIM(h.[old_site_country]) AS OldSiteCountry, RTRIM(h.[new_site_country]) AS NewSiteCountry, " +
            "RTRIM(h.[old_status_cd]) AS OldStatusCd, RTRIM(h.[new_status_cd]) AS NewStatusCd, RTRIM(h.[reason_cd]) AS ReasonCd, " +
            "h.[last_update_userid] AS LastUpdateUserId, " + string.Format(CultureInfo.InvariantCulture, UserName, "h") + " AS LastUpdatedBy, " +
            "h.[last_update_dt] AS LastUpdateDt, h.[old_active_ind] AS OldActiveInd, h.[new_active_ind] AS NewActiveInd " +
            "FROM [dbo].[site_chg] h WHERE h.[site_id] = @siteId ORDER BY h.[last_changed_dt];",
            new { siteId },
            ct: ct);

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

    public Task<int> InsertContactAsync(int siteId, SiteContactValues values, int userId, CancellationToken ct = default) =>
        Translate(async () => (await dapper.QueryAsync<int>(
            "DECLARE @contact_id int, @now datetime = GETDATE(); " +
            "INSERT INTO [dbo].[contact] ([contact_first_name], [contact_last_name], [contact_country], [contact_addr_1], [contact_type_cd], [contact_addr_2], " +
            "[contact_city], [contact_state], [contact_zip], [contact_email_addr], [title_desc], [last_update_userid], [last_update_dt], [vndr_user_id], [active_ind]) " +
            "VALUES (@firstName, @lastName, @country, @addr1, @typeCd, @addr2, @city, @state, @zip, @email, @title, @userId, @now, @vendorUserId, @active); " +
            "SET @contact_id = CAST(SCOPE_IDENTITY() AS int); " +
            "INSERT INTO [dbo].[site_contact] ([site_id], [contact_id], [last_update_userid], [last_update_dt]) VALUES (@siteId, @contact_id, @userId, @now); " +
            "SELECT @contact_id;",
            ContactParameters(values, userId, siteId),
            ct: ct)).Single());

    public Task UpdateContactAsync(int contactId, SiteContactValues values, byte[] rowVersion, int userId, CancellationToken ct = default) =>
        Translate(async () =>
        {
            var parameters = ContactParameters(values, userId, null);
            parameters.Add("contactId", contactId);
            parameters.Add("rowVersion", rowVersion, DbType.Binary, size: 8);
            var updated = await dapper.ExecuteAsync(
                "UPDATE [dbo].[contact] SET [contact_first_name] = @firstName, [contact_last_name] = @lastName, [contact_country] = @country, " +
                "[contact_addr_1] = @addr1, [contact_type_cd] = @typeCd, [contact_addr_2] = @addr2, [contact_city] = @city, [contact_state] = @state, " +
                "[contact_zip] = @zip, [contact_email_addr] = @email, [title_desc] = @title, [last_update_userid] = @userId, [last_update_dt] = GETDATE(), " +
                "[vndr_user_id] = @vendorUserId, [active_ind] = @active " +
                "WHERE [contact_id] = @contactId AND [curr_timestamp] = @rowVersion;",
                parameters,
                ct: ct);
            return updated > 0 ? updated : throw new ConcurrencyConflictException("The contact was changed or deleted since it was read.");
        });

    public Task DeleteContactAsync(int siteId, int contactId, CancellationToken ct = default) =>
        Translate(() => dapper.ExecuteAsync(
            "DELETE FROM [dbo].[site_contact] WHERE [site_id] = @siteId AND [contact_id] = @contactId; " +
            "DELETE FROM [dbo].[contact_phone_num] WHERE [contact_id] = @contactId; " +
            "DELETE FROM [dbo].[contact] WHERE [contact_id] = @contactId;",
            new { siteId, contactId },
            ct: ct));

    public Task SavePhonesAsync(int contactId, IReadOnlyList<SiteContactPhoneValues> phones, int userId, CancellationToken ct = default) =>
        Translate(async () =>
        {
            var keep = phones.Where(p => p.ContactPhoneNumId > 0).Select(p => p.ContactPhoneNumId).ToArray();
            await dapper.ExecuteAsync(
                keep.Length == 0
                    ? "DELETE FROM [dbo].[contact_phone_num] WHERE [contact_id] = @contactId;"
                    : "DELETE FROM [dbo].[contact_phone_num] WHERE [contact_id] = @contactId AND [contact_phone_num_id] NOT IN @keep;",
                new { contactId, keep },
                ct: ct);

            foreach (var phone in phones)
            {
                var parameters = new DynamicParameters();
                parameters.Add("contactId", contactId);
                parameters.Add("type", Ansi(phone.TypeInd, 3));
                parameters.Add("number", Ansi(phone.Number, 20));
                parameters.Add("extension", Ansi(phone.Extension, 10));
                parameters.Add("userId", userId);
                if (phone.ContactPhoneNumId > 0)
                {
                    parameters.Add("id", phone.ContactPhoneNumId);
                    parameters.Add("rowVersion", phone.RowVersion, DbType.Binary, size: 8);
                    var updated = await dapper.ExecuteAsync(
                        "UPDATE [dbo].[contact_phone_num] SET [contact_phone_num] = @number, [contact_phone_type_ind] = @type, [contact_phone_ext] = @extension, " +
                        "[last_update_userid] = @userId, [last_update_dt] = GETDATE() " +
                        "WHERE [contact_phone_num_id] = @id AND [contact_id] = @contactId AND [curr_timestamp] = @rowVersion;",
                        parameters,
                        ct: ct);
                    if (updated == 0)
                    {
                        throw new ConcurrencyConflictException("A phone number of the contact was changed or deleted since it was read.");
                    }
                }
                else
                {
                    await dapper.ExecuteAsync(
                        "INSERT INTO [dbo].[contact_phone_num] ([contact_id], [contact_phone_num], [contact_phone_type_ind], [contact_phone_ext], [last_update_userid], [last_update_dt]) " +
                        "VALUES (@contactId, @number, @type, @extension, @userId, GETDATE());",
                        parameters,
                        ct: ct);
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

    private Task<string?> RunCommentProcedureAsync(int siteId, string comments, byte[]? rowVersion, int userId, string mode, CancellationToken ct)
    {
        var parameters = new DynamicParameters();
        parameters.Add("siteId", siteId);
        parameters.Add("typeCd", Ansi(SiteText.CommentTypeCd, 16));
        parameters.Add("comments", Ansi(comments, SiteText.CommentMaxLength));
        parameters.Add("userId", userId);
        parameters.Add("mode", Ansi(mode, 1));
        parameters.Add("rowVersion", rowVersion, DbType.Binary, size: 8);
        return dapper.ExecuteScalarAsync<string>(SaveCommentSql, parameters, ct: ct);
    }

    /// <summary>usp_site_contacts stores blank text as NULL.</summary>
    private static DynamicParameters ContactParameters(SiteContactValues values, int userId, int? siteId)
    {
        var parameters = new DynamicParameters();
        parameters.Add("firstName", Ansi(values.FirstName, 30));
        parameters.Add("lastName", Ansi(values.LastName, 30));
        parameters.Add("country", Ansi(values.Country, 3));
        parameters.Add("addr1", Ansi(values.Addr1, 100));
        parameters.Add("typeCd", Ansi(values.ContactTypeCd, 3));
        parameters.Add("addr2", Ansi(values.Addr2, 100));
        parameters.Add("city", Ansi(values.City, 35));
        parameters.Add("state", Ansi(values.State, 3));
        parameters.Add("zip", Ansi(values.Zip, 9));
        parameters.Add("email", Ansi(values.EmailAddr, 50));
        parameters.Add("title", Ansi(values.TitleDesc, 50));
        parameters.Add("vendorUserId", Ansi(values.VndrUserId, 20));
        parameters.Add("active", Ansi(values.ActiveInd, 1));
        parameters.Add("userId", userId);
        if (siteId is { } id)
        {
            parameters.Add("siteId", id);
        }

        return parameters;
    }

    private static DbString Prefix(string value, int length) => Ansi(EscapeLike(value) + "%", (length * 2) + 1);

    private static string EscapeLike(string value) =>
        value.Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal)
            .Replace("[", "\\[", StringComparison.Ordinal);

    private static DbString Ansi(string? value, int length) => new() { Value = value, IsAnsi = true, Length = length };

    /// <summary>SQL errors as the application's exceptions (duplicate key, foreign key, legacy concurrency error 50010).</summary>
    private static async Task<T> Translate<T>(Func<Task<T>> action)
    {
        try
        {
            return await action();
        }
        catch (SqlException ex) when (Is(ex, 2601, 2627))
        {
            throw new DuplicateKeyException("A row with the same key already exists.", ex);
        }
        catch (SqlException ex) when (Is(ex, 547))
        {
            throw new ReferenceConstraintException("A foreign key rejected the change.", ex);
        }
        catch (SqlException ex) when (ex.Message.Contains("50010", StringComparison.Ordinal))
        {
            throw new ConcurrencyConflictException("The row was changed since it was read.", ex);
        }
    }

    private static bool Is(SqlException exception, params int[] numbers) =>
        numbers.Contains(exception.Number)
        || numbers.Any(n => exception.Message.StartsWith(n.ToString(CultureInfo.InvariantCulture) + ":", StringComparison.Ordinal));

    /// <summary>The FROM, WHERE, ORDER BY and parameters of one search.</summary>
    internal sealed record SiteSearchSql(string From, string Where, string OrderBy, DynamicParameters Parameters, bool JoinsClient);

    private sealed class SaveOutcome
    {
        public int? SiteId { get; set; }

        public string? Message { get; set; }
    }

    private sealed class ZoneRow
    {
        public int? Zone { get; set; }

        public string? ZoneDesc { get; set; }

        public int? DispatchZone { get; set; }
    }
}
