using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using Acuative.InsideEdge.Application.Setup.Employees.Services;
using Acuative.InsideEdge.Domain.Setup.Employees;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.UnitTests.Application;

/// <summary>The Skill Codes tab of the Employee form (legacy SaveSkills, usp_employee_i_u_emp_skills).</summary>
public sealed class EmployeeSkillServiceTests
{
    private readonly EmployeeFakeDb _db = new();
    private readonly ListRepository<EmployeeSkillAssignment> _skills = new();
    private readonly MultiUnitOfWork _unitOfWork;
    private readonly EmployeeSkillService _service;

    public EmployeeSkillServiceTests()
    {
        _unitOfWork = new MultiUnitOfWork(_skills);
        _db.SkillRows = _skills.Rows;
        _skills.Rows.Add(new EmployeeSkillAssignment { SkillCode = "ELE", EmployeeId = 7, Proficiency = 1.0m, StartDate = new DateTime(2025, 1, 1) });
        var assignment = new EmployeeSkillAssignmentService(_unitOfWork, new EmployeeFakeSkillCatalog(), new EmployeeFakeZones());
        _service = new EmployeeSkillService(_unitOfWork, _db, assignment);
    }

    private static string[] Errors<T>(Result<T> result, string field)
    {
        Assert.True(result.IsFailure, "Expected a validation failure.");
        return result.Error.ValidationErrors!.GetValueOrDefault(field) ?? [];
    }

    [Fact]
    public async Task A_new_skill_is_an_active_skill_with_proficiency_one_by_default()
    {
        var result = await _service.AddAsync(7, new SaveEmployeeSkillRequest { SkillCode = " net " });

        Assert.True(result.IsSuccess);
        var added = _skills.Rows.Single(r => r.SkillCode == "NET");
        Assert.Equal(7, added.EmployeeId);
        Assert.Equal(1.0m, added.Proficiency);
        Assert.Equal("NET", result.Value.SkillCode);
        Assert.Equal(1, _unitOfWork.Saves);
    }

    [Fact]
    public async Task A_skill_is_required_active_once_per_employee_with_a_legacy_proficiency()
    {
        Assert.Equal(["Skill Code is required."], Errors(await _service.AddAsync(7, new SaveEmployeeSkillRequest()), "SkillCode"));
        Assert.Equal(["OLD is not an active employee skill."], Errors(await _service.AddAsync(7, new SaveEmployeeSkillRequest { SkillCode = "OLD" }), "SkillCode"));
        Assert.Equal(["The employee already has skill ELE."], Errors(await _service.AddAsync(7, new SaveEmployeeSkillRequest { SkillCode = "ele" }), "SkillCode"));
        Assert.Equal(
            ["Select a proficiency of 0.5, 1.0, 1.5, 2.0, 2.5 or 3.0."],
            Errors(await _service.AddAsync(7, new SaveEmployeeSkillRequest { SkillCode = "NET", Proficiency = 0.7m }), "Proficiency"));
        Assert.Equal("record.not_found", (await _service.AddAsync(404, new SaveEmployeeSkillRequest { SkillCode = "NET" })).Error.Code);
        Assert.Equal(0, _unitOfWork.Saves);
    }

    [Fact]
    public async Task A_change_sets_the_proficiency_with_the_row_version_read()
    {
        var result = await _service.UpdateAsync(7, "ELE", new SaveEmployeeSkillRequest { Proficiency = 2.5m, RowVersion = EmployeeFakeDb.Version });

        Assert.True(result.IsSuccess);
        Assert.Equal(2.5m, Assert.Single(_skills.Rows).Proficiency);
        Assert.Empty(_skills.Removed);
    }

    [Fact]
    public async Task Changing_the_skill_code_replaces_the_skill_and_keeps_its_dates()
    {
        var result = await _service.UpdateAsync(7, "ELE", new SaveEmployeeSkillRequest { SkillCode = "NET", Proficiency = 3.0m, RowVersion = EmployeeFakeDb.Version });

        Assert.True(result.IsSuccess);
        Assert.Equal("ELE", Assert.Single(_skills.Removed).SkillCode);
        var replacement = Assert.Single(_skills.Rows);
        Assert.Equal("NET", replacement.SkillCode);
        Assert.Equal(3.0m, replacement.Proficiency);
        Assert.Equal(new DateTime(2025, 1, 1), replacement.StartDate);
    }

    [Fact]
    public async Task A_change_needs_the_row_version_and_the_skill_still_assigned()
    {
        Assert.Equal("record.row_version_required", (await _service.UpdateAsync(7, "ELE", new SaveEmployeeSkillRequest { Proficiency = 2.0m })).Error.Code);
        Assert.Equal(
            "record.concurrency_conflict",
            (await _service.UpdateAsync(7, "NET", new SaveEmployeeSkillRequest { Proficiency = 2.0m, RowVersion = EmployeeFakeDb.Version })).Error.Code);
        Assert.Equal(
            ["Proficiency is required."],
            Errors(await _service.UpdateAsync(7, "ELE", new SaveEmployeeSkillRequest { RowVersion = EmployeeFakeDb.Version }), "Proficiency"));

        _unitOfWork.SaveException = EmployeeFailures.Concurrency();
        Assert.Equal(
            "record.concurrency_conflict",
            (await _service.UpdateAsync(7, "ELE", new SaveEmployeeSkillRequest { Proficiency = 2.0m, RowVersion = EmployeeFakeDb.Version })).Error.Code);
    }

    [Fact]
    public async Task A_skill_cannot_be_replaced_by_one_the_employee_already_has()
    {
        _skills.Rows.Add(new EmployeeSkillAssignment { SkillCode = "NET", EmployeeId = 7, Proficiency = 1.0m });

        var result = await _service.UpdateAsync(7, "ELE", new SaveEmployeeSkillRequest { SkillCode = "NET", Proficiency = 1.0m, RowVersion = EmployeeFakeDb.Version });

        Assert.Equal(["The employee already has skill NET."], Errors(result, "SkillCode"));
    }

    [Fact]
    public async Task A_removal_needs_the_row_version_of_an_assigned_skill()
    {
        Assert.Equal("record.row_version_required", (await _service.RemoveAsync(7, "ELE", null)).Error.Code);
        Assert.Equal("record.not_found", (await _service.RemoveAsync(7, "NET", EmployeeFakeDb.Version)).Error.Code);

        var removed = await _service.RemoveAsync(7, "ELE", EmployeeFakeDb.Version);

        Assert.True(removed.IsSuccess);
        Assert.Empty(_skills.Rows);
    }

    [Fact]
    public async Task The_proficiencies_are_the_legacy_list()
    {
        Assert.Equal(new[] { 0.5m, 1.0m, 1.5m, 2.0m, 2.5m, 3.0m }, _service.GetProficiencies().Select(p => p.Value).ToArray());
        Assert.Equal(3, (await _service.GetSkillsAsync()).Count);
        Assert.Equal("record.not_found", (await _service.GetAsync(404)).Error.Code);
        Assert.Equal("ELE", Assert.Single((await _service.GetAsync(7)).Value).SkillCode);
    }
}

/// <summary>The Credit Cards tab of the Employee form (legacy SaveCredit, ValidateCreditDetails, usp_employee_i_u_emp_credit).</summary>
public sealed class EmployeeCreditCardServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 9, 15, 30, 0, TimeSpan.Zero);
    private readonly EmployeeFakeDb _db = new();
    private readonly MultiUnitOfWork _unitOfWork = new();
    private readonly EmployeeCreditCardService _service;

    public EmployeeCreditCardServiceTests()
    {
        _service = new EmployeeCreditCardService(_unitOfWork, _db, _db, new FakeCurrentUser(42), new FixedTimeProvider(Now));
    }

    private static string[] Errors<T>(Result<T> result, string field)
    {
        Assert.True(result.IsFailure, "Expected a validation failure.");
        return result.Error.ValidationErrors!.GetValueOrDefault(field) ?? [];
    }

    private void AddStoredCard() =>
        _db.Cards.Add(new EmployeeCreditCardDto
        {
            CreditCardTypeCode = "MC",
            CreditCardDescription = "MC",
            CreditCardNumber = "5500ABC",
            ExpireDate = new DateTime(2027, 1, 31),
            RowVersion = EmployeeFakeDb.Version
        });

    [Fact]
    public async Task A_new_card_has_an_active_type_a_number_and_an_expiration_date()
    {
        var empty = await _service.AddAsync(7, new CreateEmployeeCreditCardRequest());
        Assert.Equal(["Credit Card Type is required."], Errors(empty, "CreditCardTypeCode"));
        Assert.Equal(["Credit Card Number is required."], Errors(empty, "CreditCardNumber"));
        Assert.Equal(["Expiration Date is required."], Errors(empty, "ExpireDate"));

        var invalid = await _service.AddAsync(
            7, new CreateEmployeeCreditCardRequest { CreditCardTypeCode = "BP", CreditCardNumber = "1234567890123456", ExpireDate = Now.Date });
        Assert.Equal(["Select a value from the list."], Errors(invalid, "CreditCardTypeCode"));
        Assert.Equal(["Use at most 15 characters."], Errors(invalid, "CreditCardNumber"));
        Assert.Equal(["The Expiration Date must be later than today."], Errors(invalid, "ExpireDate"));
        Assert.Empty(_db.CardWrites);
    }

    [Fact]
    public async Task A_card_is_saved_upper_case_once_per_type_and_number()
    {
        var result = await _service.AddAsync(
            7, new CreateEmployeeCreditCardRequest { CreditCardTypeCode = "mc", CreditCardNumber = " 5500abc ", ExpireDate = Now.Date.AddDays(1) });

        Assert.True(result.IsSuccess);
        var write = Assert.Single(_db.CardWrites);
        Assert.Equal(new EmployeeCreditCardValues("MC", "5500ABC", Now.Date.AddDays(1)), write.Values);
        Assert.Equal("insert:42", write.Action);

        var duplicate = await _service.AddAsync(
            7, new CreateEmployeeCreditCardRequest { CreditCardTypeCode = "MC", CreditCardNumber = "5500ABC", ExpireDate = Now.Date.AddDays(10) });
        Assert.Equal(["The employee already has this credit card."], Errors(duplicate, "CreditCardNumber"));
    }

    [Fact]
    public async Task A_saved_card_changes_only_its_expiration_date_with_the_row_version_read()
    {
        AddStoredCard();
        var request = new UpdateEmployeeCreditCardRequest { CreditCardNumber = "5500abc", ExpireDate = new DateTime(2028, 5, 31), RowVersion = EmployeeFakeDb.Version };

        var result = await _service.UpdateAsync(7, "MC", request);

        Assert.True(result.IsSuccess);
        Assert.Equal(new DateTime(2028, 5, 31), result.Value.ExpireDate);
        Assert.Equal(EmployeeFakeDb.Version, Assert.Single(_db.CardWrites).RowVersion);

        Assert.Equal("record.not_found", (await _service.UpdateAsync(7, "TEX", request)).Error.Code);
        Assert.Equal(
            "record.row_version_required",
            (await _service.UpdateAsync(7, "MC", new UpdateEmployeeCreditCardRequest { CreditCardNumber = "5500ABC", ExpireDate = new DateTime(2028, 1, 1) })).Error.Code);

        _db.SaveException = EmployeeFailures.Concurrency();
        Assert.Equal("record.concurrency_conflict", (await _service.UpdateAsync(7, "MC", request)).Error.Code);
    }

    [Fact]
    public async Task A_card_is_removed_with_its_row_version()
    {
        AddStoredCard();

        Assert.Equal("record.row_version_required", (await _service.RemoveAsync(7, "MC", null)).Error.Code);
        Assert.Equal("record.not_found", (await _service.RemoveAsync(7, "TEX", EmployeeFakeDb.Version)).Error.Code);
        Assert.True((await _service.RemoveAsync(7, "mc", EmployeeFakeDb.Version)).IsSuccess);
        Assert.Empty(_db.Cards);
    }

    [Fact]
    public async Task A_removal_reports_a_card_changed_by_another_user()
    {
        AddStoredCard();
        _db.SaveException = EmployeeFailures.Concurrency();

        Assert.Equal("record.concurrency_conflict", (await _service.RemoveAsync(7, "MC", EmployeeFakeDb.Version)).Error.Code);
        Assert.Equal("record.not_found", (await _service.GetAsync(404)).Error.Code);
    }
}
