using Dapper;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Domain.Common;
using Acuative.InsideEdge.Infrastructure.Persistence.Metadata;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Repositories;

public class DapperReadRepository<TEntity>(AppDbContext context, IDapperContext dapper) : IReadRepository<TEntity>
    where TEntity : class
{
    protected AppDbContext Context { get; } = context;

    protected IDapperContext Dapper { get; } = dapper;

    protected virtual IReadOnlyList<DefaultFilter> DefaultFilters => [];

    /// <summary>Properties of the legacy list order (its ORDER BY) when it differs from the key order; the keys follow as tie-breakers.</summary>
    protected virtual IReadOnlyList<string> DefaultOrder => [];

    public virtual async Task<Result<PagedResult<TDto>>> GetPageAsync<TDto>(PageRequest request, CancellationToken ct = default)
        where TDto : class
    {
        ArgumentNullException.ThrowIfNull(request);

        var map = SqlTableMap.For(Context.Model, typeof(TEntity));
        var parameters = new DynamicParameters();
        var conditions = new List<string>();
        var index = 0;

        foreach (var filter in DefaultFilters)
        {
            var column = map.FindByProperty(filter.PropertyName)
                ?? throw new InvalidOperationException($"{filter.PropertyName} is not a mapped property of {typeof(TEntity).Name}.");
            var parameter = $"d{index++}";
            parameters.Add(parameter, column.ToParameter(filter.Value));
            conditions.Add($"{column.QuotedName} {(filter.Operator == FilterOperator.NotEqual ? "<>" : "=")} @{parameter}");
        }

        if (request.Search is { Length: > 0 } search)
        {
            var searchable = map.Columns.Where(c => c.IsString).ToList();
            if (searchable.Count > 0)
            {
                parameters.Add("search", new DbString { Value = $"%{EscapeLike(search)}%", IsAnsi = searchable.All(c => !c.IsUnicode) });
                conditions.Add("(" + string.Join(" OR ", searchable.Select(c => $"{c.QuotedName} LIKE @search")) + ")");
            }
        }

        if (request.ActiveOnly && map.ActiveColumn is { } active)
        {
            parameters.Add("active", active.ToParameter(ActiveFlag.Yes));
            conditions.Add($"{active.QuotedName} = @active");
        }

        foreach (var (name, text) in request.Filters)
        {
            var column = map.FindByProperty(name);
            if (column is null)
            {
                return Error.Validation("query.unknown_filter", $"'{name}' is not a field of this list.");
            }

            if (!ValueParser.TryParse(text, column.ClrType, out var value))
            {
                return Error.Validation("query.invalid_filter", $"'{text}' is not a valid value for '{name}'.");
            }

            var parameter = $"f{index++}";
            parameters.Add(parameter, column.ToParameter(value));
            conditions.Add($"{column.QuotedName} = @{parameter}");
        }

        var orderBy = DefaultOrder
            .Select(name => (map.FindByProperty(name) ?? throw new InvalidOperationException($"{name} is not a mapped property of {typeof(TEntity).Name}.")).QuotedName)
            .Concat(map.KeyColumns.Select(c => c.QuotedName))
            .Distinct(StringComparer.Ordinal)
            .Select(name => name + " ASC")
            .ToList();
        if (request.SortBy is { } sortBy)
        {
            var column = map.FindByProperty(sortBy);
            if (column is not { IsSortable: true })
            {
                return Error.Validation("query.invalid_sort", $"The list cannot be sorted by '{sortBy}'.");
            }

            orderBy.Remove(column.QuotedName + " ASC");
            orderBy.Insert(0, column.QuotedName + (request.SortDescending ? " DESC" : " ASC"));
        }

        var where = conditions.Count == 0 ? string.Empty : " WHERE " + string.Join(" AND ", conditions);
        parameters.Add("skip", request.Skip);
        parameters.Add("take", request.PageSize);

        var total = await Dapper.ExecuteScalarAsync<int>($"SELECT COUNT(*) FROM {map.QuotedTable}{where};", parameters, ct: ct);
        var items = await Dapper.QueryAsync<TDto>(
            $"SELECT {map.SelectListFor(typeof(TDto))} FROM {map.QuotedTable}{where} " +
            $"ORDER BY {string.Join(", ", orderBy)} OFFSET @skip ROWS FETCH NEXT @take ROWS ONLY;",
            parameters,
            ct: ct);

        return new PagedResult<TDto>(items, request.Page, request.PageSize, total);
    }

    public virtual async Task<TDto?> GetByKeyAsync<TDto>(object[] keyValues, CancellationToken ct = default)
        where TDto : class
    {
        ArgumentNullException.ThrowIfNull(keyValues);

        var map = SqlTableMap.For(Context.Model, typeof(TEntity));
        if (keyValues.Length != map.KeyColumns.Count)
        {
            throw new ArgumentException($"Expected {map.KeyColumns.Count} key values.", nameof(keyValues));
        }

        var parameters = new DynamicParameters();
        var conditions = new List<string>();
        for (var i = 0; i < keyValues.Length; i++)
        {
            parameters.Add($"k{i}", map.KeyColumns[i].ToParameter(keyValues[i]));
            conditions.Add($"{map.KeyColumns[i].QuotedName} = @k{i}");
        }

        return await Dapper.QuerySingleOrDefaultAsync<TDto>(
            $"SELECT {map.SelectListFor(typeof(TDto))} FROM {map.QuotedTable} WHERE {string.Join(" AND ", conditions)};",
            parameters,
            ct: ct);
    }

    private static string EscapeLike(string value) =>
        value.Replace("[", "[[]", StringComparison.Ordinal)
             .Replace("%", "[%]", StringComparison.Ordinal)
             .Replace("_", "[_]", StringComparison.Ordinal);
}
