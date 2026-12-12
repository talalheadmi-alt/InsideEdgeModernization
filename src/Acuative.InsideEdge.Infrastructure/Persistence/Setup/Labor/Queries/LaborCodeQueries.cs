using System.Linq.Expressions;
using Acuative.InsideEdge.Application.Setup.Labor.Contracts;
using Acuative.InsideEdge.Application.Setup.Labor.Persistence;
using Acuative.InsideEdge.Domain.Setup.Labor;
using Acuative.InsideEdge.Infrastructure.Persistence.Repositories;
using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Acuative.InsideEdge.SharedKernel.Paging;
using Microsoft.EntityFrameworkCore;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Labor.Queries;

/// <summary>
/// The reads of the Labor Codes screen over the legacy labor, labor_type, labor_class, tax_code and
/// tax_code_type tables (shared with the running WinForms application; no schema change). The search reproduces the
/// legacy search control: "Labor CD" (labor_cd LIKE 'text%' ORDER BY labor_cd), "Labor Desc" (labor_desc LIKE 'text%'
/// ORDER BY labor_desc) and "Labor Class Code" (the LaborClassWindow query: the codes of one labor class), paged on the
/// server. All reads are LINQ queries.
/// </summary>
public sealed class LaborCodeQueries(AppDbContext context) : ILaborCodeQueries
{
    /// <summary>The sort key of each sortable list field (<see cref="LaborCodeText.SortFields"/>).</summary>
    private static readonly Dictionary<string, Expression<Func<LaborRow, object?>>> SortKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        ["laborCd"] = r => r.Labor.LaborCd,
        ["laborDesc"] = r => r.Labor.LaborDesc,
        ["laborTypeDesc"] = r => r.TypeDescription,
        ["laborClassDesc"] = r => r.ClassDescription,
        ["taxCdType"] = r => r.Labor.TaxCdType,
        ["listPrice"] = r => r.Labor.ListPrice,
        ["etc"] = r => r.Labor.Etc,
        ["numOfTrips"] = r => r.Labor.NumOfTrips,
        ["activeInd"] = r => r.Labor.ActiveInd,
        ["commonInd"] = r => r.Labor.CommonInd,
        ["restrictedInd"] = r => r.Labor.RestrictedInd,
        ["lastUpdateDt"] = r => r.Labor.LastUpdateDt,
    };

    /// <summary>The list fields the search can sort by.</summary>
    public static IReadOnlyCollection<string> SortFields => SortKeys.Keys;

    public async Task<PagedResult<LaborCodeListItem>> SearchAsync(LaborCodeSearch search, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(search);

        var labor = context.Set<LaborCode>().AsQueryable();
        var text = string.IsNullOrWhiteSpace(search.Text) ? null : EscapeLike(search.Text.Trim()) + "%";
        switch (search.SearchBy)
        {
            case LaborCodeText.SearchByDescription when text is not null:
                labor = labor.Where(l => EF.Functions.Like(l.LaborDesc, text, "\\"));
                break;
            case LaborCodeText.SearchByClass when !string.IsNullOrWhiteSpace(search.LaborClassCd):
                var laborClass = search.LaborClassCd.Trim();
                labor = labor.Where(l => l.LaborClassCd == laborClass);
                break;
            case LaborCodeText.SearchByCode when text is not null:
                labor = labor.Where(l => EF.Functions.Like(l.LaborCd, text, "\\"));
                break;
        }

        if (search.ActiveOnly)
        {
            labor = labor.Where(l => l.ActiveInd == "Y");
        }

        var total = await labor.CountAsync(ct);

        var rows =
            from l in labor
            join t in context.Set<LaborType>() on l.LaborTypeCd equals t.LaborTypeCd into types
            from t in types.DefaultIfEmpty()
            join c in context.Set<LaborClass>() on l.LaborClassCd equals c.LaborClassCd into classes
            from c in classes.DefaultIfEmpty()
            select new LaborRow { Labor = l, TypeDescription = t!.LaborTypeDesc, ClassDescription = c!.LaborClassDesc };

        var items = await Sort(rows, search)
            .Skip(search.Skip)
            .Take(search.PageSize)
            .Select(r => new LaborCodeListItem
            {
                LaborCd = r.Labor.LaborCd,
                LaborDesc = r.Labor.LaborDesc,
                LaborTypeCd = r.Labor.LaborTypeCd.TrimEnd(),
                LaborTypeDesc = r.TypeDescription!.TrimEnd(),
                LaborClassCd = r.Labor.LaborClassCd!.TrimEnd(),
                LaborClassDesc = r.ClassDescription!.TrimEnd(),
                TaxCdType = r.Labor.TaxCdType!.TrimEnd(),
                ListPrice = r.Labor.ListPrice,
                Etc = r.Labor.Etc,
                NumOfTrips = r.Labor.NumOfTrips,
                ActiveInd = r.Labor.ActiveInd.TrimEnd(),
                CommonInd = r.Labor.CommonInd!.TrimEnd(),
                RestrictedInd = r.Labor.RestrictedInd!.TrimEnd(),
                LastUpdateUserId = r.Labor.LastUpdateUserId,
                LastUpdateDt = r.Labor.LastUpdateDt,
            })
            .ToListAsync(ct);

        var names = await EmployeeNames.LoadAsync(context, items.Select(item => item.LastUpdateUserId), ct);
        foreach (var item in items)
        {
            item.LastUpdateUserName = EmployeeNames.AuditName(item.LastUpdateUserId, names);
        }

        return new PagedResult<LaborCodeListItem>(items, search.Page, search.PageSize, total);
    }

    public Task<bool> ExistsAsync(string laborCd, CancellationToken ct = default) =>
        context.Set<LaborCode>().AnyAsync(l => l.LaborCd == laborCd, ct);

    public async Task<IReadOnlyList<LaborCodeOption>> GetActiveLaborTypesAsync(CancellationToken ct = default) =>
        await context.Set<LaborType>()
            .Where(t => t.ActiveInd == "Y")
            .OrderBy(t => t.LaborTypeDesc)
            .Select(t => new LaborCodeOption(t.LaborTypeCd.TrimEnd(), t.LaborTypeDesc.TrimEnd()))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<LaborCodeOption>> GetActiveLaborClassesAsync(CancellationToken ct = default) =>
        await context.Set<LaborClass>()
            .Where(c => c.ActiveInd == "Y")
            .OrderBy(c => c.LaborClassCd)
            .Select(c => new LaborCodeOption(c.LaborClassCd.TrimEnd(), c.LaborClassDesc.TrimEnd()))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<LaborTaxCodeOption>> GetActiveTaxCodesAsync(CancellationToken ct = default) =>
        await (
                from taxCode in context.Set<TaxCode>()
                join taxCodeType in context.Set<TaxCodeType>() on taxCode.TaxCodeType equals taxCodeType.Code
                where taxCode.ActiveIndicator == "Y"
                orderby taxCode.TaxCodeType, taxCode.Code
                select new LaborTaxCodeOption(taxCode.TaxCodeType.TrimEnd(), taxCode.Code.TrimEnd(), taxCodeType.TaxCodeTypeDescription!.TrimEnd()))
            .ToListAsync(ct);

    /// <summary>Every labor type with its description (the form shows inactive stored values too).</summary>
    public async Task<IReadOnlyDictionary<string, string>> GetLaborTypeNamesAsync(CancellationToken ct = default) =>
        ToDictionary(await context.Set<LaborType>().Select(t => new LaborCodeOption(t.LaborTypeCd.TrimEnd(), t.LaborTypeDesc.TrimEnd())).ToListAsync(ct));

    public async Task<IReadOnlyDictionary<string, string>> GetLaborClassNamesAsync(CancellationToken ct = default) =>
        ToDictionary(await context.Set<LaborClass>().Select(c => new LaborCodeOption(c.LaborClassCd.TrimEnd(), c.LaborClassDesc.TrimEnd())).ToListAsync(ct));

    public async Task<IReadOnlyDictionary<string, string>> GetTaxCodeTypeNamesAsync(CancellationToken ct = default) =>
        ToDictionary(await context.Set<TaxCodeType>()
            .Select(t => new LaborCodeOption(t.Code.TrimEnd(), (t.TaxCodeTypeDescription ?? "").TrimEnd()))
            .ToListAsync(ct));

    /// <summary>
    /// The order of the list: the requested field then the code, or, without one, the order of the search mode
    /// (description then code for a description search, otherwise the code).
    /// </summary>
    private static IOrderedQueryable<LaborRow> Sort(IQueryable<LaborRow> rows, LaborCodeSearch search)
    {
        if (search.SortBy is { } sortBy && SortKeys.TryGetValue(sortBy, out var key))
        {
            var ordered = search.Descending ? rows.OrderByDescending(key) : rows.OrderBy(key);
            return key == SortKeys["laborCd"] ? ordered : ordered.ThenBy(r => r.Labor.LaborCd);
        }

        return search.SearchBy == LaborCodeText.SearchByDescription
            ? rows.OrderBy(r => r.Labor.LaborDesc).ThenBy(r => r.Labor.LaborCd)
            : rows.OrderBy(r => r.Labor.LaborCd);
    }

    private static IReadOnlyDictionary<string, string> ToDictionary(IReadOnlyList<LaborCodeOption> rows) =>
        rows.GroupBy(row => row.Code, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First().Description, StringComparer.OrdinalIgnoreCase);

    private static string EscapeLike(string value) =>
        value.Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal)
            .Replace("[", "\\[", StringComparison.Ordinal);

    /// <summary>A labor code with the descriptions of its type and class (left joins), before the list projection.</summary>
    private sealed class LaborRow
    {
        public LaborCode Labor { get; init; } = null!;

        public string? TypeDescription { get; init; }

        public string? ClassDescription { get; init; }
    }
}
