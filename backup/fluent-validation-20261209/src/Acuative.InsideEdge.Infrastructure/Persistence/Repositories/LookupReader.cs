using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Catalog;
using Acuative.InsideEdge.Application.Setup.Lookups;
using Acuative.InsideEdge.Domain.Common;
using Acuative.InsideEdge.Infrastructure.Persistence.Metadata;
using Dapper;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Repositories;

/// <summary>Parameterized SELECT of the value and label columns of a lookup table (SQL built from the EF model).</summary>
public sealed class LookupReader(AppDbContext context, IDapperContext dapper) : ILookupReader
{
    public async Task<IReadOnlyList<LookupItem>> ReadAsync(
        SetupTableDefinition table, LookupTarget target, string? search, string? value, int take, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(table);
        ArgumentNullException.ThrowIfNull(target);

        var map = SqlTableMap.For(context.Model, table.EntityType);
        var valueColumn = map.FindByProperty(target.ValueProperty)
            ?? throw new InvalidOperationException($"{target.ValueProperty} is not a column of {table.Route}.");
        var labelColumn = map.FindByProperty(target.LabelProperty)
            ?? throw new InvalidOperationException($"{target.LabelProperty} is not a column of {table.Route}.");

        var parameters = new DynamicParameters();
        var conditions = new List<string>();
        parameters.Add("take", take);

        if (value is not null)
        {
            if (!ValueParser.TryParse(value, valueColumn.ClrType, out var parsed) || parsed is null)
            {
                return [];
            }

            parameters.Add("value", valueColumn.ToParameter(parsed));
            conditions.Add($"{valueColumn.QuotedName} = @value");
        }
        else
        {
            if (map.ActiveColumn is { } active)
            {
                parameters.Add("active", active.ToParameter(ActiveFlag.Yes));
                conditions.Add($"{active.QuotedName} = @active");
            }

            if (search is { Length: > 0 })
            {
                parameters.Add("search", new DbString { Value = $"%{EscapeLike(search)}%", IsAnsi = !labelColumn.IsUnicode });
                var valueText = valueColumn.IsString ? valueColumn.QuotedName : $"CAST({valueColumn.QuotedName} AS varchar(40))";
                conditions.Add($"({valueText} LIKE @search OR {labelColumn.QuotedName} LIKE @search)");
            }
        }

        var where = conditions.Count == 0 ? string.Empty : " WHERE " + string.Join(" AND ", conditions);
        var valueSelect = valueColumn.IsFixedLengthString ? $"RTRIM({valueColumn.QuotedName})" : valueColumn.QuotedName;
        var labelSelect = labelColumn.IsFixedLengthString ? $"RTRIM({labelColumn.QuotedName})" : labelColumn.QuotedName;
        var sql = $"SELECT TOP (@take) {valueSelect} AS [Value], {labelSelect} AS [Label] FROM {map.QuotedTable}{where} " +
                  $"ORDER BY {labelColumn.QuotedName}, {valueColumn.QuotedName};";

        var rows = await dapper.QueryAsync<dynamic>(sql, parameters, ct: ct);
        return rows
            .Select(row => (IDictionary<string, object>)row)
            .Select(row => new LookupItem(
                row["Value"] is string text ? text.Trim() : row["Value"],
                (row["Label"] as string)?.Trim() ?? string.Empty))
            .ToList();
    }

    private static string EscapeLike(string value) =>
        value.Replace("[", "[[]", StringComparison.Ordinal)
             .Replace("%", "[%]", StringComparison.Ordinal)
             .Replace("_", "[_]", StringComparison.Ordinal);
}
