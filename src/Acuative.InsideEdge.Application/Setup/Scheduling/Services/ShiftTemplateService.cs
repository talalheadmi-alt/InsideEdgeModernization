using System.Globalization;
using Acuative.InsideEdge.Application.Common.Exceptions;
using Acuative.InsideEdge.Application.Common.Resources;
using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Interfaces.Identity;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using Acuative.InsideEdge.Application.Setup.Employees.Persistence;
using Acuative.InsideEdge.Application.Setup.Scheduling.Contracts;
using Acuative.InsideEdge.Application.Setup.Scheduling.Persistence;
using Acuative.InsideEdge.Application.Setup.Shared;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.Application.Setup.Scheduling.Services;

/// <summary>
/// The Shift Template screen (legacy ShiftPlanner\EmpShiftTemplate.cs, ShiftTemplatePopUp.cs and usp_ShiftTemplate_Save).
/// A technician of the legacy list has one Shift Parameter (default times, hours and costs) and template rows, one per
/// recurrence (week day) between two dates. The legacy screen edited everything in grids and saved it together; here
/// the parameter, each template row and each Add Template are saved on their own, with the legacy rules:
/// times are HH:MM and the end time is not before the start time; hours and costs are 0 or more; a new row starts
/// today or later; the end date is not before the start date; one recurrence of a technician cannot be in two rows
/// with overlapping dates; a row that ended before today cannot change and the current one only changes its end date,
/// hours and costs; template rows need the Shift Parameter. Add Template ends the current template the day before the
/// new start date and adds one row per recurrence with the parameter values. Every write sets last_update_userid and
/// last_update_dt and matches the curr_timestamp that was read.
/// </summary>
public sealed class ShiftTemplateService(
    IUnitOfWork unitOfWork,
    IShiftTemplateQueries queries,
    IShiftTemplateStore store,
    IEmployeeSearchQueries employeeSearch,
    ICurrentUser currentUser,
    TimeProvider timeProvider) : IShiftTemplateService
{
    public const int MaxPageSize = 200;

    private const string StartTimeField = nameof(SaveShiftTemplateRowRequest.StartTime);
    private const string EndTimeField = nameof(SaveShiftTemplateRowRequest.EndTime);
    private const string StartDateField = nameof(SaveShiftTemplateRowRequest.StartDate);
    private const string EndDateField = nameof(SaveShiftTemplateRowRequest.EndDate);
    private const string RecurrenceField = nameof(SaveShiftTemplateRowRequest.Recurrence);
    private const string RecurrencesField = nameof(AddShiftTemplateRequest.Recurrences);

    private static Error ParameterExists => Error.Conflict("record.duplicate", ErrorMessages.ShiftTemplateParameterExists);

    private static Error ParameterRequired => ObjectValidator.Field(string.Empty, ErrorMessages.ShiftTemplateParameterRequired);

    private static Error Overlap => ObjectValidator.Field(string.Empty, ErrorMessages.ShiftTemplateRecurrenceOverlap);

    /// <summary>The date the legacy rules compare with (the legacy screen used DateTime.Today).</summary>
    private DateTime Today => timeProvider.GetLocalNow().Date;

    public async Task<Result<PagedResult<ShiftTechnicianDto>>> GetTechniciansAsync(
        int? employeeId, string? sortBy, bool descending, int page, int pageSize, CancellationToken ct = default)
    {
        if (employeeId is <= 0)
        {
            return ObjectValidator.Field("EmployeeId", ErrorMessages.LoginActivityEmployeeInvalid);
        }

        ShiftTechnicianSort? sort = null;
        if (!string.IsNullOrWhiteSpace(sortBy))
        {
            var key = ShiftTechnicianSort.Keys.FirstOrDefault(k => string.Equals(k, sortBy.Trim(), StringComparison.OrdinalIgnoreCase));
            if (key is null)
            {
                // The same error as the generic setup lists (DapperReadRepository).
                return Error.Validation("query.invalid_sort", $"The list cannot be sorted by '{sortBy.Trim()}'.");
            }

            sort = new ShiftTechnicianSort(key, descending);
        }

        return await queries.GetTechniciansAsync(employeeId, sort, Math.Max(1, page), Math.Clamp(pageSize, 1, MaxPageSize), ct);
    }

    public async Task<IReadOnlyList<EmployeeSearchResult>> SearchTechniciansAsync(string? lastName, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(lastName))
        {
            return [];
        }

        var matches = await employeeSearch.SearchByLastNameAsync(lastName.Trim(), ct);
        if (matches.Count == 0)
        {
            return [];
        }

        var technicians = (await queries.FilterTechniciansAsync(matches.Select(m => m.EmployeeId).Distinct().ToList(), ct)).ToHashSet();

        // The shared search returns one row per employee type: one row per technician here.
        return matches.Where(m => technicians.Contains(m.EmployeeId)).GroupBy(m => m.EmployeeId).Select(g => g.First()).ToList();
    }

    public async Task<Result<ShiftTemplateDetailsDto>> GetAsync(int employeeId, CancellationToken ct = default)
    {
        var technician = employeeId > 0 ? await queries.FindTechnicianAsync(employeeId, ct) : null;
        if (technician is null)
        {
            return GenericErrors.NotFound;
        }

        return await DetailsAsync(technician, ct);
    }

    public Task<IReadOnlyList<ShiftRecurrenceOption>> GetRecurrencesAsync(CancellationToken ct = default) => queries.GetActiveRecurrencesAsync(ct);

    public async Task<Result<ShiftParameterDto>> CreateParameterAsync(int employeeId, SaveShiftParameterRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (currentUser.EmployeeId is not { } userId)
        {
            return AuthErrors.NotAuthenticated;
        }

        var errors = new FieldErrors();
        var parsed = ParseParameter(request, errors);
        if (errors.ToError() is { } invalid)
        {
            return invalid;
        }

        if (await queries.FindTechnicianAsync(employeeId, ct) is null)
        {
            return GenericErrors.NotFound;
        }

        if (await queries.FindParameterAsync(employeeId, ct) is not null)
        {
            return ParameterExists;
        }

        try
        {
            await unitOfWork.ExecuteInTransactionAsync(
                async token =>
                {
                    await store.InsertParameterAsync(employeeId, parsed.Values, userId, token);
                    await store.SetArsValidIndicatorAsync(employeeId, parsed.Indicator, userId, token);
                },
                ct: ct);
        }
        catch (DuplicateKeyException)
        {
            return ParameterExists;
        }
        catch (ReferenceConstraintException)
        {
            return GenericErrors.InvalidReference;
        }

        var saved = await queries.FindParameterAsync(employeeId, ct);
        return saved is null ? GenericErrors.NotFound : saved;
    }

    public async Task<Result<ShiftParameterDto>> UpdateParameterAsync(int employeeId, SaveShiftParameterRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (currentUser.EmployeeId is not { } userId)
        {
            return AuthErrors.NotAuthenticated;
        }

        var errors = new FieldErrors();
        var parsed = ParseParameter(request, errors);
        if (errors.ToError() is { } invalid)
        {
            return invalid;
        }

        if (request.RowVersion is not { Length: > 0 } rowVersion)
        {
            return GenericErrors.RowVersionRequired;
        }

        if (await queries.FindTechnicianAsync(employeeId, ct) is null || await queries.FindParameterAsync(employeeId, ct) is null)
        {
            return GenericErrors.NotFound;
        }

        try
        {
            await unitOfWork.ExecuteInTransactionAsync(
                async token =>
                {
                    await store.UpdateParameterAsync(employeeId, parsed.Values, rowVersion, userId, token);
                    await store.SetArsValidIndicatorAsync(employeeId, parsed.Indicator, userId, token);
                },
                ct: ct);
        }
        catch (ConcurrencyConflictException)
        {
            return GenericErrors.ConcurrencyConflict;
        }
        catch (ReferenceConstraintException)
        {
            return GenericErrors.InvalidReference;
        }

        var saved = await queries.FindParameterAsync(employeeId, ct);
        return saved is null ? GenericErrors.NotFound : saved;
    }

    public async Task<Result<ShiftTemplateRowDto>> CreateTemplateAsync(int employeeId, SaveShiftTemplateRowRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (currentUser.EmployeeId is not { } userId)
        {
            return AuthErrors.NotAuthenticated;
        }

        var today = Today;
        var errors = new FieldErrors();
        var values = ParseTemplate(request, errors, newRowToday: today);
        if (errors.ToError() is { } invalid)
        {
            return invalid;
        }

        if (await queries.FindTechnicianAsync(employeeId, ct) is null)
        {
            return GenericErrors.NotFound;
        }

        if (await queries.FindParameterAsync(employeeId, ct) is null)
        {
            return ParameterRequired;
        }

        if (!await IsActiveRecurrenceAsync(values.Recurrence, ct))
        {
            return ObjectValidator.Field(RecurrenceField, ErrorMessages.ShiftTemplateRecurrenceInvalid);
        }

        if (OverlapsAny(await queries.GetTemplatesAsync(employeeId, ct), values, exceptTemplateId: null))
        {
            return Overlap;
        }

        int templateId;
        try
        {
            templateId = await unitOfWork.ExecuteInTransactionAsync(token => store.InsertTemplateAsync(employeeId, values, userId, token), ct: ct);
        }
        catch (ReferenceConstraintException)
        {
            return GenericErrors.InvalidReference;
        }

        return await ReloadAsync(employeeId, templateId, today, ct);
    }

    public async Task<Result<ShiftTemplateRowDto>> UpdateTemplateAsync(
        int employeeId, int templateId, SaveShiftTemplateRowRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (currentUser.EmployeeId is not { } userId)
        {
            return AuthErrors.NotAuthenticated;
        }

        var today = Today;
        var errors = new FieldErrors();
        var values = ParseTemplate(request, errors, newRowToday: null);
        if (errors.ToError() is { } invalid)
        {
            return invalid;
        }

        if (request.RowVersion is not { Length: > 0 } rowVersion)
        {
            return GenericErrors.RowVersionRequired;
        }

        if (await queries.FindTechnicianAsync(employeeId, ct) is null)
        {
            return GenericErrors.NotFound;
        }

        var rows = await queries.GetTemplatesAsync(employeeId, ct);
        var existing = rows.FirstOrDefault(r => r.TemplateId == templateId);
        if (existing is null)
        {
            return GenericErrors.NotFound;
        }

        switch (ShiftTemplateRules.EditableOf(existing.StartDate, existing.EndDate, today))
        {
            case ShiftTemplateEditable.None:
                return ObjectValidator.Field(string.Empty, ErrorMessages.ShiftTemplatePastRowLocked);
            case ShiftTemplateEditable.Limited when LockedChanges(existing, values) is { } locked:
                return locked;
        }

        if (!ShiftTemplateRules.SameCode(existing.Recurrence, values.Recurrence) && !await IsActiveRecurrenceAsync(values.Recurrence, ct))
        {
            return ObjectValidator.Field(RecurrenceField, ErrorMessages.ShiftTemplateRecurrenceInvalid);
        }

        if (OverlapsAny(rows, values, templateId))
        {
            return Overlap;
        }

        try
        {
            await unitOfWork.ExecuteInTransactionAsync(token => store.UpdateTemplateAsync(employeeId, templateId, values, rowVersion, userId, token), ct: ct);
        }
        catch (ConcurrencyConflictException)
        {
            return GenericErrors.ConcurrencyConflict;
        }
        catch (ReferenceConstraintException)
        {
            return GenericErrors.InvalidReference;
        }

        return await ReloadAsync(employeeId, templateId, today, ct);
    }

    public async Task<Result<ShiftTemplateDetailsDto>> AddTemplateAsync(int employeeId, AddShiftTemplateRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (currentUser.EmployeeId is not { } userId)
        {
            return AuthErrors.NotAuthenticated;
        }

        // The checks of the legacy "Enter Template Dates" popup, in its order.
        var today = Today;
        var errors = new FieldErrors();
        var start = request.StartDate?.Date;
        if (start is null)
        {
            errors.Add(StartDateField, ErrorMessages.ShiftTemplateNewStartRequired);
        }
        else if (start < today)
        {
            errors.Add(StartDateField, ErrorMessages.ShiftTemplateNewStartBeforeToday);
        }
        else if (start > ShiftTemplateRules.MaximumDate)
        {
            errors.Add(StartDateField, ErrorMessages.ShiftTemplateDateOutOfRange);
        }

        var end = request.EndDate?.Date;
        if (end is null)
        {
            errors.Add(EndDateField, ErrorMessages.ShiftTemplateNewEndRequired);
        }
        else if (start is not null && end <= start)
        {
            errors.Add(EndDateField, ErrorMessages.ShiftTemplateNewEndNotAfterStart);
        }
        else if (end > ShiftTemplateRules.MaximumDate)
        {
            errors.Add(EndDateField, ErrorMessages.ShiftTemplateDateOutOfRange);
        }

        List<string>? chosen = null;
        if (request.Recurrences is not null)
        {
            chosen = request.Recurrences
                .Select(code => code?.Trim().ToUpperInvariant() ?? string.Empty)
                .Where(code => code.Length > 0)
                .Distinct(StringComparer.Ordinal)
                .ToList();
            if (chosen.Count == 0)
            {
                errors.Add(RecurrencesField, ErrorMessages.ShiftTemplateNoRecurrenceSelected);
            }
        }

        if (errors.ToError() is { } invalid)
        {
            return invalid;
        }

        var technician = await queries.FindTechnicianAsync(employeeId, ct);
        if (technician is null)
        {
            return GenericErrors.NotFound;
        }

        var parameter = await queries.FindParameterAsync(employeeId, ct);
        if (parameter is null)
        {
            return ParameterRequired;
        }

        var active = await queries.GetActiveRecurrencesAsync(ct);
        if (chosen is not null && chosen.Any(code => !active.Any(a => ShiftTemplateRules.SameCode(a.Code, code))))
        {
            return ObjectValidator.Field(RecurrencesField, ErrorMessages.ShiftTemplateRecurrenceInvalid);
        }

        var codes = active
            .Where(a => chosen is null || chosen.Any(code => ShiftTemplateRules.SameCode(code, a.Code)))
            .Select(a => a.Code.Trim().ToUpperInvariant())
            .ToList();
        if (codes.Count == 0)
        {
            return ObjectValidator.Field(RecurrencesField, ErrorMessages.ShiftTemplateNoRecurrenceSelected);
        }

        var newStart = start!.Value;
        var newEnd = end!.Value;
        var rows = await queries.GetTemplatesAsync(employeeId, ct);

        // Legacy AddTemplate: the template valid today ends the day before the new start date.
        var ended = rows
            .Where(r => ShiftTemplateRules.EditableOf(r.StartDate, r.EndDate, today) == ShiftTemplateEditable.Limited
                && newStart <= (r.EndDate?.Date ?? DateTime.MaxValue))
            .Select(r => r with { EndDate = newStart.AddDays(-1) })
            .ToList();
        var after = rows.Select(r => ended.FirstOrDefault(e => e.TemplateId == r.TemplateId) ?? r).ToList();
        var added = codes.Select(code => FromParameter(parameter, code, newStart, newEnd)).ToList();
        if (added.Any(values => OverlapsAny(after, values, exceptTemplateId: null)))
        {
            return Overlap;
        }

        try
        {
            await unitOfWork.ExecuteInTransactionAsync(
                async token =>
                {
                    foreach (var row in ended)
                    {
                        await store.EndTemplateAsync(employeeId, row.TemplateId, row.EndDate!.Value, row.RowVersion, userId, token);
                    }

                    foreach (var values in added)
                    {
                        await store.InsertTemplateAsync(employeeId, values, userId, token);
                    }
                },
                ct: ct);
        }
        catch (ConcurrencyConflictException)
        {
            return GenericErrors.ConcurrencyConflict;
        }
        catch (ReferenceConstraintException)
        {
            return GenericErrors.InvalidReference;
        }

        return await DetailsAsync(technician, ct);
    }

    private async Task<ShiftTemplateDetailsDto> DetailsAsync(ShiftTechnicianDto technician, CancellationToken ct)
    {
        var today = Today;
        var indicator = await queries.FindArsValidIndicatorAsync(technician.EmployeeId, ct);
        var parameter = await queries.FindParameterAsync(technician.EmployeeId, ct);
        var templates = await queries.GetTemplatesAsync(technician.EmployeeId, ct);
        return new ShiftTemplateDetailsDto(
            technician,
            string.IsNullOrWhiteSpace(indicator) ? "N" : indicator.Trim().ToUpperInvariant(),
            parameter,
            templates.Select(t => WithEditable(t, today)).ToList(),
            today);
    }

    private async Task<Result<ShiftTemplateRowDto>> ReloadAsync(int employeeId, int templateId, DateTime today, CancellationToken ct)
    {
        var saved = (await queries.GetTemplatesAsync(employeeId, ct)).FirstOrDefault(t => t.TemplateId == templateId);
        return saved is null ? GenericErrors.NotFound : WithEditable(saved, today);
    }

    private async Task<bool> IsActiveRecurrenceAsync(string code, CancellationToken ct) =>
        (await queries.GetActiveRecurrencesAsync(ct)).Any(r => ShiftTemplateRules.SameCode(r.Code, code));

    private static ShiftTemplateRowDto WithEditable(ShiftTemplateRowDto row, DateTime today) =>
        row with { Editable = ShiftTemplateRules.EditableOf(row.StartDate, row.EndDate, today) };

    /// <summary>Legacy SetDefaultValToNewTemplateRow: a new row copies the times, hours and costs of the Shift Parameter.</summary>
    private static ShiftTemplateValues FromParameter(ShiftParameterDto parameter, string recurrence, DateTime start, DateTime end) => new(
        start,
        end,
        recurrence,
        ShiftTemplateRules.NormalizeTime(parameter.StartTime) ?? parameter.StartTime.Trim(),
        ShiftTemplateRules.NormalizeTime(parameter.EndTime) ?? parameter.EndTime.Trim(),
        parameter.TravelToHours,
        parameter.TravelFromHours,
        parameter.TravelMaxHours,
        parameter.SnapTimeHours,
        parameter.CostPerKm,
        parameter.CostPerHour,
        parameter.CostOvertime,
        parameter.AlternateTravelToHours,
        parameter.OvertimeHours);

    private static bool OverlapsAny(IEnumerable<ShiftTemplateRowDto> rows, ShiftTemplateValues values, int? exceptTemplateId) =>
        rows.Any(r => r.TemplateId != exceptTemplateId
            && ShiftTemplateRules.SameCode(r.Recurrence, values.Recurrence)
            && ShiftTemplateRules.Overlaps(r.StartDate, r.EndDate, values.StartDate, values.EndDate));

    /// <summary>The fields of the current template that the legacy grid disables, when the request changes them.</summary>
    private static Error? LockedChanges(ShiftTemplateRowDto existing, ShiftTemplateValues values)
    {
        var errors = new FieldErrors();
        if (values.StartDate != existing.StartDate.Date)
        {
            errors.Add(StartDateField, ErrorMessages.ShiftTemplateCurrentRowLocked);
        }

        if (!ShiftTemplateRules.SameCode(values.Recurrence, existing.Recurrence))
        {
            errors.Add(RecurrenceField, ErrorMessages.ShiftTemplateCurrentRowLocked);
        }

        if (!SameTime(values.StartTime, existing.StartTime))
        {
            errors.Add(StartTimeField, ErrorMessages.ShiftTemplateCurrentRowLocked);
        }

        if (!SameTime(values.EndTime, existing.EndTime))
        {
            errors.Add(EndTimeField, ErrorMessages.ShiftTemplateCurrentRowLocked);
        }

        return errors.ToError();
    }

    private static bool SameTime(string value, string stored) =>
        string.Equals(value, ShiftTemplateRules.NormalizeTime(stored) ?? stored.Trim(), StringComparison.Ordinal);

    /// <summary>Legacy ValidateParmRow plus the limits of its boxes; the ARS Valid Ind is Y or N.</summary>
    private static ParsedParameter ParseParameter(SaveShiftParameterRequest request, FieldErrors errors)
    {
        const decimal hours = ShiftTemplateRules.MaximumParameterHours;
        const decimal cost = ShiftTemplateRules.MaximumParameterCost;
        var travelFrom = Amount(request.TravelFromHours, nameof(request.TravelFromHours), "Travel From Hrs", hours, errors);
        var travelTo = Amount(request.TravelToHours, nameof(request.TravelToHours), "Travel To Hrs", hours, errors);
        var travelMax = Amount(request.TravelMaxHours, nameof(request.TravelMaxHours), "Travel Max Hrs", hours, errors);
        var alternateTravelTo = Amount(request.AlternateTravelToHours, nameof(request.AlternateTravelToHours), "Alt Travel To Hrs", hours, errors);
        var (startTime, endTime) = Times(request.StartTime, request.EndTime, errors);
        var snapTime = Amount(request.SnapTimeHours, nameof(request.SnapTimeHours), "Snap Time Hrs", hours, errors);
        var overtime = Amount(request.OvertimeHours, nameof(request.OvertimeHours), "OverTime Hrs", hours, errors);
        var costPerKm = Amount(request.CostPerKm, nameof(request.CostPerKm), "Cost Km", cost, errors);
        var costPerHour = Amount(request.CostPerHour, nameof(request.CostPerHour), "Cost Hrs", cost, errors);
        var costOvertime = Amount(request.CostOvertime, nameof(request.CostOvertime), "Cost OT", cost, errors);

        var indicator = request.ArsValidIndicator?.Trim().ToUpperInvariant() ?? string.Empty;
        if (indicator is not ("Y" or "N"))
        {
            errors.Add(nameof(request.ArsValidIndicator), ErrorMessages.YesNoFlagValidator);
        }

        return new ParsedParameter(
            new ShiftParameterValues(
                travelFrom, travelTo, travelMax, alternateTravelTo, startTime ?? string.Empty, endTime ?? string.Empty,
                snapTime, overtime, costPerKm, costPerHour, costOvertime),
            indicator);
    }

    /// <summary>
    /// Legacy ValidateTemplateRow without the database checks; <paramref name="newRowToday"/> is set for a new row.
    /// The values are only meaningful when no error was added.
    /// </summary>
    private static ShiftTemplateValues ParseTemplate(SaveShiftTemplateRowRequest request, FieldErrors errors, DateTime? newRowToday)
    {
        var start = request.StartDate?.Date;
        if (start is null)
        {
            errors.Add(StartDateField, ErrorMessages.ShiftTemplateStartDateInvalid);
        }
        else if (OutOfRange(start.Value))
        {
            errors.Add(StartDateField, ErrorMessages.ShiftTemplateDateOutOfRange);
        }
        else if (newRowToday is { } today && start < today)
        {
            errors.Add(StartDateField, ErrorMessages.ShiftTemplateStartDateBeforeToday);
        }

        var end = request.EndDate?.Date;
        if (end is null)
        {
            errors.Add(EndDateField, ErrorMessages.ShiftTemplateEndDateInvalid);
        }
        else if (OutOfRange(end.Value))
        {
            errors.Add(EndDateField, ErrorMessages.ShiftTemplateDateOutOfRange);
        }
        else if (start is not null && !OutOfRange(start.Value) && end < start)
        {
            errors.Add(EndDateField, ErrorMessages.ShiftTemplateEndDateBeforeStart);
        }

        var recurrence = request.Recurrence?.Trim().ToUpperInvariant() ?? string.Empty;
        if (recurrence.Length == 0)
        {
            errors.Add(RecurrenceField, ErrorMessages.ShiftTemplateRecurrenceRequired);
        }
        else if (recurrence.Length > ShiftTemplateRules.RecurrenceMaxLength)
        {
            errors.Add(RecurrenceField, ErrorMessages.ShiftTemplateRecurrenceInvalid);
        }

        const decimal maximum = ShiftTemplateRules.MaximumColumnValue;
        var (startTime, endTime) = Times(request.StartTime, request.EndTime, errors);
        var travelTo = Amount(request.TravelToHours, nameof(request.TravelToHours), "Travel To Hrs", maximum, errors);
        var travelFrom = Amount(request.TravelFromHours, nameof(request.TravelFromHours), "Travel From Hrs", maximum, errors);
        var travelMax = Amount(request.TravelMaxHours, nameof(request.TravelMaxHours), "Travel Max Hrs", maximum, errors);
        var snapTime = Amount(request.SnapTimeHours, nameof(request.SnapTimeHours), "Snap Time Hrs", maximum, errors);
        var costPerKm = Amount(request.CostPerKm, nameof(request.CostPerKm), "Cost Km", maximum, errors);
        var costPerHour = Amount(request.CostPerHour, nameof(request.CostPerHour), "Cost Hrs", maximum, errors);
        var costOvertime = Amount(request.CostOvertime, nameof(request.CostOvertime), "Cost OT", maximum, errors);
        var alternateTravelTo = Amount(request.AlternateTravelToHours, nameof(request.AlternateTravelToHours), "Alt Travel To Hrs", maximum, errors);
        var overtime = Amount(request.OvertimeHours, nameof(request.OvertimeHours), "OverTime Hrs", maximum, errors);

        return new ShiftTemplateValues(
            start ?? DateTime.MinValue, end ?? DateTime.MinValue, recurrence, startTime ?? string.Empty, endTime ?? string.Empty,
            travelTo, travelFrom, travelMax, snapTime, costPerKm, costPerHour, costOvertime, alternateTravelTo, overtime);
    }

    /// <summary>Legacy start and end time checks (the masked "##:##" boxes and DatePeriod: an equal time passes).</summary>
    private static (string? Start, string? End) Times(string? startText, string? endText, FieldErrors errors)
    {
        var start = ShiftTemplateRules.NormalizeTime(startText);
        if (start is null)
        {
            errors.Add(StartTimeField, ErrorMessages.ShiftTemplateStartTimeInvalid);
        }

        var end = ShiftTemplateRules.NormalizeTime(endText);
        if (end is null)
        {
            errors.Add(EndTimeField, ErrorMessages.ShiftTemplateEndTimeInvalid);
        }
        else if (start is not null && string.CompareOrdinal(end, start) < 0)
        {
            errors.Add(EndTimeField, ErrorMessages.ShiftTemplateEndTimeBeforeStart);
        }

        return (start, end);
    }

    /// <summary>An hours or cost value: required, 0 or more (legacy), at most the limit, rounded to the 2 decimals of the column.</summary>
    private static decimal Amount(decimal? value, string field, string caption, decimal maximum, FieldErrors errors)
    {
        if (value is not { } entered)
        {
            errors.Add(field, PhoneNumberRules.Required(caption));
            return 0m;
        }

        var rounded = Math.Round(entered, 2, MidpointRounding.AwayFromZero);
        if (rounded < 0)
        {
            errors.Add(field, string.Format(CultureInfo.CurrentCulture, ErrorMessages.ShiftTemplateValueNegative, caption));
        }
        else if (rounded > maximum)
        {
            errors.Add(
                field,
                string.Format(CultureInfo.CurrentCulture, ErrorMessages.ShiftTemplateValueTooHigh, caption, maximum.ToString("0.##", CultureInfo.InvariantCulture)));
        }

        return rounded;
    }

    private static bool OutOfRange(DateTime date) => date < ShiftTemplateRules.MinimumDate || date > ShiftTemplateRules.MaximumDate;

    private sealed record ParsedParameter(ShiftParameterValues Values, string Indicator);
}
