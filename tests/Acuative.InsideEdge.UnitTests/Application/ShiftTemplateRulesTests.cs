using Acuative.InsideEdge.Application.Setup.Scheduling.Contracts;
using Acuative.InsideEdge.Application.Setup.Scheduling.Services;

namespace Acuative.InsideEdge.UnitTests.Application;

/// <summary>The rules of the legacy Shift Template screen that need no database (EmpShiftTemplate.cs and DatePeriod).</summary>
public sealed class ShiftTemplateRulesTests
{
    private static readonly DateTime Today = new(2026, 3, 10);

    [Theory]
    [InlineData("8:05", "08:05")]
    [InlineData("08:05", "08:05")]
    [InlineData(" 17:30 ", "17:30")]
    [InlineData("00:00", "00:00")]
    [InlineData("23:59", "23:59")]
    [InlineData("24:00", null)]
    [InlineData("07:60", null)]
    [InlineData("0800", null)]
    [InlineData("8:5", null)]
    [InlineData("abc", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void A_time_is_HH_MM_of_the_24_hour_clock(string? entered, string? stored) =>
        Assert.Equal(stored, ShiftTemplateRules.NormalizeTime(entered));

    [Fact]
    public void Two_periods_overlap_when_they_share_a_day_end_dates_included()
    {
        var january = (Start: new DateTime(2026, 1, 1), End: new DateTime(2026, 1, 31));

        Assert.True(ShiftTemplateRules.Overlaps(january.Start, january.End, new DateTime(2026, 1, 31), new DateTime(2026, 2, 28)));
        Assert.True(ShiftTemplateRules.Overlaps(january.Start, january.End, new DateTime(2025, 12, 1), new DateTime(2026, 1, 1)));
        Assert.True(ShiftTemplateRules.Overlaps(january.Start, january.End, new DateTime(2026, 1, 10), new DateTime(2026, 1, 10)));
        Assert.False(ShiftTemplateRules.Overlaps(january.Start, january.End, new DateTime(2026, 2, 1), new DateTime(2026, 2, 28)));
        Assert.False(ShiftTemplateRules.Overlaps(january.Start, january.End, new DateTime(2026, 1, 20), new DateTime(2026, 1, 10)));
        Assert.True(ShiftTemplateRules.Overlaps(january.Start, null, new DateTime(2030, 1, 1), new DateTime(2030, 1, 2)));
    }

    [Theory]
    [InlineData("2026-03-09", "2026-03-11", ShiftTemplateEditable.Limited)]
    [InlineData("2026-01-01", null, ShiftTemplateEditable.Limited)]
    [InlineData("2026-03-10", "2026-12-31", ShiftTemplateEditable.All)]
    [InlineData("2026-01-01", "2026-03-10", ShiftTemplateEditable.All)]
    [InlineData("2027-01-01", "2027-06-30", ShiftTemplateEditable.All)]
    [InlineData("2026-01-01", "2026-03-09", ShiftTemplateEditable.None)]
    public void The_legacy_grid_locks_old_rows_and_part_of_the_current_template(string start, string? end, string editable) =>
        Assert.Equal(editable, ShiftTemplateRules.EditableOf(DateTime.Parse(start, System.Globalization.CultureInfo.InvariantCulture), end is null ? null : DateTime.Parse(end, System.Globalization.CultureInfo.InvariantCulture), Today));

    [Fact]
    public void Codes_compare_like_the_char_5_columns()
    {
        Assert.True(ShiftTemplateRules.SameCode("MON  ", "mon"));
        Assert.False(ShiftTemplateRules.SameCode("MON", "TUE"));
    }
}
