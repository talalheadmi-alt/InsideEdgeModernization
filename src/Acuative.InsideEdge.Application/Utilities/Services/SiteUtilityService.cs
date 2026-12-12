using System.Globalization;
using Acuative.InsideEdge.Application.Common.Resources;
using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Interfaces.Identity;
using Acuative.InsideEdge.Application.Setup.Sites.Persistence;
using Acuative.InsideEdge.Application.Utilities.Contracts;
using Acuative.InsideEdge.Application.Utilities.Persistence;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.Application.Utilities.Services;

/// <summary>
/// Site Utility (legacy Utilities\SiteUtility.cs and SiteUtilityEnterSite.cs). For one Cherwell client: its active sites
/// in an editable grid. Save sends the changed rows to usp_i_u_site_siteclient: a changed site column updates the site
/// (and writes site_chg), a changed site_client column updates site_client, an added site gets a site_client row.
/// Store Num and Site Code must stay unique among the client's sites; a locked site changes only with the Sites /
/// Edit Locked Sites permission; Add Site takes only an active site that belongs to no client.
/// The status and site type defaults are the client's default, else N and STE when the client uses them.
/// </summary>
public sealed class SiteUtilityService(
    ISiteUtilityQueries queries,
    ISiteUtilityStore store,
    IClientSiteLookupQueries clients,
    IPermissionService permissions,
    ICurrentUser currentUser) : ISiteUtilityService
{
    public const string SitesField = "sites";

    public async Task<SiteUtilityLookupsDto> GetLookupsAsync(CancellationToken ct = default) =>
        new(await clients.GetCherwellClientsAsync(ct), await queries.GetZonesAsync(ct), await queries.GetCountriesAsync(ct));

    public async Task<Result<SiteUtilityDto>> GetAsync(int clientId, string clientUid, CancellationToken ct = default)
    {
        var uid = (clientUid ?? string.Empty).Trim();
        if (await clients.FindCherwellClientAsync(clientId, uid, ct) is null)
        {
            return GenericErrors.NotFound;
        }

        var statuses = await clients.GetClientStatusesAsync(clientId, uid, ct);
        var types = await clients.GetClientTypesAsync(clientId, uid, ct);
        var defaultStatus = statuses.FirstOrDefault(s => IsYes(s.DefaultInd))?.Code
            ?? (statuses.Any(s => Same(s.Code, "N")) ? "N" : null);
        var defaultType = types.FirstOrDefault(t => IsYes(t.DefaultInd))?.Code
            ?? (types.Any(t => Same(t.Code, "STE")) ? "STE" : null);

        return new SiteUtilityDto(
            clientId,
            uid,
            await queries.GetSitesAsync(uid, ct),
            statuses.Select(s => new UtilityCodeOption(s.Code, s.Description)).ToList(),
            types.Select(t => new UtilityCodeOption(t.Code, t.Description)).ToList(),
            defaultStatus,
            defaultType,
            await CanEditLockedAsync(ct));
    }

    public async Task<Result<SiteUtilityRowDto>> GetSiteToAddAsync(int siteId, CancellationToken ct = default)
    {
        var site = siteId > 0 && await queries.CanAddAsync(siteId, ct) ? await queries.GetSiteToAddAsync(siteId, ct) : null;
        if (site is null)
        {
            var errors = new FieldErrors();
            errors.Add("siteId", Format(ErrorMessages.UtilitySiteCannotBeAdded, siteId));
            return errors.ToError()!;
        }

        return site with { NewSiteClient = true };
    }

    public async Task<Result<SiteUtilityDto>> SaveAsync(int clientId, string clientUid, SaveSiteUtilityRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (currentUser.EmployeeId is not { } userId)
        {
            return AuthErrors.NotAuthenticated;
        }

        var uid = (clientUid ?? string.Empty).Trim();
        if (await clients.FindCherwellClientAsync(clientId, uid, ct) is null)
        {
            return GenericErrors.NotFound;
        }

        var rows = (request.Sites ?? [])
            .Where(r => r is not null && r.SiteId > 0)
            .GroupBy(r => r.SiteId)
            .Select(g => g.Last() with { ClientUserId = uid })
            .Where(r => r.SiteUpdated || r.SiteClientUpdated || r.NewSiteClient)
            .ToList();
        if (rows.Count == 0)
        {
            return await GetAsync(clientId, uid, ct);
        }

        var errors = new FieldErrors();
        var clientSites = (await queries.GetClientSiteIdsAsync(uid, ct)).ToHashSet();
        for (var index = 0; index < rows.Count; index++)
        {
            var row = rows[index];
            if (row.NewSiteClient)
            {
                if (clientSites.Contains(row.SiteId))
                {
                    rows[index] = row with { NewSiteClient = false };
                }
                else if (!await queries.CanAddAsync(row.SiteId, ct))
                {
                    errors.Add(SitesField, Format(ErrorMessages.UtilitySiteCannotBeAdded, row.SiteId));
                }
            }
            else if (!clientSites.Contains(row.SiteId))
            {
                errors.Add(SitesField, Format(ErrorMessages.UtilitySiteNotInClient, row.SiteId));
            }
        }

        if (!await CanEditLockedAsync(ct))
        {
            foreach (var siteId in await queries.GetLockedSiteIdsAsync(rows.Select(r => r.SiteId).ToList(), ct))
            {
                errors.Add(SitesField, Format(ErrorMessages.UtilitySiteLocked, siteId));
            }
        }

        // Legacy CellValidating: unique against every site of the grid (the saved values replace the stored ones).
        var current = await queries.GetSitesAsync(uid, ct);
        var all = current.Where(s => rows.All(r => r.SiteId != s.SiteId)).Concat(rows).ToList();
        if (HasDuplicate(all, s => s.StoreNumber))
        {
            errors.Add(SitesField, ErrorMessages.UtilitySiteStoreNumberUnique);
        }

        if (HasDuplicate(all, s => s.CustomerSiteCode))
        {
            errors.Add(SitesField, ErrorMessages.UtilitySiteCodeUnique);
        }

        if (errors.ToError() is { } invalid)
        {
            return invalid;
        }

        await store.SaveAsync(rows, userId, ct);
        return await GetAsync(clientId, uid, ct);
    }

    private static bool HasDuplicate(IEnumerable<SiteUtilityRowDto> sites, Func<SiteUtilityRowDto, string?> value) =>
        sites.Select(value)
            .Where(v => !string.IsNullOrWhiteSpace(v))
            .GroupBy(v => v!.Trim(), StringComparer.Ordinal)
            .Any(g => g.Count() > 1);

    private async Task<bool> CanEditLockedAsync(CancellationToken ct) =>
        currentUser.EmployeeId is { } employeeId
        && await permissions.GetOperationLevelAsync(employeeId, LegacyMenus.Site, LegacyMenus.SiteEditLockedSitesOperation, ct) == PermissionLevel.Update;

    private static bool IsYes(string? value) => string.Equals(value?.Trim(), "Y", StringComparison.OrdinalIgnoreCase);

    private static bool Same(string? left, string right) => string.Equals(left?.Trim(), right, StringComparison.OrdinalIgnoreCase);

    private static string Format(string text, object value) => string.Format(CultureInfo.CurrentCulture, text, value);
}
