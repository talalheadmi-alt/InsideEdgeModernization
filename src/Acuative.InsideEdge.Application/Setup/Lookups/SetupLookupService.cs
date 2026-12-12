using Acuative.InsideEdge.Application.Setup.Administration.Persistence;
using Acuative.InsideEdge.Application.Setup.Catalog;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.Application.Setup.Lookups;

/// <summary>Reads dropdown options straight from a setup table (value and label columns only).</summary>
public interface ILookupReader
{
    /// <param name="search">Matched with LIKE against the value and the label.</param>
    /// <param name="value">When set, only the option with this value (returned even if inactive).</param>
    Task<IReadOnlyList<LookupItem>> ReadAsync(SetupTableDefinition table, LookupTarget target, string? search, string? value, int take, CancellationToken ct = default);
}

public interface ISetupLookupService
{
    Task<Result<IReadOnlyList<LookupItem>>> GetAsync(string route, string? search, string? value, int? take, CancellationToken ct = default);
}

/// <summary>
/// Dropdown options for setup forms. Any signed-in user may read them (a user who edits offices needs the
/// country list without access to the Country Codes screen); only the configured lookup tables are served.
/// </summary>
public sealed class SetupLookupService(ILookupReader reader, IBusinessDataStore businessData) : ISetupLookupService
{
    public static readonly Error NotALookup = Error.NotFound("setup.lookup_not_found", "This table is not available as a lookup.");

    public async Task<Result<IReadOnlyList<LookupItem>>> GetAsync(string route, string? search, string? value, int? take, CancellationToken ct = default)
    {
        if (BusinessDataList.FromRoute(route) is { } list)
        {
            return await GetListAsync(list, search, value, take, ct);
        }

        if (SetupLookups.FindFixed(route) is { } fixedList)
        {
            return Result<IReadOnlyList<LookupItem>>.Success(Filter(fixedList.Values.Select(code => new LookupItem(code, code)), search, value, take));
        }

        var target = SetupLookups.FindTarget(route);
        var table = target is null ? null : SetupCatalog.FindByRoute(target.Route);
        if (target is null || table is null)
        {
            return NotALookup;
        }

        if (search is { Length: > 100 })
        {
            return Error.Validation("validation.failed", "The search text is too long.",
                new Dictionary<string, string[]> { ["search"] = ["Use at most 100 characters."] });
        }

        var limit = Math.Clamp(take ?? SetupLookups.DefaultTake, 1, SetupLookups.MaxTake);
        var items = await reader.ReadAsync(table, target, search?.Trim(), string.IsNullOrWhiteSpace(value) ? null : value.Trim(), limit, ct);
        return Result<IReadOnlyList<LookupItem>>.Success(items);
    }

    private async Task<Result<IReadOnlyList<LookupItem>>> GetListAsync(BusinessDataList list, string? search, string? value, int? take, CancellationToken ct)
    {
        var items = await BusinessDataLists.ReadAsync(businessData, list, ct);
        if (items is null)
        {
            return NotALookup;
        }

        return Result<IReadOnlyList<LookupItem>>.Success(Filter(items, search, value, take));
    }

    /// <summary>Filters an in-memory list like the table lookups: one value, or a search on value and label.</summary>
    private static List<LookupItem> Filter(IEnumerable<LookupItem> items, string? search, string? value, int? take)
    {
        var limit = Math.Clamp(take ?? SetupLookups.MaxTake, 1, SetupLookups.MaxTake);
        var matches = items;
        if (!string.IsNullOrWhiteSpace(value))
        {
            matches = matches.Where(item => string.Equals(item.Value.ToString(), value.Trim(), StringComparison.OrdinalIgnoreCase));
        }
        else if (!string.IsNullOrWhiteSpace(search))
        {
            var text = search.Trim();
            matches = matches.Where(item => item.Label.Contains(text, StringComparison.OrdinalIgnoreCase)
                || (item.Value.ToString() ?? string.Empty).Contains(text, StringComparison.OrdinalIgnoreCase));
        }

        return matches.Take(limit).ToList();
    }
}
