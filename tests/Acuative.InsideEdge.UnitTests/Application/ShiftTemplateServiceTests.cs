using Acuative.InsideEdge.Application.Setup.Catalog;
using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using Acuative.InsideEdge.Application.Setup.Scheduling.Contracts;
using Acuative.InsideEdge.Application.Setup.Scheduling.Services;

namespace Acuative.InsideEdge.UnitTests.Application;

/// <summary>
/// Legacy ShiftPlanner\EmpShiftTemplate.cs, ShiftTemplatePopUp.cs and usp_ShiftTemplate_Save: the technician list, the
/// Shift Parameter, the template rows and Add Template. Today is Tuesday 10 March 2026.
/// </summary>
public sealed class ShiftTemplateServiceTests
{
    private const int UserId = 12419;
    private static readonly DateTime Today = new(2026, 3, 10);

    private readonly FakeShiftTemplateDb _db = new();
    private readonly FakeShiftEmployeeSearch _search = new();
    private readonly ShiftTemplateUnitOfWork _unitOfWork;
    private readonly ShiftTemplateService _service;
    private readonly ShiftTemplateRowDto _past;
    private readonly ShiftTemplateRowDto _currentMonday;
    private readonly ShiftTemplateRowDto _currentTuesday;
    private readonly ShiftTemplateRowDto _future;

    public ShiftTemplateServiceTests()
    {
        _unitOfWork = new ShiftTemplateUnitOfWork(_db);
        _service = Create(UserId);

        _db.Technicians[7] = FakeShiftTemplateDb.Technician(7, "DOE", "JOHN");
        _db.Technicians[8] = FakeShiftTemplateDb.Technician(8, "ROE", "JANE");
        _db.Indicators[7] = "Y";
        _db.Indicators[8] = "N";
        _db.Indicators[9] = "N";
        _db.AddParameter(7);
        _past = _db.AddTemplate(7, "MON", new DateTime(2025, 1, 6), new DateTime(2025, 12, 31));
        _currentMonday = _db.AddTemplate(7, "MON", new DateTime(2026, 1, 1), new DateTime(2026, 12, 31));
        _currentTuesday = _db.AddTemplate(7, "TUE", new DateTime(2026, 1, 1), new DateTime(2026, 12, 31));
        _future = _db.AddTemplate(7, "WED", new DateTime(2027, 1, 1), new DateTime(2027, 6, 30));
    }

    private ShiftTemplateService Create(int? userId) =>
        new(_unitOfWork, _db, _db, _search, new FakeCurrentUser(userId), new FixedTimeProvider(new DateTimeOffset(2026, 3, 10, 9, 30, 0, TimeSpan.Zero)));

    private static SaveShiftParameterRequest Parameter(Action<SaveShiftParameterRequest>? change = null)
    {
        var request = new SaveShiftParameterRequest
        {
            TravelFromHours = 1.5m,
            TravelToHours = 1.5m,
            TravelMaxHours = 3m,
            AlternateTravelToHours = 1m,
            StartTime = "08:00",
            EndTime = "17:00",
            SnapTimeHours = 2m,
            OvertimeHours = 2m,
            CostPerKm = 0.25m,
            CostPerHour = 25m,
            CostOvertime = 37.5m,
            ArsValidIndicator = "N",
        };
        change?.Invoke(request);
        return request;
    }

    private static SaveShiftTemplateRowRequest Row(string recurrence, DateTime start, DateTime end, Action<SaveShiftTemplateRowRequest>? change = null)
    {
        var request = new SaveShiftTemplateRowRequest
        {
            StartDate = start,
            EndDate = end,
            Recurrence = recurrence,
            StartTime = "08:00",
            EndTime = "17:00",
            TravelToHours = 1.5m,
            TravelFromHours = 1.5m,
            TravelMaxHours = 3m,
            SnapTimeHours = 2m,
            CostPerKm = 0.25m,
            CostPerHour = 25m,
            CostOvertime = 37.5m,
            AlternateTravelToHours = 1m,
            OvertimeHours = 2m,
        };
        change?.Invoke(request);
        return request;
    }

    private static SaveShiftTemplateRowRequest Copy(ShiftTemplateRowDto row, Action<SaveShiftTemplateRowRequest>? change = null)
    {
        var request = Row(row.Recurrence, row.StartDate, row.EndDate!.Value, r =>
        {
            r.StartTime = row.StartTime;
            r.EndTime = row.EndTime;
            r.TravelToHours = row.TravelToHours;
            r.TravelFromHours = row.TravelFromHours;
            r.TravelMaxHours = row.TravelMaxHours;
            r.SnapTimeHours = row.SnapTimeHours;
            r.CostPerKm = row.CostPerKm;
            r.CostPerHour = row.CostPerHour;
            r.CostOvertime = row.CostOvertime;
            r.AlternateTravelToHours = row.AlternateTravelToHours;
            r.OvertimeHours = row.OvertimeHours;
            r.RowVersion = row.RowVersion;
        });
        change?.Invoke(request);
        return request;
    }

    private static AddShiftTemplateRequest Dates(DateTime? start, DateTime? end, params string[]? recurrences) =>
        new() { StartDate = start, EndDate = end, Recurrences = recurrences is { Length: > 0 } ? recurrences : null };

    // ---- Technicians ----

    [Fact]
    public void The_menu_opens_the_shift_template_screen()
    {
        Assert.Equal("shift-templates", SetupCatalog.RouteForMenu("EmpShiftTemplate"));
        Assert.Null(SetupCatalog.FindByMenuName("EmpShiftTemplate"));
    }

    [Fact]
    public async Task The_technician_list_checks_its_filters_and_pages_within_the_limit()
    {
        var badId = await _service.GetTechniciansAsync(0, null, false, 1, 25);
        Assert.Equal(["Please enter a valid Employee Id."], badId.Error.ValidationErrors!["EmployeeId"]);

        var badSort = await _service.GetTechniciansAsync(null, "password", false, 1, 25);
        Assert.Equal("query.invalid_sort", badSort.Error.Code);

        var sorted = await _service.GetTechniciansAsync(null, " fullname ", true, 0, 100000);
        Assert.True(sorted.IsSuccess);
        Assert.Equal(2, sorted.Value.TotalCount);
        Assert.Null(_db.LastList.EmployeeId);
        Assert.Equal(new ShiftTechnicianSort("FullName", true), _db.LastList.Sort);
        Assert.Equal((1, ShiftTemplateService.MaxPageSize), (_db.LastList.Page, _db.LastList.PageSize));

        var one = await _service.GetTechniciansAsync(7, null, false, 2, 25);
        Assert.Equal(7, Assert.Single(one.Value.Items).EmployeeId);
        Assert.Equal(7, _db.LastList.EmployeeId);
        Assert.Null(_db.LastList.Sort);
        Assert.Equal((2, 25), (_db.LastList.Page, _db.LastList.PageSize));
    }

    [Fact]
    public async Task The_last_name_search_keeps_each_technician_once()
    {
        _search.Matches.Add(new EmployeeSearchResult(7, "DOE", "JOHN", "TECHNICIAN", "Y", "DALLAS"));
        _search.Matches.Add(new EmployeeSearchResult(7, "DOE", "JOHN", "WAREHOUSE", "Y", "DALLAS"));
        _search.Matches.Add(new EmployeeSearchResult(9, "DOEL", "MARY", "SALES", "Y", "DALLAS"));

        var matches = await _service.SearchTechniciansAsync(" do ");

        Assert.Equal([7], matches.Select(m => m.EmployeeId));
        Assert.Equal("do", _search.LastPrefix);
        Assert.Empty(await _service.SearchTechniciansAsync("  "));
    }

    [Fact]
    public async Task The_details_say_what_each_template_row_lets_change_today()
    {
        var details = (await _service.GetAsync(7)).Value;

        Assert.Equal(("DOE, JOHN", "Y", Today), (details.Technician.FullName, details.ArsValidIndicator, details.Today));
        Assert.Equal(("08:00", "17:00", "SHAH, PRITI K."), (details.Parameter!.StartTime, details.Parameter.EndTime, details.Parameter.LastUpdateName));
        Assert.Equal(
            [
                (_past.TemplateId, ShiftTemplateEditable.None),
                (_currentMonday.TemplateId, ShiftTemplateEditable.Limited),
                (_currentTuesday.TemplateId, ShiftTemplateEditable.Limited),
                (_future.TemplateId, ShiftTemplateEditable.All),
            ],
            details.Templates.Select(t => (t.TemplateId, t.Editable)));

        var withoutParameter = (await _service.GetAsync(8)).Value;
        Assert.Null(withoutParameter.Parameter);
        Assert.Empty(withoutParameter.Templates);
    }

    [Fact]
    public async Task An_employee_outside_the_technician_list_is_not_found()
    {
        Assert.Equal("record.not_found", (await _service.GetAsync(9)).Error.Code);
        Assert.Equal("record.not_found", (await _service.GetAsync(0)).Error.Code);
        Assert.Equal("record.not_found", (await _service.CreateParameterAsync(9, Parameter())).Error.Code);
        Assert.Equal("record.not_found", (await _service.CreateTemplateAsync(9, Row("MON", Today, Today))).Error.Code);
        Assert.Equal("record.not_found", (await _service.UpdateTemplateAsync(7, 999, Copy(_future))).Error.Code);
    }

    // ---- Shift Parameter ----

    [Fact]
    public async Task A_shift_parameter_needs_valid_times_and_amounts_within_the_legacy_boxes()
    {
        var result = await _service.CreateParameterAsync(8, Parameter(p =>
        {
            p.StartTime = "25:00";
            p.EndTime = "8:60";
            p.TravelToHours = -0.5m;
            p.TravelMaxHours = 24.5m;
            p.CostPerKm = 10000m;
            p.CostOvertime = null;
            p.ArsValidIndicator = "X";
        }));

        var errors = result.Error.ValidationErrors!;
        Assert.Equal(["Invalid Start Time"], errors["StartTime"]);
        Assert.Equal(["Invalid End Time"], errors["EndTime"]);
        Assert.Equal(["Travel To Hrs should be greater or equal to 0"], errors["TravelToHours"]);
        Assert.Equal(["Travel Max Hrs should be 24 or less."], errors["TravelMaxHours"]);
        Assert.Equal(["Cost Km should be 9999.99 or less."], errors["CostPerKm"]);
        Assert.Equal(["Cost OT is required."], errors["CostOvertime"]);
        Assert.Equal(["Use Y or N."], errors["ArsValidIndicator"]);
        Assert.Empty(_db.Writes);
    }

    [Fact]
    public async Task The_end_time_may_equal_the_start_time_but_not_come_before_it()
    {
        var before = await _service.CreateParameterAsync(8, Parameter(p => (p.StartTime, p.EndTime) = ("17:00", "08:00")));
        Assert.Equal(["End Time should be greater than Start Time"], before.Error.ValidationErrors!["EndTime"]);

        var equal = await _service.CreateParameterAsync(8, Parameter(p => (p.StartTime, p.EndTime) = ("09:00", "9:00")));
        Assert.True(equal.IsSuccess);
    }

    [Fact]
    public async Task Adding_a_shift_parameter_stores_HH_MM_times_rounded_amounts_and_the_ars_valid_indicator()
    {
        var result = await _service.CreateParameterAsync(8, Parameter(p =>
        {
            p.StartTime = "8:00";
            p.EndTime = " 17:30 ";
            p.CostPerHour = 25.555m;
            p.ArsValidIndicator = "y";
        }));

        Assert.True(result.IsSuccess);
        var saved = _db.Parameters[8];
        Assert.Equal(("08:00", "17:30", 25.56m, UserId), (saved.StartTime, saved.EndTime, saved.CostPerHour, saved.LastUpdateUserId));
        Assert.Equal("Y", _db.Indicators[8]);
        Assert.Equal(["insert parameter 8", "ars 8 Y"], _db.Writes);
        Assert.Equal(1, _unitOfWork.Transactions);
        Assert.Equal(UserId, _db.LastUserId);
    }

    [Fact]
    public async Task A_technician_has_one_shift_parameter()
    {
        var result = await _service.CreateParameterAsync(7, Parameter());

        Assert.Equal("record.duplicate", result.Error.Code);
        Assert.Equal("This technician already has a Shift Parameter.", result.Error.Message);
        Assert.Empty(_db.Writes);
    }

    [Fact]
    public async Task Changing_the_shift_parameter_needs_the_row_version_read()
    {
        var missing = await _service.UpdateParameterAsync(7, Parameter());
        Assert.Equal("record.row_version_required", missing.Error.Code);

        var stale = await _service.UpdateParameterAsync(7, Parameter(p => p.RowVersion = [9, 9, 9, 9]));
        Assert.Equal("record.concurrency_conflict", stale.Error.Code);

        var none = await _service.UpdateParameterAsync(8, Parameter(p => p.RowVersion = [1]));
        Assert.Equal("record.not_found", none.Error.Code);

        var version = _db.Parameters[7].RowVersion;
        var saved = await _service.UpdateParameterAsync(7, Parameter(p =>
        {
            p.RowVersion = version;
            p.TravelToHours = 2m;
            p.ArsValidIndicator = "N";
        }));

        Assert.True(saved.IsSuccess);
        Assert.Equal(2m, saved.Value.TravelToHours);
        Assert.Equal(["update parameter 7", "ars 7 N"], _db.Writes);
    }

    [Fact]
    public async Task Changing_the_shift_parameter_leaves_the_template_rows_as_they_are()
    {
        var version = _db.Parameters[7].RowVersion;
        await _service.UpdateParameterAsync(7, Parameter(p => (p.RowVersion, p.StartTime, p.ArsValidIndicator) = (version, "07:00", "Y")));

        Assert.All(_db.Templates, t => Assert.Equal("08:00", t.StartTime));
    }

    [Fact]
    public async Task Writes_need_a_signed_in_user()
    {
        var anonymous = Create(null);

        Assert.Equal("auth.not_authenticated", (await anonymous.CreateParameterAsync(8, Parameter())).Error.Code);
        Assert.Equal("auth.not_authenticated", (await anonymous.CreateTemplateAsync(7, Row("THU", Today, Today))).Error.Code);
        Assert.Equal("auth.not_authenticated", (await anonymous.AddTemplateAsync(7, Dates(Today.AddDays(1), Today.AddDays(30)))).Error.Code);
        Assert.Empty(_db.Writes);
    }

    // ---- Template rows ----

    [Fact]
    public async Task A_new_template_row_starts_today_or_later_and_ends_on_or_after_its_start()
    {
        var past = await _service.CreateTemplateAsync(7, Row("THU", Today.AddDays(-1), Today.AddDays(30)));
        Assert.Equal(["Scheduled Start Date cannot be less than today"], past.Error.ValidationErrors!["StartDate"]);

        var backwards = await _service.CreateTemplateAsync(7, Row("THU", Today.AddDays(5), Today.AddDays(4)));
        Assert.Equal(["Scheduled End Date should be greater than Scheduled Start Date"], backwards.Error.ValidationErrors!["EndDate"]);

        var outOfRange = await _service.CreateTemplateAsync(7, Row("THU", Today, new DateTime(2080, 1, 1)));
        Assert.Equal(["Enter a date between 01/01/1900 and 06/06/2079."], outOfRange.Error.ValidationErrors!["EndDate"]);
        Assert.Empty(_db.Writes);

        var oneDay = await _service.CreateTemplateAsync(7, Row("thu", Today, Today, r => (r.StartTime, r.EndTime) = ("7:30", "16:00")));
        Assert.True(oneDay.IsSuccess);
        Assert.Equal(("THU", "07:30", "16:00", ShiftTemplateEditable.All, UserId), (oneDay.Value.Recurrence, oneDay.Value.StartTime, oneDay.Value.EndTime, oneDay.Value.Editable, oneDay.Value.LastUpdateUserId));
    }

    [Fact]
    public async Task A_template_row_needs_its_dates_a_recurrence_times_and_amounts_of_0_or_more()
    {
        var result = await _service.CreateTemplateAsync(7, new SaveShiftTemplateRowRequest { CostPerKm = -1m, OvertimeHours = 0m });

        var errors = result.Error.ValidationErrors!;
        Assert.Equal(["Invalid Scheduled Start Date"], errors["StartDate"]);
        Assert.Equal(["Invalid Scheduled End Date"], errors["EndDate"]);
        Assert.Equal(["Recurrence cannot be empty"], errors["Recurrence"]);
        Assert.Equal(["Invalid Start Time"], errors["StartTime"]);
        Assert.Equal(["Invalid End Time"], errors["EndTime"]);
        Assert.Equal(["Cost Km should be greater or equal to 0"], errors["CostPerKm"]);
        Assert.Equal(["Travel To Hrs is required."], errors["TravelToHours"]);
        Assert.False(errors.ContainsKey("OvertimeHours"));
    }

    [Fact]
    public async Task The_recurrence_is_an_active_one()
    {
        var unknown = await _service.CreateTemplateAsync(7, Row("SAT", Today, Today.AddDays(7)));
        Assert.Equal(["Select an active recurrence from the list."], unknown.Error.ValidationErrors!["Recurrence"]);

        var tooLong = await _service.CreateTemplateAsync(7, Row("MONDAY", Today, Today.AddDays(7)));
        Assert.Equal(["Select an active recurrence from the list."], tooLong.Error.ValidationErrors!["Recurrence"]);
    }

    [Fact]
    public async Task The_same_recurrence_cannot_be_in_two_rows_whose_dates_overlap_end_dates_included()
    {
        var lastDay = await _service.CreateTemplateAsync(7, Row("MON", new DateTime(2026, 12, 31), new DateTime(2027, 1, 31)));
        Assert.Equal(["Duplicate recurrence row not allowed for given time period"], lastDay.Error.ValidationErrors![""]);

        var otherDay = await _service.CreateTemplateAsync(7, Row("THU", new DateTime(2026, 12, 31), new DateTime(2027, 1, 31)));
        Assert.True(otherDay.IsSuccess);

        var nextDay = await _service.CreateTemplateAsync(7, Row("mon", new DateTime(2027, 1, 1), new DateTime(2027, 1, 31)));
        Assert.True(nextDay.IsSuccess);
        Assert.Equal("MON", nextDay.Value.Recurrence);
    }

    [Fact]
    public async Task Template_rows_need_the_shift_parameter()
    {
        var result = await _service.CreateTemplateAsync(8, Row("MON", Today, Today.AddDays(7)));

        Assert.Equal(["Please add and save Shift Parameter before adding new template"], result.Error.ValidationErrors![""]);
        Assert.Empty(_db.Writes);
    }

    [Fact]
    public async Task A_row_that_ended_before_today_cannot_change()
    {
        var result = await _service.UpdateTemplateAsync(7, _past.TemplateId, Copy(_past, r => r.TravelToHours = 2m));

        Assert.Equal(["A template row that ended before today cannot be changed."], result.Error.ValidationErrors![""]);
        Assert.Empty(_db.Writes);
    }

    [Fact]
    public async Task The_current_template_changes_only_its_end_date_hours_and_costs()
    {
        var locked = await _service.UpdateTemplateAsync(7, _currentMonday.TemplateId, Copy(_currentMonday, r =>
        {
            r.StartDate = new DateTime(2026, 2, 1);
            r.Recurrence = "FRI";
            r.StartTime = "09:00";
            r.EndTime = "18:00";
        }));
        var errors = locked.Error.ValidationErrors!;
        const string message = "The Sched Start Dt, Recurrence, Start Time and End Time of the current template cannot be changed.";
        Assert.Equal([message], errors["StartDate"]);
        Assert.Equal([message], errors["Recurrence"]);
        Assert.Equal([message], errors["StartTime"]);
        Assert.Equal([message], errors["EndTime"]);

        var allowed = await _service.UpdateTemplateAsync(7, _currentMonday.TemplateId, Copy(_currentMonday, r =>
        {
            r.EndDate = new DateTime(2026, 6, 30);
            r.TravelToHours = 2.25m;
            r.CostOvertime = 40m;
            r.StartTime = "8:00";
        }));

        Assert.True(allowed.IsSuccess);
        Assert.Equal(new DateTime(2026, 6, 30), allowed.Value.EndDate);
        Assert.Equal((2.25m, 40m, "08:00"), (allowed.Value.TravelToHours, allowed.Value.CostOvertime, allowed.Value.StartTime));
        Assert.Equal([$"update template {_currentMonday.TemplateId}"], _db.Writes);
    }

    [Fact]
    public async Task A_future_row_can_change_every_field_and_an_existing_row_may_start_before_today()
    {
        var result = await _service.UpdateTemplateAsync(7, _future.TemplateId, Copy(_future, r =>
        {
            r.StartDate = new DateTime(2026, 3, 1);
            r.EndDate = new DateTime(2026, 3, 20);
            r.Recurrence = "FRI";
            r.StartTime = "09:00";
            r.EndTime = "18:00";
        }));

        Assert.True(result.IsSuccess);
        Assert.Equal(("FRI", "09:00", new DateTime(2026, 3, 1)), (result.Value.Recurrence, result.Value.StartTime, result.Value.StartDate));
        Assert.Equal(ShiftTemplateEditable.Limited, result.Value.Editable);
    }

    [Fact]
    public async Task Changing_a_row_needs_the_row_version_read_and_keeps_the_overlap_rule()
    {
        var missing = await _service.UpdateTemplateAsync(7, _future.TemplateId, Copy(_future, r => r.RowVersion = null));
        Assert.Equal("record.row_version_required", missing.Error.Code);

        var stale = await _service.UpdateTemplateAsync(7, _future.TemplateId, Copy(_future, r => r.RowVersion = [1, 2, 3]));
        Assert.Equal("record.concurrency_conflict", stale.Error.Code);

        var overlap = await _service.UpdateTemplateAsync(7, _future.TemplateId, Copy(_future, r => (r.Recurrence, r.StartDate) = ("TUE", new DateTime(2026, 12, 31))));
        Assert.Equal(["Duplicate recurrence row not allowed for given time period"], overlap.Error.ValidationErrors![""]);
        Assert.Empty(_db.Writes);
    }

    // ---- Add Template ----

    [Fact]
    public async Task The_template_dates_popup_checks_its_dates_like_the_legacy_one()
    {
        var none = await _service.AddTemplateAsync(7, Dates(null, null));
        Assert.Equal(["Please enter Start Date"], none.Error.ValidationErrors!["StartDate"]);
        Assert.Equal(["Please enter End Date"], none.Error.ValidationErrors!["EndDate"]);

        var past = await _service.AddTemplateAsync(7, Dates(Today.AddDays(-1), Today.AddDays(30)));
        Assert.Equal(["Please enter Start Date >= Today"], past.Error.ValidationErrors!["StartDate"]);

        var sameDay = await _service.AddTemplateAsync(7, Dates(Today, Today));
        Assert.Equal(["Please enter End Date > Start Date"], sameDay.Error.ValidationErrors!["EndDate"]);
        Assert.Empty(_db.Writes);
    }

    [Fact]
    public async Task Add_template_ends_the_current_template_the_day_before_and_adds_a_row_per_recurrence_from_the_parameter()
    {
        var result = await _service.AddTemplateAsync(7, Dates(new DateTime(2026, 4, 1), new DateTime(2026, 12, 31)));

        Assert.True(result.IsSuccess);
        Assert.Equal(new DateTime(2026, 3, 31), _db.Row(_currentMonday.TemplateId).EndDate);
        Assert.Equal(new DateTime(2026, 3, 31), _db.Row(_currentTuesday.TemplateId).EndDate);
        Assert.Equal(_past.EndDate, _db.Row(_past.TemplateId).EndDate);
        Assert.Equal(_future.EndDate, _db.Row(_future.TemplateId).EndDate);

        var added = result.Value.Templates.Where(t => t.StartDate == new DateTime(2026, 4, 1)).ToList();
        Assert.Equal(["FRI", "MON", "THU", "TUE", "WED"], added.Select(t => t.Recurrence));
        var parameter = _db.Parameters[7];
        Assert.All(added, row =>
        {
            Assert.Equal(new DateTime(2026, 12, 31), row.EndDate);
            Assert.Equal((parameter.StartTime, parameter.EndTime), (row.StartTime, row.EndTime));
            Assert.Equal(
                (parameter.TravelToHours, parameter.TravelFromHours, parameter.TravelMaxHours, parameter.SnapTimeHours, parameter.AlternateTravelToHours, parameter.OvertimeHours),
                (row.TravelToHours, row.TravelFromHours, row.TravelMaxHours, row.SnapTimeHours, row.AlternateTravelToHours, row.OvertimeHours));
            Assert.Equal((parameter.CostPerKm, parameter.CostPerHour, parameter.CostOvertime), (row.CostPerKm, row.CostPerHour, row.CostOvertime));
            Assert.Equal((UserId, ShiftTemplateEditable.All), (row.LastUpdateUserId, row.Editable));
        });
        Assert.Equal(9, result.Value.Templates.Count);
        Assert.Equal(1, _unitOfWork.Transactions);
    }

    [Fact]
    public async Task A_new_template_that_starts_on_the_last_day_of_the_current_one_still_ends_it_the_day_before()
    {
        var result = await _service.AddTemplateAsync(7, Dates(new DateTime(2026, 12, 31), new DateTime(2027, 3, 31), "MON"));

        Assert.True(result.IsSuccess);
        Assert.Equal(new DateTime(2026, 12, 30), _db.Row(_currentMonday.TemplateId).EndDate);
        Assert.Equal(new DateTime(2026, 12, 30), _db.Row(_currentTuesday.TemplateId).EndDate);
    }

    [Fact]
    public async Task Add_template_can_leave_out_recurrences_but_not_all_of_them()
    {
        var empty = await _service.AddTemplateAsync(7, new AddShiftTemplateRequest { StartDate = Today.AddDays(1), EndDate = Today.AddDays(30), Recurrences = [" "] });
        Assert.Equal(["Select at least one recurrence."], empty.Error.ValidationErrors!["Recurrences"]);

        var unknown = await _service.AddTemplateAsync(7, Dates(Today.AddDays(1), Today.AddDays(30), "SAT"));
        Assert.Equal(["Select an active recurrence from the list."], unknown.Error.ValidationErrors!["Recurrences"]);

        var some = await _service.AddTemplateAsync(7, Dates(new DateTime(2026, 4, 1), new DateTime(2026, 6, 30), "tue", "MON"));
        Assert.True(some.IsSuccess);
        Assert.Equal(["MON", "TUE"], some.Value.Templates.Where(t => t.StartDate == new DateTime(2026, 4, 1)).Select(t => t.Recurrence));
    }

    [Fact]
    public async Task Add_template_refuses_a_template_that_overlaps_a_future_one_and_saves_nothing()
    {
        var result = await _service.AddTemplateAsync(7, Dates(new DateTime(2026, 12, 1), new DateTime(2027, 2, 28)));

        Assert.Equal(["Duplicate recurrence row not allowed for given time period"], result.Error.ValidationErrors![""]);
        Assert.Empty(_db.Writes);
        Assert.Equal(new DateTime(2026, 12, 31), _db.Row(_currentMonday.TemplateId).EndDate);
    }

    [Fact]
    public async Task Nothing_of_add_template_is_saved_when_one_write_fails()
    {
        _db.FailInsertAfter = 2;
        var before = _db.Templates.ToList();

        var result = await _service.AddTemplateAsync(7, Dates(new DateTime(2026, 4, 1), new DateTime(2026, 12, 31)));

        Assert.Equal("record.invalid_reference", result.Error.Code);
        Assert.Equal(before, _db.Templates);
        Assert.Equal(1, _unitOfWork.Rollbacks);
    }

    [Fact]
    public async Task Add_template_needs_the_shift_parameter()
    {
        var result = await _service.AddTemplateAsync(8, Dates(Today.AddDays(1), Today.AddDays(30)));

        Assert.Equal(["Please add and save Shift Parameter before adding new template"], result.Error.ValidationErrors![""]);
    }
}
