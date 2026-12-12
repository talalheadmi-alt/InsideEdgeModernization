using Acuative.InsideEdge.Application.Common.Exceptions;
using Acuative.InsideEdge.Application.Common.Resources;
using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Sites.Contracts;
using Acuative.InsideEdge.Application.Setup.Sites.Persistence;
using Acuative.InsideEdge.Domain.Common;
using Acuative.InsideEdge.Domain.Setup.Sites;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.Application.Setup.Sites.Services;

/// <summary>
/// Client Site Lookups (legacy Client Profile\ClientSiteInfo.cs; usp_i_d_client_site_status / usp_i_d_client_site_type).
/// For one Cherwell client the screen keeps the site statuses and site types it uses and one default of each:
/// Save sends the whole list; codes left out are deleted, new codes are inserted (active 'Y', status type 'SITE'),
/// and when the default changed every row of the client gets default_ind 'Y' or 'N'. A non-empty list needs a default
/// (legacy message 1111660 "default required"). Audit columns are set by the EF audit interceptor.
/// </summary>
public sealed class ClientSiteLookupService(IUnitOfWork unitOfWork, IClientSiteLookupQueries queries) : IClientSiteLookupService
{
    public const string StatusesField = nameof(SaveClientSiteLookupsRequest.Statuses);
    public const string TypesField = nameof(SaveClientSiteLookupsRequest.Types);

    public Task<IReadOnlyList<CherwellClientOption>> GetClientsAsync(CancellationToken ct = default) => queries.GetCherwellClientsAsync(ct);

    public async Task<Result<ClientSiteLookupsDto>> GetAsync(int clientId, string clientUid, CancellationToken ct = default)
    {
        var uid = (clientUid ?? string.Empty).Trim();
        var client = await queries.FindCherwellClientAsync(clientId, uid, ct);
        if (client is null)
        {
            return GenericErrors.NotFound;
        }

        var statuses = await queries.GetClientStatusesAsync(clientId, uid, ct);
        var types = await queries.GetClientTypesAsync(clientId, uid, ct);
        var allStatuses = await queries.GetSiteStatusesAsync(ct);
        var allTypes = await queries.GetSiteTypesAsync(ct);
        return new ClientSiteLookupsDto(
            client.ClientId,
            client.ClientUid,
            client.ClientName,
            statuses,
            allStatuses.Where(s => statuses.All(a => !Same(a.Code, s.Code))).ToList(),
            types,
            allTypes.Where(t => types.All(a => !Same(a.Code, t.Code))).ToList());
    }

    public async Task<Result<ClientSiteLookupsDto>> SaveAsync(
        int clientId, string clientUid, SaveClientSiteLookupsRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var uid = (clientUid ?? string.Empty).Trim();
        if (await queries.FindCherwellClientAsync(clientId, uid, ct) is null)
        {
            return GenericErrors.NotFound;
        }

        var errors = new FieldErrors();
        var statuses = request.Statuses is null
            ? null
            : Check(errors, StatusesField, ErrorMessages.SiteStatusLabel, request.Statuses, await queries.GetSiteStatusesAsync(ct));
        var types = request.Types is null
            ? null
            : Check(errors, TypesField, ErrorMessages.SiteTypeLabel, request.Types, await queries.GetSiteTypesAsync(ct));
        if (errors.ToError() is { } invalid)
        {
            return invalid;
        }

        try
        {
            await unitOfWork.ExecuteInTransactionAsync(
                async token =>
                {
                    if (statuses is not null)
                    {
                        await SaveStatusesAsync(clientId, uid, statuses, token);
                    }

                    if (types is not null)
                    {
                        await SaveTypesAsync(clientId, uid, types, token);
                    }

                    await unitOfWork.SaveChangesAsync(token);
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

        return await GetAsync(clientId, uid, ct);
    }

    /// <summary>The distinct codes and the default, or null after adding the errors (legacy checks before Save).</summary>
    private static CodeSet? Check(
        FieldErrors errors, string field, string label, SaveClientSiteCodesRequest request, IReadOnlyList<SiteLookupCodeDto> allowed)
    {
        var codes = (request.Codes ?? [])
            .Where(code => !string.IsNullOrWhiteSpace(code))
            .Select(code => code.Trim().ToUpperInvariant())
            .Distinct(StringComparer.Ordinal)
            .ToList();
        var defaultCode = string.IsNullOrWhiteSpace(request.DefaultCode) ? null : request.DefaultCode.Trim().ToUpperInvariant();
        var failed = false;

        foreach (var code in codes.Where(code => allowed.All(a => !Same(a.Code, code))))
        {
            errors.Add(field, string.Format(System.Globalization.CultureInfo.CurrentCulture, ErrorMessages.SiteLookupCodeInvalid, code, label));
            failed = true;
        }

        if (codes.Count > 0 && defaultCode is null)
        {
            errors.Add(field, string.Format(System.Globalization.CultureInfo.CurrentCulture, ErrorMessages.SiteLookupDefaultRequired, label));
            failed = true;
        }
        else if (defaultCode is not null && !codes.Contains(defaultCode, StringComparer.Ordinal))
        {
            errors.Add(field, string.Format(System.Globalization.CultureInfo.CurrentCulture, ErrorMessages.SiteLookupDefaultNotSelected, label));
            failed = true;
        }

        return failed ? null : new CodeSet(codes, defaultCode);
    }

    private async Task SaveStatusesAsync(int clientId, string uid, CodeSet set, CancellationToken ct)
    {
        var repository = unitOfWork.Repository<ClientSiteStatus>();
        var rows = (await repository.ListAsync(r => r.ClientId == clientId && r.ClientUid == uid, ct)).ToList();
        var currentDefault = rows.FirstOrDefault(r => r.DefaultInd.Trim() == ActiveFlag.Yes)?.StatusCd.Trim();

        foreach (var row in rows.Where(r => !set.Codes.Contains(r.StatusCd.Trim(), StringComparer.OrdinalIgnoreCase)).ToList())
        {
            repository.Remove(row);
            rows.Remove(row);
        }

        foreach (var code in set.Codes.Where(code => rows.All(r => !Same(r.StatusCd, code))))
        {
            var added = new ClientSiteStatus
            {
                ClientId = clientId,
                ClientUid = uid,
                StatusCd = code,
                StatusTypeInd = ClientSiteStatus.SiteStatusType,
                ActiveInd = ActiveFlag.Yes,
                DefaultInd = ActiveFlag.No
            };
            await repository.AddAsync(added, ct);
            rows.Add(added);
        }

        if (set.DefaultCode is not null && !Same(currentDefault, set.DefaultCode))
        {
            foreach (var row in rows)
            {
                row.DefaultInd = Same(row.StatusCd, set.DefaultCode) ? ActiveFlag.Yes : ActiveFlag.No;
            }
        }
    }

    private async Task SaveTypesAsync(int clientId, string uid, CodeSet set, CancellationToken ct)
    {
        var repository = unitOfWork.Repository<ClientSiteType>();
        var rows = (await repository.ListAsync(r => r.ClientId == clientId && r.ClientUid == uid, ct)).ToList();
        var currentDefault = rows.FirstOrDefault(r => r.DefaultInd.Trim() == ActiveFlag.Yes)?.SiteTypeCd.Trim();

        foreach (var row in rows.Where(r => !set.Codes.Contains(r.SiteTypeCd.Trim(), StringComparer.OrdinalIgnoreCase)).ToList())
        {
            repository.Remove(row);
            rows.Remove(row);
        }

        foreach (var code in set.Codes.Where(code => rows.All(r => !Same(r.SiteTypeCd, code))))
        {
            var added = new ClientSiteType
            {
                ClientId = clientId,
                ClientUid = uid,
                SiteTypeCd = code,
                ActiveInd = ActiveFlag.Yes,
                DefaultInd = ActiveFlag.No
            };
            await repository.AddAsync(added, ct);
            rows.Add(added);
        }

        if (set.DefaultCode is not null && !Same(currentDefault, set.DefaultCode))
        {
            foreach (var row in rows)
            {
                row.DefaultInd = Same(row.SiteTypeCd, set.DefaultCode) ? ActiveFlag.Yes : ActiveFlag.No;
            }
        }
    }

    private static bool Same(string? left, string? right) =>
        string.Equals(left?.Trim(), right?.Trim(), StringComparison.OrdinalIgnoreCase);

    private sealed record CodeSet(IReadOnlyList<string> Codes, string? DefaultCode);
}
