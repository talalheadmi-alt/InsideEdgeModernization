using System.Globalization;
using System.Text.RegularExpressions;
using Acuative.InsideEdge.Application.Setup.Scheduling.Contracts;

namespace Acuative.InsideEdge.Application.Setup.Scheduling.Services;

/// <summary>The rules of the legacy Shift Template screen that need no database (EmpShiftTemplate.cs and DatePeriod).</summary>
public static partial class ShiftTemplateRules
{
    /// <summary>The legacy Shift Parameter hours boxes (TNumericUpDown) stop at 24.</summary>
    public const decimal MaximumParameterHours = 24m;

    /// <summary>The legacy Shift Parameter cost boxes (CurrencyTextBox RangeMax).</summary>
    public const decimal MaximumParameterCost = 9999.99m;

    /// <summary>The hours and cost columns are decimal(7,2); the legacy template grid had no other limit.</summary>
    public const decimal MaximumColumnValue = 99999.99m;

    /// <summary>emp_shift_template.recurrence is char(5).</summary>
    public const int RecurrenceMaxLength = 5;

    /// <summary>smalldatetime range of sched_start_dt and sched_end_dt.</summary>
    public static readonly DateTime MinimumDate = new(1900, 1, 1);

    public static readonly DateTime MaximumDate = new(2079, 6, 6);

    [GeneratedRegex(@"^\s*(\d{1,2}):(\d{2})\s*$", RegexOptions.CultureInvariant)]
    private static partial Regex TimePattern();

    /// <summary>
    /// "8:05" or "08:05" as "08:05" (the char(5) the legacy screen stores); null when the text is not a time of the
    /// 24-hour clock (the legacy DateTime.TryParse of the "##:##" masked box).
    /// </summary>
    public static string? NormalizeTime(string? value)
    {
        if (value is null)
        {
            return null;
        }

        var match = TimePattern().Match(value);
        if (!match.Success)
        {
            return null;
        }

        var hours = int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
        var minutes = int.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture);
        return hours <= 23 && minutes <= 59
            ? string.Create(CultureInfo.InvariantCulture, $"{hours:00}:{minutes:00}")
            : null;
    }

    /// <summary>
    /// Legacy DatePeriod.IsOverLap with the end dates included: two periods overlap unless one ends before the other
    /// starts. A period that ends before it starts overlaps nothing; a missing end date never ends.
    /// </summary>
    public static bool Overlaps(DateTime start, DateTime? end, DateTime otherStart, DateTime? otherEnd)
    {
        var first = start.Date;
        var last = end?.Date ?? DateTime.MaxValue;
        var otherFirst = otherStart.Date;
        var otherLast = otherEnd?.Date ?? DateTime.MaxValue;
        if (first > last || otherFirst > otherLast)
        {
            return false;
        }

        return first <= otherLast && last >= otherFirst;
    }

    /// <summary>
    /// Legacy EnableDisableTemplateRow: a row that started before today and ends after today is the current template
    /// (only its end date, hours and costs can change); a row that ended before today is closed; every other row
    /// (future, or starting or ending today) can change completely.
    /// </summary>
    public static string EditableOf(DateTime start, DateTime? end, DateTime today)
    {
        var last = end?.Date ?? DateTime.MaxValue;
        if (start.Date < today.Date && last > today.Date)
        {
            return ShiftTemplateEditable.Limited;
        }

        return last < today.Date ? ShiftTemplateEditable.None : ShiftTemplateEditable.All;
    }

    /// <summary>Codes compared like the char(5) columns: trimmed, any case.</summary>
    public static bool SameCode(string? left, string? right) =>
        string.Equals(left?.Trim(), right?.Trim(), StringComparison.OrdinalIgnoreCase);
}
