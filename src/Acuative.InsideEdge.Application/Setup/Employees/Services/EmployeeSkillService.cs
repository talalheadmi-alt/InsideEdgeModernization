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
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.Application.Setup.Employees.Services;

/// <summary>
/// The Skill Codes tab of the Employee form (legacy SaveSkills and usp_employee_i_u_emp_skills). A skill code is
/// required and once per employee (811); a new skill is an active skill with proficiency 1.0 by default; the proficiency
/// is one of the legacy EMP_SKILL_PROFICIENCY values (the list of the Employee Skill Assignment screen). A change can also
/// replace the skill (the legacy grid lets the skill code of a row be edited) and must match the row version read; a
/// removal too. Unlike the Employee Skill Assignment screen, the employee may be inactive. The start and end dates of
/// that screen are not shown here and are kept. Audit columns are set by the EF audit interceptor.
/// </summary>
public sealed class EmployeeSkillService(
    IUnitOfWork unitOfWork,
    IEmployeeQueries queries,
    IEmployeeSkillAssignmentService skillAssignment) : IEmployeeSkillService
{
    public const int SkillCodeMaxLength = 3;

    public async Task<Result<IReadOnlyList<EmployeeSkillDto>>> GetAsync(int employeeId, CancellationToken ct = default)
    {
        if (employeeId <= 0 || !await queries.ExistsAsync(employeeId, ct))
        {
            return GenericErrors.NotFound;
        }

        return Result<IReadOnlyList<EmployeeSkillDto>>.Success(await queries.GetSkillsAsync(employeeId, ct));
    }

    public Task<IReadOnlyList<EmployeeSkillOption>> GetSkillsAsync(CancellationToken ct = default) => skillAssignment.GetSkillsAsync(ct);

    public IReadOnlyList<SkillProficiencyOption> GetProficiencies() => skillAssignment.GetProficiencies();

    public async Task<Result<EmployeeSkillDto>> AddAsync(int employeeId, SaveEmployeeSkillRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (employeeId <= 0 || !await queries.ExistsAsync(employeeId, ct))
        {
            return GenericErrors.NotFound;
        }

        var errors = new FieldErrors();
        var code = ParseCode(request.SkillCode, errors);
        var proficiency = ParseProficiency(request.Proficiency ?? EmployeeSkillAssignment.DefaultProficiency, errors);
        if (errors.ToError() is { } invalid)
        {
            return invalid;
        }

        var repository = unitOfWork.Repository<EmployeeSkillAssignment>();
        var rows = await repository.ListAsync(r => r.EmployeeId == employeeId, ct);
        await CheckNewSkillAsync(code, rows, errors, ct);
        if (errors.ToError() is { } rejected)
        {
            return rejected;
        }

        try
        {
            await unitOfWork.ExecuteInTransactionAsync(
                async token =>
                {
                    await repository.AddAsync(new EmployeeSkillAssignment { SkillCode = code, EmployeeId = employeeId, Proficiency = proficiency }, token);
                    await unitOfWork.SaveChangesAsync(token);
                },
                ct: ct);
        }
        catch (DuplicateKeyException)
        {
            return ObjectValidator.Field(nameof(SaveEmployeeSkillRequest.SkillCode), Format(ErrorMessages.EmployeeSkillDuplicate, code));
        }
        catch (ReferenceConstraintException)
        {
            return GenericErrors.InvalidReference;
        }

        return await FindAsync(employeeId, code, ct);
    }

    public async Task<Result<EmployeeSkillDto>> UpdateAsync(int employeeId, string skillCode, SaveEmployeeSkillRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.RowVersion is not { Length: > 0 })
        {
            return GenericErrors.RowVersionRequired;
        }

        if (employeeId <= 0 || !await queries.ExistsAsync(employeeId, ct))
        {
            return GenericErrors.NotFound;
        }

        var errors = new FieldErrors();
        var code = ParseCode(request.SkillCode ?? skillCode, errors);
        decimal proficiency = 0;
        if (request.Proficiency is null)
        {
            errors.Add(nameof(SaveEmployeeSkillRequest.Proficiency), PhoneNumberRules.Required("Proficiency"));
        }
        else
        {
            proficiency = ParseProficiency(request.Proficiency.Value, errors);
        }

        if (errors.ToError() is { } invalid)
        {
            return invalid;
        }

        var repository = unitOfWork.Repository<EmployeeSkillAssignment>();
        var rows = await repository.ListAsync(r => r.EmployeeId == employeeId, ct);
        var existing = rows.FirstOrDefault(r => EmployeeRules.Same(r.SkillCode, skillCode));
        if (existing is null)
        {
            // usp_employee_i_u_emp_skills: no row with the old skill code and the timestamp read is a concurrency error.
            return GenericErrors.ConcurrencyConflict;
        }

        var replacesSkill = !EmployeeRules.Same(code, skillCode);
        if (replacesSkill)
        {
            await CheckNewSkillAsync(code, rows, errors, ct);
            if (errors.ToError() is { } rejected)
            {
                return rejected;
            }
        }

        try
        {
            await unitOfWork.ExecuteInTransactionAsync(
                async token =>
                {
                    repository.SetExpectedRowVersion(existing, request.RowVersion);
                    if (replacesSkill)
                    {
                        repository.Remove(existing);
                        await repository.AddAsync(
                            new EmployeeSkillAssignment
                            {
                                SkillCode = code,
                                EmployeeId = employeeId,
                                Proficiency = proficiency,
                                StartDate = existing.StartDate,
                                EndDate = existing.EndDate
                            },
                            token);
                    }
                    else
                    {
                        existing.Proficiency = proficiency;
                    }

                    await unitOfWork.SaveChangesAsync(token);
                },
                ct: ct);
        }
        catch (ConcurrencyConflictException)
        {
            return GenericErrors.ConcurrencyConflict;
        }
        catch (DuplicateKeyException)
        {
            return ObjectValidator.Field(nameof(SaveEmployeeSkillRequest.SkillCode), Format(ErrorMessages.EmployeeSkillDuplicate, code));
        }
        catch (ReferenceConstraintException)
        {
            return GenericErrors.InvalidReference;
        }

        return await FindAsync(employeeId, code, ct);
    }

    public async Task<Result> RemoveAsync(int employeeId, string skillCode, byte[]? rowVersion, CancellationToken ct = default)
    {
        if (rowVersion is not { Length: > 0 })
        {
            return GenericErrors.RowVersionRequired;
        }

        if (employeeId <= 0 || !await queries.ExistsAsync(employeeId, ct))
        {
            return GenericErrors.NotFound;
        }

        var repository = unitOfWork.Repository<EmployeeSkillAssignment>();
        var existing = (await repository.ListAsync(r => r.EmployeeId == employeeId, ct)).FirstOrDefault(r => EmployeeRules.Same(r.SkillCode, skillCode));
        if (existing is null)
        {
            return GenericErrors.NotFound;
        }

        try
        {
            await unitOfWork.ExecuteInTransactionAsync(
                async token =>
                {
                    repository.SetExpectedRowVersion(existing, rowVersion);
                    repository.Remove(existing);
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

        return Result.Success();
    }

    /// <summary>A skill added to the employee: an active skill code the employee does not have yet.</summary>
    private async Task CheckNewSkillAsync(string code, IReadOnlyList<EmployeeSkillAssignment> rows, FieldErrors errors, CancellationToken ct)
    {
        var skills = await skillAssignment.GetSkillsAsync(ct);
        if (!skills.Any(s => EmployeeRules.Same(s.Code, code) && EmployeeRules.Same(s.ActiveIndicator, "Y")))
        {
            errors.Add(nameof(SaveEmployeeSkillRequest.SkillCode), Format(ErrorMessages.SkillCodeInvalid, code));
        }
        else if (rows.Any(r => EmployeeRules.Same(r.SkillCode, code)))
        {
            errors.Add(nameof(SaveEmployeeSkillRequest.SkillCode), Format(ErrorMessages.EmployeeSkillDuplicate, code));
        }
    }

    private async Task<Result<EmployeeSkillDto>> FindAsync(int employeeId, string code, CancellationToken ct)
    {
        var saved = (await queries.GetSkillsAsync(employeeId, ct)).FirstOrDefault(s => EmployeeRules.Same(s.SkillCode, code));
        return saved is null ? GenericErrors.NotFound : saved;
    }

    private static string ParseCode(string? value, FieldErrors errors)
    {
        var code = string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim().ToUpperInvariant();
        if (code.Length == 0)
        {
            errors.Add(nameof(SaveEmployeeSkillRequest.SkillCode), PhoneNumberRules.Required("Skill Code"));
        }
        else if (code.Length > SkillCodeMaxLength)
        {
            errors.Add(nameof(SaveEmployeeSkillRequest.SkillCode), PhoneNumberRules.TooLong(SkillCodeMaxLength));
        }

        return code;
    }

    private decimal ParseProficiency(decimal value, FieldErrors errors)
    {
        if (skillAssignment.GetProficiencies().All(p => p.Value != value))
        {
            errors.Add(nameof(SaveEmployeeSkillRequest.Proficiency), ErrorMessages.SkillProficiencyInvalid);
        }

        return value;
    }

    private static string Format(string message, params object?[] arguments) => string.Format(CultureInfo.CurrentCulture, message, arguments);
}
