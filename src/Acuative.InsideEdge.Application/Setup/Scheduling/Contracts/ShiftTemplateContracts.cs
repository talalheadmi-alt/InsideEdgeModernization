namespace Acuative.InsideEdge.Application.Setup.Scheduling.Contracts;

/// <summary>
/// A technician of the legacy Shift Template list (EmployeeSql\ShiftTemplate_GetTech.sql): an employee of type TECH
/// that is active with an employment type valid for 360 (ARS), or that already has a shift template. FullName is
/// "Last, First" (dbo.f_concat), the legacy "Tech Name" column.
/// </summary>
public sealed record ShiftTechnicianDto(
    int EmployeeId,
    string LastName,
    string FirstName,
    string FullName,
    string? City,
    string? State,
    string? Zip,
    string? Country,
    string ActiveIndicator,
    string ConsultantIndicator,
    int? Zone,
    string? TitleDescription);

/// <summary>
/// The order of the technician list: one of the column keys below and the direction. Without a sort the list is in the
/// legacy order (last name, first name).
/// </summary>
public sealed record ShiftTechnicianSort(string Key, bool Descending)
{
    public const string EmployeeId = nameof(ShiftTechnicianDto.EmployeeId);
    public const string FullName = nameof(ShiftTechnicianDto.FullName);
    public const string City = nameof(ShiftTechnicianDto.City);
    public const string State = nameof(ShiftTechnicianDto.State);
    public const string Zip = nameof(ShiftTechnicianDto.Zip);
    public const string Country = nameof(ShiftTechnicianDto.Country);
    public const string ActiveIndicator = nameof(ShiftTechnicianDto.ActiveIndicator);
    public const string ConsultantIndicator = nameof(ShiftTechnicianDto.ConsultantIndicator);
    public const string Zone = nameof(ShiftTechnicianDto.Zone);
    public const string TitleDescription = nameof(ShiftTechnicianDto.TitleDescription);

    /// <summary>Every sortable column key.</summary>
    public static readonly IReadOnlyList<string> Keys =
        [EmployeeId, FullName, City, State, Zip, Country, ActiveIndicator, ConsultantIndicator, Zone, TitleDescription];
}

/// <summary>
/// The Shift Parameter of a technician (dbo.emp_shift_param, legacy ShiftTemplate_GetEmpShiftParamByEmpId.sql): the
/// default times, hours and costs that new template rows copy. Times are "HH:MM" (24-hour clock).
/// </summary>
public sealed record ShiftParameterDto(
    int EmployeeId,
    decimal TravelFromHours,
    decimal TravelToHours,
    decimal TravelMaxHours,
    decimal AlternateTravelToHours,
    string StartTime,
    string EndTime,
    decimal SnapTimeHours,
    decimal OvertimeHours,
    decimal CostPerKm,
    decimal CostPerHour,
    decimal CostOvertime,
    int LastUpdateUserId,
    DateTime LastUpdateDate,
    string? LastUpdateName,
    byte[] RowVersion);

/// <summary>What the legacy grid lets the user change in a template row (EnableDisableTemplateRow).</summary>
public static class ShiftTemplateEditable
{
    /// <summary>The row ended before today: nothing can change.</summary>
    public const string None = "None";

    /// <summary>The current template (started before today, ends after today): only Sched End Dt, the hours and the costs.</summary>
    public const string Limited = "Limited";

    /// <summary>Every field (a future template, or one that starts or ends today).</summary>
    public const string All = "All";
}

/// <summary>
/// One row of the Shift Template grid (dbo.emp_shift_template, legacy ShiftTemplate_GetEmpShiftTemplateByEmpId.sql): one
/// recurrence (week day) of a technician between two dates. <see cref="Editable"/> says which fields may change today.
/// </summary>
public sealed record ShiftTemplateRowDto(
    int TemplateId,
    int EmployeeId,
    DateTime StartDate,
    DateTime? EndDate,
    string Recurrence,
    string StartTime,
    string EndTime,
    decimal TravelToHours,
    decimal TravelFromHours,
    decimal TravelMaxHours,
    decimal SnapTimeHours,
    decimal CostPerKm,
    decimal CostPerHour,
    decimal CostOvertime,
    decimal AlternateTravelToHours,
    decimal OvertimeHours,
    int LastUpdateUserId,
    DateTime LastUpdateDate,
    byte[] RowVersion)
{
    /// <summary>"None", "Limited" or "All", see <see cref="ShiftTemplateEditable"/>.</summary>
    public string Editable { get; init; } = ShiftTemplateEditable.All;
}

/// <summary>
/// The screen data of one technician: the technician, its ARS Valid Ind (employee.emp_360_valid_ind), its Shift
/// Parameter (null when it has none yet) and all its template rows. Today is the server date the rules use.
/// </summary>
public sealed record ShiftTemplateDetailsDto(
    ShiftTechnicianDto Technician,
    string ArsValidIndicator,
    ShiftParameterDto? Parameter,
    IReadOnlyList<ShiftTemplateRowDto> Templates,
    DateTime Today);

/// <summary>An active recurrence (dbo.emp_shift_recurrence), the legacy Recurrence combo: MON, TUE, ...</summary>
public sealed record ShiftRecurrenceOption(string Code, string Description);

/// <summary>
/// The Shift Parameter fields and the technician's ARS Valid Ind. Creating and changing share them; a change sends
/// the rowVersion it read.
/// </summary>
public sealed class SaveShiftParameterRequest
{
    public decimal? TravelFromHours { get; set; }

    public decimal? TravelToHours { get; set; }

    public decimal? TravelMaxHours { get; set; }

    public decimal? AlternateTravelToHours { get; set; }

    /// <summary>"HH:MM" (24-hour clock).</summary>
    public string? StartTime { get; set; }

    /// <summary>"HH:MM" (24-hour clock), not before the start time.</summary>
    public string? EndTime { get; set; }

    public decimal? SnapTimeHours { get; set; }

    public decimal? OvertimeHours { get; set; }

    public decimal? CostPerKm { get; set; }

    public decimal? CostPerHour { get; set; }

    public decimal? CostOvertime { get; set; }

    /// <summary>Y or N: employee.emp_360_valid_ind.</summary>
    public string? ArsValidIndicator { get; set; }

    /// <summary>Required to change an existing parameter: the rowVersion read with it.</summary>
    public byte[]? RowVersion { get; set; }
}

/// <summary>The fields of one template row. Creating and changing share them; a change sends the rowVersion it read.</summary>
public sealed class SaveShiftTemplateRowRequest
{
    public DateTime? StartDate { get; set; }

    public DateTime? EndDate { get; set; }

    /// <summary>An active recurrence code (MON, TUE, ...).</summary>
    public string? Recurrence { get; set; }

    public string? StartTime { get; set; }

    public string? EndTime { get; set; }

    public decimal? TravelToHours { get; set; }

    public decimal? TravelFromHours { get; set; }

    public decimal? TravelMaxHours { get; set; }

    public decimal? SnapTimeHours { get; set; }

    public decimal? CostPerKm { get; set; }

    public decimal? CostPerHour { get; set; }

    public decimal? CostOvertime { get; set; }

    public decimal? AlternateTravelToHours { get; set; }

    public decimal? OvertimeHours { get; set; }

    /// <summary>Required to change an existing row: the rowVersion read with it.</summary>
    public byte[]? RowVersion { get; set; }
}

/// <summary>
/// The legacy Add Template button and its "Enter Template Dates" popup: one new row per recurrence with the Shift
/// Parameter values, from StartDate to EndDate. The current template ends the day before StartDate.
/// </summary>
public sealed class AddShiftTemplateRequest
{
    public DateTime? StartDate { get; set; }

    public DateTime? EndDate { get; set; }

    /// <summary>The recurrences that get a row; every active recurrence when left out (the legacy behaviour).</summary>
    public IReadOnlyList<string>? Recurrences { get; set; }
}

/// <summary>The checked values of a Shift Parameter, ready to store.</summary>
public sealed record ShiftParameterValues(
    decimal TravelFromHours,
    decimal TravelToHours,
    decimal TravelMaxHours,
    decimal AlternateTravelToHours,
    string StartTime,
    string EndTime,
    decimal SnapTimeHours,
    decimal OvertimeHours,
    decimal CostPerKm,
    decimal CostPerHour,
    decimal CostOvertime);

/// <summary>The checked values of a template row, ready to store.</summary>
public sealed record ShiftTemplateValues(
    DateTime StartDate,
    DateTime EndDate,
    string Recurrence,
    string StartTime,
    string EndTime,
    decimal TravelToHours,
    decimal TravelFromHours,
    decimal TravelMaxHours,
    decimal SnapTimeHours,
    decimal CostPerKm,
    decimal CostPerHour,
    decimal CostOvertime,
    decimal AlternateTravelToHours,
    decimal OvertimeHours);
