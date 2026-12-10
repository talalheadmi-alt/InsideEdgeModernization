using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.SharedKernel.Paging;
using Dapper;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Repositories.Setup;

/// <summary>
/// Parameterized SQL of the Labor Codes screen over the legacy labor, labor_type, labor_class, tax_code and
/// tax_code_type tables (shared with the running WinForms application; no schema change). The search reproduces the
/// legacy search control: "Labor CD" (labor_cd LIKE 'text%' ORDER BY labor_cd), "Labor Desc" (labor_desc LIKE 'text%'
/// ORDER BY labor_desc) and "Labor Class Code" (the LaborClassWindow query: the codes of one labor class), paged on the
/// server.
/// </summary>
public sealed class LaborCodeQueries(IDapperContext dapper) : ILaborCodeQueries
{
    private const string LaborCode = "l.[labor_cd]";

    private const string SelectList =
        "l.[labor_cd] AS LaborCd, l.[labor_desc] AS LaborDesc, RTRIM(l.[labor_type_cd]) AS LaborTypeCd, RTRIM(t.[labor_type_desc]) AS LaborTypeDesc, " +
        "RTRIM(l.[labor_class_cd]) AS LaborClassCd, RTRIM(c.[labor_class_desc]) AS LaborClassDesc, RTRIM(l.[tax_cd_type]) AS TaxCdType, " +
        "l.[list_price] AS ListPrice, l.[etc] AS Etc, l.[num_of_trips] AS NumOfTrips, RTRIM(l.[active_ind]) AS ActiveInd, " +
        "RTRIM(l.[common_ind]) AS CommonInd, RTRIM(l.[restricted_ind]) AS RestrictedInd, " +
        "l.[last_update_userid] AS LastUpdateUserId, l.[last_update_dt] AS LastUpdateDt";

    private const string From =
        "FROM [dbo].[labor] l " +
        "LEFT JOIN [dbo].[labor_type] t ON t.[labor_type_cd] = l.[labor_type_cd] " +
        "LEFT JOIN [dbo].[labor_class] c ON c.[labor_class_cd] = l.[labor_class_cd]";

    /// <summary>The SQL column of each sortable list field (<see cref="LaborCodeText.SortFields"/>).</summary>
    public static IReadOnlyDictionary<string, string> SortColumns { get; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["laborCd"] = LaborCode,
        ["laborDesc"] = "l.[labor_desc]",
        ["laborTypeDesc"] = "t.[labor_type_desc]",
        ["laborClassDesc"] = "c.[labor_class_desc]",
        ["taxCdType"] = "l.[tax_cd_type]",
        ["listPrice"] = "l.[list_price]",
        ["etc"] = "l.[etc]",
        ["numOfTrips"] = "l.[num_of_trips]",
        ["activeInd"] = "l.[active_ind]",
        ["commonInd"] = "l.[common_ind]",
        ["restrictedInd"] = "l.[restricted_ind]",
        ["lastUpdateDt"] = "l.[last_update_dt]",
    };

    public async Task<PagedResult<LaborCodeListItem>> SearchAsync(LaborCodeSearch search, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(search);

        var parameters = new DynamicParameters();
        var conditions = new List<string>();
        var text = string.IsNullOrWhiteSpace(search.Text) ? null : search.Text.Trim();
        switch (search.SearchBy)
        {
            case LaborCodeText.SearchByDescription when text is not null:
                parameters.Add("text", Ansi(EscapeLike(text) + "%", 200));
                conditions.Add("l.[labor_desc] LIKE @text ESCAPE '\\'");
                break;
            case LaborCodeText.SearchByClass when !string.IsNullOrWhiteSpace(search.LaborClassCd):
                parameters.Add("classCd", Ansi(search.LaborClassCd.Trim(), 3));
                conditions.Add("l.[labor_class_cd] = @classCd");
                break;
            case LaborCodeText.SearchByCode when text is not null:
                parameters.Add("text", Ansi(EscapeLike(text) + "%", 200));
                conditions.Add("l.[labor_cd] LIKE @text ESCAPE '\\'");
                break;
        }

        if (search.ActiveOnly)
        {
            conditions.Add("l.[active_ind] = 'Y'");
        }

        var where = conditions.Count == 0 ? string.Empty : " WHERE " + string.Join(" AND ", conditions);
        var total = await dapper.ExecuteScalarAsync<int>($"SELECT COUNT(*) FROM [dbo].[labor] l{where};", parameters, ct: ct);

        parameters.Add("skip", search.Skip);
        parameters.Add("take", search.PageSize);
        var items = await dapper.QueryAsync<LaborCodeListItem>(
            $"SELECT {SelectList} {From}{where} ORDER BY {OrderBy(search)} OFFSET @skip ROWS FETCH NEXT @take ROWS ONLY;",
            parameters,
            ct: ct);

        var names = await EmployeeNames.LoadAsync(dapper, items.Select(item => item.LastUpdateUserId), ct);
        foreach (var item in items)
        {
            item.LastUpdateUserName = EmployeeNames.AuditName(item.LastUpdateUserId, names);
        }

        return new PagedResult<LaborCodeListItem>(items, search.Page, search.PageSize, total);
    }

    public async Task<bool> ExistsAsync(string laborCd, CancellationToken ct = default) =>
        await dapper.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM [dbo].[labor] WHERE [labor_cd] = @laborCd;", new { laborCd = Ansi(laborCd, LaborCodeText.CodeMaxLength) }, ct: ct) > 0;

    public Task<IReadOnlyList<LaborCodeOption>> GetActiveLaborTypesAsync(CancellationToken ct = default) =>
        dapper.QueryAsync<LaborCodeOption>(
            "SELECT RTRIM([labor_type_cd]) AS Code, RTRIM([labor_type_desc]) AS Description FROM [dbo].[labor_type] WHERE [active_ind] = 'Y' ORDER BY [labor_type_desc];",
            ct: ct);

    public Task<IReadOnlyList<LaborCodeOption>> GetActiveLaborClassesAsync(CancellationToken ct = default) =>
        dapper.QueryAsync<LaborCodeOption>(
            "SELECT RTRIM([labor_class_cd]) AS Code, RTRIM([labor_class_desc]) AS Description FROM [dbo].[labor_class] WHERE [active_ind] = 'Y' ORDER BY [labor_class_cd];",
            ct: ct);

    public Task<IReadOnlyList<LaborTaxCodeOption>> GetActiveTaxCodesAsync(CancellationToken ct = default) =>
        dapper.QueryAsync<LaborTaxCodeOption>(
            "SELECT RTRIM(tc.[tax_cd_type]) AS TaxCdType, RTRIM(tc.[tax_cd]) AS TaxCd, RTRIM(t.[tax_cd_type_desc]) AS TaxCdTypeDesc " +
            "FROM [dbo].[tax_code] tc INNER JOIN [dbo].[tax_code_type] t ON t.[tax_cd_type] = tc.[tax_cd_type] " +
            "WHERE tc.[active_ind] = 'Y' ORDER BY tc.[tax_cd_type], tc.[tax_cd];",
            ct: ct);

    /// <summary>Every labor type with its description (the form shows inactive stored values too).</summary>
    public async Task<IReadOnlyDictionary<string, string>> GetLaborTypeNamesAsync(CancellationToken ct = default) =>
        ToDictionary(await dapper.QueryAsync<LaborCodeOption>(
            "SELECT RTRIM([labor_type_cd]) AS Code, RTRIM([labor_type_desc]) AS Description FROM [dbo].[labor_type];", ct: ct));

    public async Task<IReadOnlyDictionary<string, string>> GetLaborClassNamesAsync(CancellationToken ct = default) =>
        ToDictionary(await dapper.QueryAsync<LaborCodeOption>(
            "SELECT RTRIM([labor_class_cd]) AS Code, RTRIM([labor_class_desc]) AS Description FROM [dbo].[labor_class];", ct: ct));

    public async Task<IReadOnlyDictionary<string, string>> GetTaxCodeTypeNamesAsync(CancellationToken ct = default) =>
        ToDictionary(await dapper.QueryAsync<LaborCodeOption>(
            "SELECT RTRIM([tax_cd_type]) AS Code, RTRIM(ISNULL([tax_cd_type_desc], '')) AS Description FROM [dbo].[tax_code_type];", ct: ct));

    private static string OrderBy(LaborCodeSearch search)
    {
        var direction = search.Descending ? "DESC" : "ASC";
        if (search.SortBy is { } sortBy && SortColumns.TryGetValue(sortBy, out var column))
        {
            return column == LaborCode ? $"{LaborCode} {direction}" : $"{column} {direction}, {LaborCode} ASC";
        }

        return search.SearchBy == LaborCodeText.SearchByDescription ? $"l.[labor_desc] ASC, {LaborCode} ASC" : $"{LaborCode} ASC";
    }

    private static IReadOnlyDictionary<string, string> ToDictionary(IReadOnlyList<LaborCodeOption> rows) =>
        rows.GroupBy(row => row.Code, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First().Description, StringComparer.OrdinalIgnoreCase);

    private static string EscapeLike(string value) =>
        value.Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal)
            .Replace("[", "\\[", StringComparison.Ordinal);

    private static DbString Ansi(string value, int length) => new() { Value = value, IsAnsi = true, Length = length };
}
