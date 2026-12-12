using System.Data;
using System.Globalization;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Utilities.Contracts;
using Acuative.InsideEdge.Application.Utilities.Persistence;
using Acuative.InsideEdge.Domain.Setup.Geography;
using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Dapper;
using Microsoft.EntityFrameworkCore;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Utilities.Queries;

/// <summary>
/// Site Utility. The reads are LINQ on the mapped site, site_client and employee tables (legacy
/// SQL_GET_ACTIVE_SITES_FOR_CLIENT_UID, SQL_GET_SITE_TO_ADD, SQL_ACTIVE_SITE_EXISTS, SQL_SITE_EXISTS_IN_SITE_CLIENT).
/// Save is the legacy procedure usp_i_u_site_siteclient, which reads the rows from XML shaped like the legacy
/// XmlSerializer output of List&lt;Site&gt; (ArrayOfSite/Site with the legacy column-named elements); a null value is left out
/// so the procedure reads NULL.
/// </summary>
public sealed class SiteUtilityQueries(AppDbContext context, IDapperContext dapper) : ISiteUtilityQueries, ISiteUtilityStore
{
    public async Task<IReadOnlyList<SiteUtilityRowDto>> GetSitesAsync(string clientUid, CancellationToken ct = default)
    {
        var rows = await (
                from s in context.Set<Site>()
                join sc in context.Set<SiteClient>() on s.SiteId equals sc.SiteId
                join entered in context.Set<Employee>() on s.EnteredBy equals entered.EmployeeId into enteredBy
                from entered in enteredBy.DefaultIfEmpty()
                join updated in context.Set<Employee>() on s.LastUpdateUserId equals updated.EmployeeId into updatedBy
                from updated in updatedBy.DefaultIfEmpty()
                where sc.ClientUserId == clientUid && s.ActiveIndicator == "Y"
                orderby s.SiteName, s.CustomerSiteCode
                select new SiteRead(s, sc, entered, updated))
            .AsNoTracking()
            .ToListAsync(ct);
        return rows.Select(ToRow).ToList();
    }

    public async Task<SiteUtilityRowDto?> GetSiteToAddAsync(int siteId, CancellationToken ct = default)
    {
        var row = await (
                from s in context.Set<Site>()
                join entered in context.Set<Employee>() on s.EnteredBy equals entered.EmployeeId into enteredBy
                from entered in enteredBy.DefaultIfEmpty()
                join updated in context.Set<Employee>() on s.LastUpdateUserId equals updated.EmployeeId into updatedBy
                from updated in updatedBy.DefaultIfEmpty()
                where s.SiteId == siteId && s.ActiveIndicator == "Y"
                select new SiteRead(s, null, entered, updated))
            .AsNoTracking()
            .FirstOrDefaultAsync(ct);
        return row is null ? null : ToRow(row);
    }

    public async Task<bool> CanAddAsync(int siteId, CancellationToken ct = default) =>
        await context.Set<Site>().AnyAsync(s => s.SiteId == siteId && s.ActiveIndicator == "Y", ct)
        && !await context.Set<SiteClient>().AnyAsync(sc => sc.SiteId == siteId, ct);

    public async Task<IReadOnlyList<int>> GetClientSiteIdsAsync(string clientUid, CancellationToken ct = default) =>
        await context.Set<SiteClient>().Where(sc => sc.ClientUserId == clientUid).Select(sc => sc.SiteId).ToListAsync(ct);

    public async Task<IReadOnlyList<int>> GetLockedSiteIdsAsync(IReadOnlyCollection<int> siteIds, CancellationToken ct = default) =>
        await context.Set<Site>().Where(s => siteIds.Contains(s.SiteId) && s.SiteLockedIndicator == "Y").Select(s => s.SiteId).ToListAsync(ct);

    public async Task<IReadOnlyList<UtilityCodeOption>> GetZonesAsync(CancellationToken ct = default) =>
        (await context.Set<Zone>().OrderBy(z => z.ZoneDesc).Select(z => new { z.ZoneId, z.ZoneDesc }).ToListAsync(ct))
        .Select(z => new UtilityCodeOption(z.ZoneId.ToString(CultureInfo.InvariantCulture), z.ZoneDesc.TrimEnd()))
        .ToList();

    public async Task<IReadOnlyList<UtilityCodeOption>> GetCountriesAsync(CancellationToken ct = default) =>
        (await context.Set<Country>().OrderBy(c => c.CountryName).Select(c => new { c.CountryCode, c.CountryName }).ToListAsync(ct))
        .Select(c => new UtilityCodeOption(c.CountryCode.TrimEnd(), c.CountryName.TrimEnd()))
        .ToList();

    public async Task SaveAsync(IReadOnlyList<SiteUtilityRowDto> rows, int userId, CancellationToken ct = default)
    {
        var parameters = new DynamicParameters();
        parameters.Add("@XMLString", SiteUtilityXml.Write(rows), DbType.Xml);
        parameters.Add("@empId", userId, DbType.Int32);
        await dapper.ExecuteAsync("dbo.usp_i_u_site_siteclient", parameters, CommandType.StoredProcedure, ct);
    }

    private static SiteUtilityRowDto ToRow(SiteRead read)
    {
        var s = read.Site;
        var sc = read.Client;
        return new SiteUtilityRowDto
        {
            SiteId = s.SiteId,
            SiteName = s.SiteName,
            Address1 = s.SiteAddress1,
            Address2 = s.SiteAddress2,
            City = s.SiteCity,
            State = s.SiteState?.TrimEnd(),
            Zip = s.SiteZip?.TrimEnd(),
            Phone = s.SitePhoneNumber?.TrimEnd(),
            PhoneExtension = s.SitePhoneExtension?.TrimEnd(),
            Country = s.SiteCountry?.TrimEnd(),
            StoreNumber = s.StoreNumber?.TrimEnd(),
            Zone = s.Zone,
            EnteredByName = EmployeeName(read.EnteredBy),
            CreatedDate = s.CreatedDateTime,
            LastUpdatedBy = EmployeeName(read.UpdatedBy),
            LastUpdateDate = s.LastUpdateDateTime,
            StatusCode = s.StatusCode?.TrimEnd(),
            StatusTypeIndicator = s.StatusTypeIndicator?.TrimEnd(),
            ActiveIndicator = s.ActiveIndicator?.TrimEnd(),
            DispatchZone = s.DispatchZone,
            SiteTypeCode = s.SiteTypeCode?.TrimEnd(),
            SiteBusinessId = s.SiteBusinessId,
            SiteLockedIndicator = s.SiteLockedIndicator?.TrimEnd(),
            Nickname = s.Nickname,
            CustomerSiteCode = s.CustomerSiteCode,
            Notes = s.Notes,
            Latitude = s.Latitude,
            Longitude = s.Longitude,
            GeocodeSource = s.GeocodeSource?.TrimEnd(),
            GeocodeComments = s.GeocodeComments,
            CaCondition = s.CaCondition,
            ConditionUpdateDate = s.ConditionUpdateDateTime,
            ClientUserId = sc?.ClientUserId.TrimEnd(),
            CaLocationCode = sc?.CaLocationCode,
            IncidentEmails = sc?.IncidentEmails,
            ChwSync = sc?.ChwSync,
            SiteLocalDate = sc?.SiteLocalDateTime,
            UseIncidentEmailsForNoi = sc?.UseIncidentEmailsForNoi,
            NoiEnabled = sc?.NoiEnabled,
        };
    }

    /// <summary>Legacy CONVERT(VARCHAR, emp_id) + ' - ' + emp_first_name + ' ' + emp_last_name.</summary>
    private static string? EmployeeName(Employee? employee) =>
        employee is null ? null : $"{employee.EmployeeId} - {employee.FirstName} {employee.LastName}";

    private sealed record SiteRead(Site Site, SiteClient? Client, Employee? EnteredBy, Employee? UpdatedBy);
}
