using Acuative.InsideEdge.Application.Common.Exceptions;
using Acuative.InsideEdge.Application.Setup.Catalog;
using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using Acuative.InsideEdge.Application.Setup.Employees.Persistence;
using Acuative.InsideEdge.Application.Setup.Employees.Services;
using Acuative.InsideEdge.Domain.Setup.Employees;
using Acuative.InsideEdge.SharedKernel.Paging;

namespace Acuative.InsideEdge.UnitTests.Application;

/// <summary>Legacy EmployeeSkillAssignment: one Save of add, update and delete changes (usp_EmpSkillAssign_Save).</summary>
public sealed class EmployeeSkillAssignmentServiceTests
{
    private static readonly byte[] Version = [0, 0, 0, 0, 0, 0, 7, 209];
    private static readonly byte[] NewerVersion = [0, 0, 0, 0, 0, 0, 7, 210];

    private readonly FakeSkillQueries _queries = new();
    private readonly ListRepository<EmployeeSkillAssignment> _rows = new();
    private readonly MultiUnitOfWork _unitOfWork;
    private readonly EmployeeSkillAssignmentService _service;

    public EmployeeSkillAssignmentServiceTests()
    {
        _unitOfWork = new MultiUnitOfWork(_rows);
        _service = new EmployeeSkillAssignmentService(_unitOfWork, _queries, new FakeSearch());
        // Padded char(3) codes, as EF reads them.
        _rows.Rows.Add(new EmployeeSkillAssignment { EmployeeId = 7, SkillCode = "CAB", Proficiency = 1.0m, RowVersion = Version });
        _rows.Rows.Add(new EmployeeSkillAssignment { EmployeeId = 7, SkillCode = "FB ", Proficiency = 2.0m, RowVersion = Version });
    }

    private static SaveEmployeeSkillsRequest Save(params EmployeeSkillChange[] changes) => new() { Changes = changes };

    private static EmployeeSkillChange Add(int employeeId, string skill, decimal? proficiency = null, DateTime? start = null, DateTime? end = null) =>
        new() { Mode = "A", EmployeeId = employeeId, SkillCode = skill, Proficiency = proficiency, StartDate = start, EndDate = end };

    private static EmployeeSkillChange Update(int employeeId, string skill, decimal proficiency, DateTime? start = null, DateTime? end = null, byte[]? version = null) =>
        new() { Mode = "U", EmployeeId = employeeId, SkillCode = skill, Proficiency = proficiency, StartDate = start, EndDate = end, RowVersion = version ?? Version };

    private static EmployeeSkillChange Delete(int employeeId, string skill, byte[]? version = null) =>
        new() { Mode = "D", EmployeeId = employeeId, SkillCode = skill, RowVersion = version ?? Version };

    [Fact]
    public async Task Adding_a_skill_defaults_the_proficiency_to_1_0_and_keeps_the_dates()
    {
        var result = await _service.SaveAsync(Save(Add(8, "w1 ", start: new DateTime(2026, 3, 1, 14, 0, 0), end: new DateTime(2026, 9, 1))));

        Assert.True(result.IsSuccess);
        Assert.Equal(new SaveEmployeeSkillsResult(1, 0, 0), result.Value);
        var added = _rows.Rows.Single(r => r.EmployeeId == 8);
        Assert.Equal(("W1", 1.0m, new DateTime(2026, 3, 1), new DateTime(2026, 9, 1)), (added.SkillCode, added.Proficiency, added.StartDate, added.EndDate));
        Assert.Equal((1, 1), (_unitOfWork.Saves, _unitOfWork.Transactions));
    }

    [Fact]
    public async Task Update_changes_proficiency_and_dates_and_delete_removes_the_row_with_the_version_read()
    {
        var result = await _service.SaveAsync(Save(Update(7, "CAB", 2.5m, new DateTime(2026, 1, 1)), Delete(7, "fb")));

        Assert.True(result.IsSuccess);
        Assert.Equal(new SaveEmployeeSkillsResult(0, 1, 1), result.Value);
        var updated = _rows.Rows.Single();
        Assert.Equal(("CAB", 2.5m, new DateTime(2026, 1, 1), null), (updated.SkillCode, updated.Proficiency, updated.StartDate, updated.EndDate));
        Assert.Equal("FB ", Assert.Single(_rows.Removed).SkillCode);
    }

    [Fact]
    public async Task Nothing_is_saved_without_changes_and_nothing_when_one_change_fails()
    {
        var none = await _service.SaveAsync(Save());
        Assert.Equal(["There are no changes to save."], none.Error.ValidationErrors!["Changes"]);

        var failed = await _service.SaveAsync(Save(Add(8, "W1"), Add(7, "CAB")));
        Assert.Equal(["Employee 7 already has the skill CAB."], failed.Error.ValidationErrors!["Changes"]);

        Assert.Equal(0, _unitOfWork.Saves);
        Assert.Equal(2, _rows.Rows.Count);
    }

    [Fact]
    public async Task The_proficiency_is_one_of_the_legacy_list()
    {
        var result = await _service.SaveAsync(Save(Add(8, "W1", 3.5m), Update(7, "CAB", 0.7m)));

        Assert.Equal(["Select a proficiency of 0.5, 1.0, 1.5, 2.0, 2.5 or 3.0."], result.Error.ValidationErrors!["Changes[0].Proficiency"]);
        Assert.Equal(["Select a proficiency of 0.5, 1.0, 1.5, 2.0, 2.5 or 3.0."], result.Error.ValidationErrors!["Changes[1].Proficiency"]);
        Assert.Equal(["0.5", "1.0", "1.5", "2.0", "2.5", "3.0"], _service.GetProficiencies().Select(p => p.Label));
    }

    [Fact]
    public async Task A_start_date_after_the_end_date_or_outside_smalldatetime_is_rejected()
    {
        var result = await _service.SaveAsync(Save(
            Add(8, "W1", start: new DateTime(2026, 5, 2), end: new DateTime(2026, 5, 1)),
            Add(9, "W1", start: new DateTime(1899, 12, 31), end: new DateTime(2080, 1, 1))));

        Assert.Equal(["End Date should be greater than Start Date."], result.Error.ValidationErrors!["Changes[0].EndDate"]);
        Assert.Equal(["Enter a date between 01/01/1900 and 06/06/2079."], result.Error.ValidationErrors!["Changes[1].StartDate"]);
        Assert.Equal(["Enter a date between 01/01/1900 and 06/06/2079."], result.Error.ValidationErrors!["Changes[1].EndDate"]);

        var sameDay = await _service.SaveAsync(Save(Add(8, "W1", start: new DateTime(2026, 5, 1), end: new DateTime(2026, 5, 1))));
        Assert.True(sameDay.IsSuccess);
    }

    [Fact]
    public async Task Only_active_skills_and_active_employees_can_get_a_skill()
    {
        var result = await _service.SaveAsync(Save(Add(8, "OLD"), Add(99, "W1")));

        Assert.Equal(
            ["OLD is not an active employee skill.", "Employee 99 does not exist or is not active."],
            result.Error.ValidationErrors!["Changes"]);
        Assert.Equal(0, _unitOfWork.Saves);
    }

    [Fact]
    public async Task Update_and_delete_need_the_row_version_and_a_row_that_still_exists()
    {
        var noVersion = await _service.SaveAsync(Save(new EmployeeSkillChange { Mode = "D", EmployeeId = 7, SkillCode = "CAB" }));
        Assert.Equal("record.row_version_required", noVersion.Error.Code);

        var vanished = await _service.SaveAsync(Save(Delete(7, "ZZZ")));
        Assert.Equal("record.concurrency_conflict", vanished.Error.Code);

        _unitOfWork.SaveException = new ConcurrencyConflictException("changed");
        var stale = await _service.SaveAsync(Save(Update(7, "CAB", 1.5m, version: NewerVersion)));
        Assert.Equal("record.concurrency_conflict", stale.Error.Code);
    }

    [Fact]
    public async Task The_same_assignment_cannot_be_listed_twice_and_the_mode_must_be_known()
    {
        var result = await _service.SaveAsync(Save(Add(8, "W1"), Add(8, "w1"), new EmployeeSkillChange { Mode = "X", EmployeeId = 8, SkillCode = "W1" }));

        Assert.Equal(["Use A (add), U (update) or D (delete)."], result.Error.ValidationErrors!["Changes[2].Mode"]);
        Assert.Equal(["Employee 8 and skill W1 are listed more than once."], result.Error.ValidationErrors!["Changes"]);
    }

    [Fact]
    public async Task Candidates_need_a_skill_and_the_filter_is_cleaned()
    {
        var missing = await _service.GetCandidatesAsync(new EmployeeSkillFilter(null, null, null, "TECH", " "));
        Assert.Equal(["Employee Skill is required."], missing.Error.ValidationErrors![nameof(EmployeeSkillFilter.SkillCode)]);

        var result = await _service.GetCandidatesAsync(new EmployeeSkillFilter(0, 3, 4, " tech ", " w1 "));

        Assert.True(result.IsSuccess);
        Assert.Equal(new EmployeeSkillFilter(null, 3, 4, "TECH", "W1"), _queries.LastFilter);
    }

    [Fact]
    public async Task Assignments_are_paged_within_the_limit()
    {
        await _service.GetAssignmentsAsync(new EmployeeSkillFilter(7, null, null, null, null), 0, 100000);

        Assert.Equal((1, EmployeeSkillAssignmentService.MaxPageSize), (_queries.LastPage, _queries.LastPageSize));
    }

    [Fact]
    public async Task An_unknown_employee_is_not_found()
    {
        Assert.Equal("record.not_found", (await _service.FindEmployeeAsync(5)).Error.Code);
        Assert.True((await _service.FindEmployeeAsync(7)).IsSuccess);
    }

    [Fact]
    public void The_menu_opens_the_employee_skill_assignment_screen()
    {
        Assert.Equal("employee-skill-assignment", SetupCatalog.RouteForMenu("Employee Skill Assignment"));
        Assert.Null(SetupCatalog.FindByMenuName("Employee Skill Assignment"));
    }

    private sealed class FakeSkillQueries : IEmployeeSkillQueries
    {
        public EmployeeSkillFilter? LastFilter { get; private set; }

        public int LastPage { get; private set; }

        public int LastPageSize { get; private set; }

        public Task<PagedResult<EmployeeSkillAssignmentDto>> GetAssignmentsAsync(EmployeeSkillFilter filter, int page, int pageSize, CancellationToken ct = default)
        {
            (LastFilter, LastPage, LastPageSize) = (filter, page, pageSize);
            return Task.FromResult(new PagedResult<EmployeeSkillAssignmentDto>([], page, pageSize, 0));
        }

        public Task<IReadOnlyList<SkillCandidateDto>> GetCandidatesAsync(EmployeeSkillFilter filter, CancellationToken ct = default)
        {
            LastFilter = filter;
            return Task.FromResult<IReadOnlyList<SkillCandidateDto>>([]);
        }

        public Task<IReadOnlyList<EmployeeSkillOption>> GetSkillsAsync(CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<EmployeeSkillOption>>([new("CAB", "CABLING", "Y"), new("FB", "FIBER", "Y"), new("W1", "WIRELESS", "Y"), new("OLD", "OLD SKILL", "N")]);

        public Task<IReadOnlyList<int>> GetActiveEmployeeIdsAsync(IReadOnlyCollection<int> employeeIds, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<int>>(employeeIds.Where(id => id is 7 or 8 or 9).ToList());

        public Task<EmployeeSearchResult?> FindEmployeeAsync(int employeeId, CancellationToken ct = default) =>
            Task.FromResult<EmployeeSearchResult?>(employeeId == 7 ? new EmployeeSearchResult(7, "DOE", "JOHN", "TECHNICIAN", "Y", "DALLAS") : null);
    }

    private sealed class FakeSearch : IEmployeeSearchQueries
    {
        public Task<IReadOnlyList<EmployeeSearchResult>> SearchByLastNameAsync(string lastNamePrefix, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<EmployeeSearchResult>>([]);

        public Task<IReadOnlyList<EmployeeTypeOption>> GetEmployeeTypesAsync(CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<EmployeeTypeOption>>([]);

        public Task<IReadOnlyList<RegionOption>> GetRegionsAsync(CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<RegionOption>>([]);

        public Task<IReadOnlyList<DispatchZoneOption>> GetDispatchZonesAsync(CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<DispatchZoneOption>>([]);
    }
}
