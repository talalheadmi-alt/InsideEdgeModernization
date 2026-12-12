using System.Globalization;
using Acuative.InsideEdge.Application.Setup.Administration.Persistence;

namespace Acuative.InsideEdge.Application.Setup.Lookups;

/// <summary>Options of the legacy combos filled from BusinessData.xml roots (CommonUtility.GetBusinessTable).</summary>
public static class BusinessDataLists
{
    /// <summary>
    /// The options of a list in SEQ_NUM order (rows without a number keep their file order, after the numbered ones);
    /// null when the root does not exist. Rows without a display member are skipped.
    /// </summary>
    public static async Task<IReadOnlyList<LookupItem>?> ReadAsync(IBusinessDataStore store, BusinessDataList list, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(list);

        var roots = await store.ReadAllAsync(ct);
        var root = roots.FirstOrDefault(r => string.Equals(r.Name, list.Root, StringComparison.OrdinalIgnoreCase));
        if (root is null)
        {
            return null;
        }

        return root.Rows
            .Select((row, index) => (Row: row, Index: index, Seq: int.TryParse(row.SequenceNumber, NumberStyles.Integer, CultureInfo.InvariantCulture, out var seq) ? seq : int.MaxValue))
            .Where(x => !string.IsNullOrWhiteSpace(x.Row.DisplayMember))
            .OrderBy(x => x.Seq)
            .ThenBy(x => x.Index)
            .Select(x =>
            {
                var label = x.Row.DisplayMember.Trim();
                var value = list.StoresDisplay ? label : (x.Row.ValueMember ?? string.Empty).Trim();
                return new LookupItem(value, label);
            })
            .ToList();
    }

    /// <summary>True when the value is empty or one of the list's stored values (compared case-insensitively).</summary>
    public static async Task<bool> AllowsAsync(IBusinessDataStore store, BusinessDataList list, string? value, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return true;
        }

        var items = await ReadAsync(store, list, ct);
        return items is null || items.Any(item => string.Equals(item.Value.ToString(), value.Trim(), StringComparison.OrdinalIgnoreCase));
    }
}
