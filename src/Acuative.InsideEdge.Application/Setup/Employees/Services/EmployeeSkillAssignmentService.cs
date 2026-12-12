using System.Globalization;
using Acuative.InsideEdge.Application.Common.Exceptions;
using Acuative.InsideEdge.Application.Common.Resources;
using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using Acuative.InsideEdge.Application.Setup.Employees.Persistence;
using Acuative.InsideEdge.Application.Setup.Shared;
using Acuative.InsideEdge.Domain.Setup.Employees;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.Application.Setup.Employees.Services;

/// <summary>
/// Employee Skill Assignment (legacy Employee\EmployeeSkillAssignment.cs and usp_EmpSkillAssign_Save). One Save is a list
/// of changes applied together: "A" adds a skill to an employee, "U" changes its proficiency and dates, "D" removes it.
/// Like the procedure, an update or delete must match the row version that was read (a missing row or a newer version
/// is a concurrency conflict) and nothing is saved when one change fails. Added skills must be active, employees must be
/// active, the proficiency is one of 0.5 to 3.0 (default 1.0) and a start date cannot be after the end date. Audit
/// columns are set by the EF audit interceptor.
/// </summary>
public sealed class EmployeeSkillAssignmentService(
    IUnitOfWork unitOfWork,
    IEmployeeSkillQueries queries,
    IEmployeeSearchQueries employeeSearch) : IEmployeeSkillAssignmentService
{
    public const int MaxPageSize = 500;

    /// <summary>smalldatetime range of start_dt and end_dt.</summary>
    public static readonly DateTime MinimumDate = new(1900, 1, 1);

    public static readonly DateTime MaximumDate = new(2079, 6, 6);

    private static readonly IReadOnlyList<SkillProficiencyOption> Proficiencies =
        Enumerable.Range(1, 6)
            .Select(step => step / 2m)
            .Select(value => new SkillProficiencyOption(value, value.ToString("0.0", CultureInfo.InvariantCulture)))
            .ToList();

    public async Task<IReadOnlyList<EmployeeSearchResult>> SearchByLastNameAsync(string? lastName, CancellationToken ct = default) =>
        string.IsNullOrWhiteSpace(lastName) ? [] : await employeeSearch.SearchByLastNameAsync(lastName.Trim(), ct);

    public Task<PagedResult<EmployeeSkillAssignmentDto>> GetAssignmentsAsync(EmployeeSkillFilter filter, int page, int pageSize, CancellationToken ct = default) =>
        queries.GetAssignmentsAsync(Clean(filter), Math.Max(1, page), Math.Clamp(pageSize, 1, MaxPageSize), ct);

    public async Task<Result<IReadOnlyList<SkillCandidateDto>>> GetCandidatesAsync(EmployeeSkillFilter filter, CancellationToken ct = default)
    {
        var cleaned = Clean(filter);
        if (cleaned.SkillCode is null)
        {
            return ObjectValidator.Field(nameof(EmployeeSkillFilter.SkillCode), PhoneNumberRules.Required("Employee Skill"));
        }

        return Result<IReadOnlyList<SkillCandidateDto>>.Success(await queries.GetCandidatesAsync(cleaned, ct));
    }

    public async Task<Result<EmployeeSearchResult>> FindEmployeeAsync(int employeeId, CancellationToken ct = default)
    {
        var employee = employeeId > 0 ? await queries.FindEmployeeAsync(employeeId, ct) : null;
        return employee is null ? GenericErrors.NotFound : employee;
    }

    public Task<IReadOnlyList<EmployeeSkillOption>> GetSkillsAsync(CancellationToken ct = default) => queries.GetSkillsAsync(ct);

    public IReadOnlyList<SkillProficiencyOption> GetProficiencies() => Proficiencies;

    public Task<IReadOnlyList<EmployeeTypeOption>> GetEmployeeTypesAsync(CancellationToken ct = default) => employeeSearch.GetEmployeeTypesAsync(ct);

    public Task<IReadOnlyList<RegionOption>> GetRegionsAsync(CancellationToken ct = default) => employeeSearch.GetRegionsAsync(ct);

    public Task<IReadOnlyList<DispatchZoneOption>> GetDispatchZonesAsync(CancellationToken ct = default) => employeeSearch.GetDispatchZonesAsync(ct);

    public async Task<Result<SaveEmployeeSkillsResult>> SaveAsync(SaveEmployeeSkillsRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var changes = request.Changes ?? [];
        if (changes.Count == 0)
        {
            return ObjectValidator.Field(nameof(SaveEmployeeSkillsRequest.Changes), ErrorMessages.SkillChangesRequired);
        }

        var errors = new FieldErrors();
        var parsed = new List<ParsedChange>();
        for (var i = 0; i < changes.Count; i++)
        {
            parsed.Add(Parse(changes[i], $"{nameof(SaveEmployeeSkillsRequest.Changes)}[{i}].", errors));
        }

        foreach (var duplicate in parsed.GroupBy(p => (p.EmployeeId, p.SkillCode)).Where(g => g.Count() > 1))
        {
            errors.Add(
                nameof(SaveEmployeeSkillsRequest.Changes),
                string.Format(CultureInfo.CurrentCulture, ErrorMessages.SkillChangeDuplicate, duplicate.Key.EmployeeId, duplicate.Key.SkillCode));
        }

        if (errors.ToError() is { } invalid)
        {
            return invalid;
        }

        if (parsed.Any(p => p.Mode != SkillChangeMode.Add && p.RowVersion is not { Length: > 0 }))
        {
            return GenericErrors.RowVersionRequired;
        }

        var additions = parsed.Where(p => p.Mode == SkillChangeMode.Add).ToList();
        if (additions.Count > 0 && await CheckAdditionsAsync(additions, errors, ct) is { } rejected)
        {
            return rejected;
        }

        var repository = unitOfWork.Repository<EmployeeSkillAssignment>();
        var employeeIds = parsed.Select(p => p.EmployeeId).Distinct().ToList();
        var rows = (await repository.ListAsync(r => employeeIds.Contains(r.EmployeeId), ct)).ToList();

        // Nothing is changed before every change is known to apply (the procedure saves all or nothing).
        foreach (var change in parsed)
        {
            var existing = rows.Any(r => r.EmployeeId == change.EmployeeId && Same(r.SkillCode, change.SkillCode));
            if (change.Mode == SkillChangeMode.Add && existing)
            {
                errors.Add(
                    nameof(SaveEmployeeSkillsRequest.Changes),
                    string.Format(CultureInfo.CurrentCulture, ErrorMessages.SkillAlreadyAssigned, change.EmployeeId, change.SkillCode));
            }
            else if (change.Mode != SkillChangeMode.Add && !existing)
            {
                // usp_EmpSkillAssign_Save counts the rows that still match the timestamp: a vanished row is a concurrency error.
                return GenericErrors.ConcurrencyConflict;
            }
        }

        if (errors.ToError() is { } alreadyAssigned)
        {
            return alreadyAssigned;
        }

        var result = new Counter();
        try
        {
            await unitOfWork.ExecuteInTransactionAsync(
                async token =>
                {
                    await ApplyAsync(parsed, rows, repository, result, token);
                    await unitOfWork.SaveChangesAsync(token);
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

        return new SaveEmployeeSkillsResult(result.Added, result.Updated, result.Deleted);
    }

    private static bool Same(string? left, string? right) => string.Equals(left?.Trim(), right?.Trim(), StringComparison.OrdinalIgnoreCase);

    private static EmployeeSkillFilter Clean(EmployeeSkillFilter filter) => new(
        filter.EmployeeId is > 0 ? filter.EmployeeId : null,
        filter.DispatchZone,
        filter.Region,
        string.IsNullOrWhiteSpace(filter.EmployeeTypeCode) ? null : filter.EmployeeTypeCode.Trim().ToUpperInvariant(),
        string.IsNullOrWhiteSpace(filter.SkillCode) ? null : filter.SkillCode.Trim().ToUpperInvariant());

    private static ParsedChange Parse(EmployeeSkillChange change, string prefix, FieldErrors errors)
    {
        var mode = change.Mode?.Trim().ToUpperInvariant() ?? string.Empty;
        if (mode is not (SkillChangeMode.Add or SkillChangeMode.Update or SkillChangeMode.Delete))
        {
            errors.Add(prefix + nameof(EmployeeSkillChange.Mode), ErrorMessages.SkillChangeModeInvalid);
        }

        if (change.EmployeeId <= 0)
        {
            errors.Add(prefix + nameof(EmployeeSkillChange.EmployeeId), PhoneNumberRules.Required("Emp Id"));
        }

        var skill = change.SkillCode?.Trim().ToUpperInvariant() ?? string.Empty;
        if (skill.Length == 0)
        {
            errors.Add(prefix + nameof(EmployeeSkillChange.SkillCode), PhoneNumberRules.Required("Employee Skill"));
        }
        else if (skill.Length > 3)
        {
            errors.Add(prefix + nameof(EmployeeSkillChange.SkillCode), PhoneNumberRules.TooLong(3));
        }

        decimal? proficiency = null;
        DateTime? start = null;
        DateTime? end = null;
        if (mode != SkillChangeMode.Delete)
        {
            proficiency = change.Proficiency ?? (mode == SkillChangeMode.Add ? EmployeeSkillAssignment.DefaultProficiency : null);
            if (proficiency is null)
            {
                errors.Add(prefix + nameof(EmployeeSkillChange.Proficiency), PhoneNumberRules.Required("Emp Skill Proficiency"));
            }
            else if (Proficiencies.All(p => p.Value != proficiency))
            {
                errors.Add(prefix + nameof(EmployeeSkillChange.Proficiency), ErrorMessages.SkillProficiencyInvalid);
            }

            start = change.StartDate?.Date;
            end = change.EndDate?.Date;
            CheckDate(start, prefix + nameof(EmployeeSkillChange.StartDate), errors);
            CheckDate(end, prefix + nameof(EmployeeSkillChange.EndDate), errors);
            if (start is not null && end is not null && start > end)
            {
                errors.Add(prefix + nameof(EmployeeSkillChange.EndDate), ErrorMessages.SkillEndDateBeforeStart);
            }
        }

        return new ParsedChange(mode, change.EmployeeId, skill, proficiency, start, end, change.RowVersion);
    }

    private static void CheckDate(DateTime? date, string field, FieldErrors errors)
    {
        if (date is not null && (date < MinimumDate || date > MaximumDate))
        {
            errors.Add(field, ErrorMessages.SkillDateOutOfRange);
        }
    }

    /// <summary>The database checks of the added skills: an active skill and an active employee. Null when they pass.</summary>
    private async Task<Error?> CheckAdditionsAsync(IReadOnlyList<ParsedChange> additions, FieldErrors errors, CancellationToken ct)
    {
        var skills = await queries.GetSkillsAsync(ct);
        foreach (var code in additions.Select(a => a.SkillCode).Distinct(StringComparer.Ordinal))
        {
            if (!skills.Any(s => Same(s.Code, code) && Same(s.ActiveIndicator, "Y")))
            {
                errors.Add(nameof(SaveEmployeeSkillsRequest.Changes), string.Format(CultureInfo.CurrentCulture, ErrorMessages.SkillCodeInvalid, code));
            }
        }

        var ids = additions.Select(a => a.EmployeeId).Distinct().ToList();
        var active = await queries.GetActiveEmployeeIdsAsync(ids, ct);
        foreach (var id in ids.Where(id => !active.Contains(id)))
        {
            errors.Add(nameof(SaveEmployeeSkillsRequest.Changes), string.Format(CultureInfo.CurrentCulture, ErrorMessages.SkillEmployeeInactive, id));
        }

        return errors.ToError();
    }

    /// <summary>Applies the (already checked) changes to the loaded rows.</summary>
    private static async Task ApplyAsync(
        IReadOnlyList<ParsedChange> changes,
        List<EmployeeSkillAssignment> rows,
        IGenericRepository<EmployeeSkillAssignment> repository,
        Counter result,
        CancellationToken ct)
    {
        foreach (var change in changes)
        {
            var existing = rows.FirstOrDefault(r => r.EmployeeId == change.EmployeeId && Same(r.SkillCode, change.SkillCode));
            if (change.Mode == SkillChangeMode.Add)
            {
                var added = new EmployeeSkillAssignment
                {
                    SkillCode = change.SkillCode,
                    EmployeeId = change.EmployeeId,
                    Proficiency = change.Proficiency ?? EmployeeSkillAssignment.DefaultProficiency,
                    StartDate = change.StartDate,
                    EndDate = change.EndDate
                };
                await repository.AddAsync(added, ct);
                rows.Add(added);
                result.Added++;
                continue;
            }

            var row = existing!;
            repository.SetExpectedRowVersion(row, change.RowVersion!);
            if (change.Mode == SkillChangeMode.Delete)
            {
                repository.Remove(row);
                rows.Remove(row);
                result.Deleted++;
            }
            else
            {
                row.Proficiency = change.Proficiency ?? row.Proficiency;
                row.StartDate = change.StartDate;
                row.EndDate = change.EndDate;
                result.Updated++;
            }
        }
    }

    private sealed record ParsedChange(
        string Mode, int EmployeeId, string SkillCode, decimal? Proficiency, DateTime? StartDate, DateTime? EndDate, byte[]? RowVersion);

    private sealed class Counter
    {
        public int Added { get; set; }

        public int Updated { get; set; }

        public int Deleted { get; set; }
    }
}
