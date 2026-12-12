using System.Globalization;
using Acuative.InsideEdge.Application.Common.Exceptions;
using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using Acuative.InsideEdge.Application.Setup.Employees.Persistence;
using Acuative.InsideEdge.Application.Setup.Geography.Contracts;
using Acuative.InsideEdge.Application.Setup.Geography.Persistence;
using Acuative.InsideEdge.Application.Setup.Geography.Services;
using Acuative.InsideEdge.Application.Setup.Inventory.Contracts;
using Acuative.InsideEdge.Application.Setup.Inventory.Persistence;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.UnitTests.Application;

/// <summary>The legacy rules of Technician Area Assignment (TechnicianAreaAssign.cs, UnassingnedZipcode.cs, usp_TechnicianArea_*).</summary>
public sealed class ZipCodeAssignmentServiceTests
{
    private readonly FakeZipQueries _queries = new();
    private readonly FakeZipStore _store = new();
    private readonly FakeOperationPermissions _permissions = new();
    private readonly FakeLastNameSearch _search = new();
    private readonly MultiUnitOfWork _unitOfWork = new();
    private int? _user = 1;

    private ZipCodeAssignmentService Service() =>
        new(_unitOfWork, _queries, _store, new FakeStates(), _search, _permissions, new FakeCurrentUser(_user));

    private static ZipCodeFilter Filter(
        string option,
        string country = "US",
        string[]? states = null,
        string[]? areaCodes = null,
        string[]? counties = null,
        string[]? cities = null,
        string? from = null,
        string? thru = null) =>
        new()
        {
            Country = country,
            Option = option,
            States = states,
            AreaCodes = areaCodes,
            Counties = counties,
            Cities = cities,
            ZipFrom = from,
            ZipThru = thru
        };

    private Task<Result<PagedResult<ZipCodeCandidateDto>>> SearchAsync(ZipCodeFilter filter) =>
        Service().SearchAsync(new SearchZipCodesRequest { Filter = filter });

    private static void AssertField<T>(Result<T> result, string field, string message)
    {
        Assert.False(result.IsSuccess);
        Assert.Equal("validation.failed", result.Error.Code);
        Assert.NotNull(result.Error.ValidationErrors);
        Assert.Contains(message, result.Error.ValidationErrors![field]);
    }

    // ---- Filter (legacy ValidateSelection) ----

    [Fact]
    public async Task The_country_is_usa_or_canada()
    {
        var result = await SearchAsync(Filter("state", "MX", states: ["TX"]));

        AssertField(result, "Country", "Country must be USA (US) or Canada (CA).");
        Assert.Null(_queries.LastCriteria);
    }

    [Fact]
    public async Task By_county_is_a_usa_option_only()
    {
        var result = await SearchAsync(Filter("county", "CA", states: ["ON"], counties: ["YORK"]));

        Assert.False(result.IsSuccess);
        Assert.Contains("By Province", Assert.Single(result.Error.ValidationErrors!["Option"]));
    }

    [Fact]
    public async Task By_state_needs_a_state_and_by_province_a_province()
    {
        AssertField(await SearchAsync(Filter("state", states: [])), "States", "Please select State.");
        AssertField(await SearchAsync(Filter("state", "CA", states: [" "])), "States", "Please select Province.");
    }

    [Fact]
    public async Task The_other_options_take_one_state_and_at_least_one_value()
    {
        AssertField(await SearchAsync(Filter("areaCode", states: ["TX", "OK"], areaCodes: ["214"])), "States", "Select one State for this Assignment Option.");
        AssertField(await SearchAsync(Filter("areaCode", states: ["TX"])), "AreaCodes", "Please select Area Code.");
        AssertField(await SearchAsync(Filter("county", states: ["TX"])), "Counties", "Please select County.");
        AssertField(await SearchAsync(Filter("city", states: ["TX"])), "Cities", "Please select City.");
        AssertField(await SearchAsync(Filter("city", "CA", states: ["ON"])), "Cities", "Please select Municipality.");
    }

    [Fact]
    public async Task A_zip_code_block_needs_from_and_thru_in_the_zip_mask()
    {
        var empty = await SearchAsync(Filter("zipCodeBlock", from: " ", thru: "75099"));
        AssertField(empty, "ZipFrom", "Zipcode From is required.");

        var wrong = await SearchAsync(Filter("zipCodeBlock", from: "75001", thru: "7509"));
        AssertField(wrong, "ZipThru", "Zipcode Thru must match the zip code format 00000-9999.");

        var canada = await SearchAsync(Filter("zipCodeBlock", "CA", from: "M5V 3L", thru: "M5V 3L9"));
        AssertField(canada, "ZipFrom", "Zipcode From must match the zip code format L0L 0L0.");
    }

    [Fact]
    public async Task From_after_thru_is_an_error_for_usa_only()
    {
        AssertField(await SearchAsync(Filter("zipCodeBlock", from: "75099", thru: "75001")), "ZipFrom", "Zipcode From cannot be greater than Zipcode Thru.");

        var canada = await SearchAsync(Filter("zipCodeBlock", "CA", from: "M5V3L9", thru: "A0A1A0"));
        Assert.True(canada.IsSuccess);
        Assert.Equal(("M5V3L9", "A0A1A0"), (_queries.LastCriteria!.ZipFrom, _queries.LastCriteria.ZipThru));
    }

    [Fact]
    public async Task The_zip_codes_of_a_block_lose_their_separators()
    {
        Assert.True((await SearchAsync(Filter("zipCodeBlock", from: "75001-1234", thru: "75099-"))).IsSuccess);
        Assert.Equal(("75001", "75099"), (_queries.LastCriteria!.ZipFrom, _queries.LastCriteria.ZipThru));

        Assert.True((await SearchAsync(Filter("zipCodeBlock", "ca", from: "m5v 3l9", thru: "m5v-3l9"))).IsSuccess);
        Assert.Equal(("CA", "M5V3L9", "M5V3L9"), (_queries.LastCriteria!.Country, _queries.LastCriteria.ZipFrom, _queries.LastCriteria.ZipThru));
    }

    [Fact]
    public async Task The_search_passes_clean_criteria_a_known_sort_and_a_bounded_page()
    {
        var result = await Service().SearchAsync(new SearchZipCodesRequest
        {
            Filter = Filter("state", " us ", states: ["tx", "TX", " ok "]),
            Sort = "DROP TABLE",
            Page = 0,
            PageSize = 100_000
        });

        Assert.True(result.IsSuccess);
        var criteria = _queries.LastCriteria!;
        Assert.Equal(("US", ZipAssignmentOption.State), (criteria.Country, criteria.Option));
        Assert.Equal(["TX", "OK"], criteria.States);
        Assert.Equal((ZipCodeSort.Zip, false, 1, PageRequest.MaxPageSize), _queries.LastPage);

        await Service().SearchAsync(new SearchZipCodesRequest { Filter = Filter("city", states: ["TX"], cities: [" Dallas "]), Sort = "EmployeeName", Descending = true });
        Assert.Equal(["Dallas"], _queries.LastCriteria!.Cities);
        Assert.Equal((ZipCodeSort.EmployeeName, true, 1, 50), _queries.LastPage);
    }

    [Fact]
    public async Task Long_value_lists_are_rejected()
    {
        var cities = Enumerable.Range(0, ZipCodeAssignmentService.MaxValues + 1).Select(i => "CITY " + i.ToString(CultureInfo.InvariantCulture)).ToArray();

        AssertField(await SearchAsync(Filter("city", states: ["TX"], cities: cities)), "Cities", "Select at most 1000 values of City.");
    }

    // ---- Lists ----

    [Fact]
    public async Task The_states_of_the_country_are_in_code_order()
    {
        var states = await Service().GetStatesAsync("us");

        Assert.Equal(["OK", "TX"], states.Value.Select(s => s.StateCode));
        AssertField(await Service().GetStatesAsync("FR"), "Country", "Country must be USA (US) or Canada (CA).");
    }

    [Fact]
    public async Task The_value_lists_need_a_state()
    {
        AssertField(await Service().GetAreaCodesAsync("CA", " "), "State", "Province is required.");
        AssertField(await Service().GetCountiesAsync(null), "State", "State is required.");
        Assert.Equal(["DALLAS"], (await Service().GetCitiesAsync("US", "tx")).Value);
        Assert.Equal(("US", "TX"), _queries.LastList);
    }

    // ---- Technicians (legacy Employee combo) ----

    [Fact]
    public async Task Digits_search_the_start_of_the_employee_id_of_active_technicians()
    {
        var found = await Service().SearchTechniciansAsync(" 1 ");

        Assert.Equal([11], found.Select(t => t.EmployeeId));
        Assert.Equal(("1", (IReadOnlyCollection<int>?)null), _queries.TechnicianCalls.Single());

        await Service().SearchTechniciansAsync("12345678901");
        Assert.Equal("123456789", _queries.TechnicianCalls[^1].Prefix);
    }

    [Fact]
    public async Task A_last_name_uses_the_employee_search_and_keeps_the_technicians()
    {
        _search.Results.AddRange([Employee(7, "DOE"), Employee(8, "DOE"), Employee(7, "DOE")]);

        var found = await Service().SearchTechniciansAsync("do");

        Assert.Equal("do", _search.LastPrefix);
        Assert.Equal([7], found.Select(t => t.EmployeeId));
        Assert.Equal([7, 8], _queries.TechnicianCalls.Single().Ids!);
    }

    [Fact]
    public async Task A_last_name_without_employees_reads_no_technicians_and_an_empty_search_lists_the_first_ones()
    {
        Assert.Empty(await Service().SearchTechniciansAsync("zz"));
        Assert.Empty(_queries.TechnicianCalls);

        Assert.Equal(3, (await Service().SearchTechniciansAsync(null)).Count);
        var call = Assert.Single(_queries.TechnicianCalls);
        Assert.Null(call.Prefix);
        Assert.Null(call.Ids);
    }

    [Fact]
    public async Task An_employee_that_is_not_an_active_technician_is_not_found()
    {
        var result = await Service().FindTechnicianAsync(5);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.NotFound, result.Error.Type);
        Assert.Equal("Employee 5 is not an active technician. Please enter a valid Employee Id.", result.Error.Message);
        Assert.Equal(9, (await Service().FindTechnicianAsync(9)).Value.EmployeeId);
    }

    [Fact]
    public async Task The_assigned_zip_codes_need_a_country()
    {
        AssertField(await Service().GetAssignedAsync(7, null, null, false, 1, 50), "Country", "Country must be USA (US) or Canada (CA).");

        Assert.True((await Service().GetAssignedAsync(7, "ca", "county", true, -3, 0)).IsSuccess);
        Assert.Equal((7, "CA", ZipCodeSort.County, true, 1, 1), _queries.LastAssigned);
    }

    // ---- Assign Zipcodes (usp_TechnicianArea_i_u_zipcode) ----

    [Fact]
    public async Task Assigning_needs_a_signed_in_user()
    {
        _user = null;

        var result = await Service().AssignAsync(7, new AssignZipCodesRequest { Filter = Filter("state", states: ["TX"]), SelectAll = true });

        Assert.Equal(AuthErrors.NotAuthenticated, result.Error);
    }

    [Fact]
    public async Task Assigning_needs_ticked_rows_or_select_all()
    {
        var none = await Service().AssignAsync(7, new AssignZipCodesRequest { Filter = new ZipCodeFilter { Country = "US" }, ZipCodes = [] });
        AssertField(none, "ZipCodes", "Select the zip codes to assign: tick Reassign(Y/N) or use Select All.");

        var many = Enumerable.Range(0, ZipCodeAssignmentService.MaxSelection + 1)
            .Select(i => new ZipCodeSelection { Zip = (10000 + i).ToString(CultureInfo.InvariantCulture), State = "TX", Fips = "48113" })
            .ToList();
        var tooMany = await Service().AssignAsync(7, new AssignZipCodesRequest { Filter = new ZipCodeFilter { Country = "US" }, ZipCodes = many });
        AssertField(tooMany, "ZipCodes", "Select at most 5000 zip codes, or use Select All to assign every zip code of the search.");
        Assert.Empty(_store.Calls);
    }

    [Fact]
    public async Task A_ticked_row_must_be_a_zip_code_of_the_country()
    {
        var usWithoutFips = await Service().AssignAsync(7, new AssignZipCodesRequest
        {
            Filter = new ZipCodeFilter { Country = "US" },
            ZipCodes = [new ZipCodeSelection { Zip = "75001", State = "TX" }]
        });
        AssertField(usWithoutFips, "ZipCodes", "Zip code 75001 (TX) is not a zip code of USA.");

        var canadaWithFips = await Service().AssignAsync(7, new AssignZipCodesRequest
        {
            Filter = new ZipCodeFilter { Country = "CA" },
            ZipCodes = [new ZipCodeSelection { Zip = "M5V3L9", State = "ON", Fips = "48113" }]
        });
        AssertField(canadaWithFips, "ZipCodes", "Zip code M5V3L9 (ON) is not a zip code of Canada.");
        Assert.Empty(_store.Calls);
    }

    [Fact]
    public async Task Only_an_active_technician_gets_zip_codes()
    {
        var result = await Service().AssignAsync(5, new AssignZipCodesRequest
        {
            Filter = new ZipCodeFilter { Country = "US" },
            ZipCodes = [new ZipCodeSelection { Zip = "75001", State = "TX", Fips = "48113" }]
        });

        AssertField(result, "employeeId", "Employee 5 is not an active technician. Please enter a valid Employee Id.");
        Assert.Empty(_store.Calls);
    }

    [Fact]
    public async Task The_ticked_rows_are_saved_once_each_in_one_transaction()
    {
        var result = await Service().AssignAsync(7, new AssignZipCodesRequest
        {
            Filter = new ZipCodeFilter { Country = "us" },
            ZipCodes =
            [
                new ZipCodeSelection { Zip = " 75001 ", State = "tx", Fips = "48113", EmployeeId = 9 },
                new ZipCodeSelection { Zip = "75001", State = "TX", Fips = "48113", EmployeeId = 9 },
                new ZipCodeSelection { Zip = "75002", State = "TX", Fips = "48085", EmployeeId = 0 }
            ]
        });

        Assert.True(result.IsSuccess);
        Assert.Equal(new ZipAssignmentSaveResult(2, 1, 0), result.Value);
        Assert.Equal(["assign US 7 by 1"], _store.Calls);
        Assert.Equal([new ZipCodeRow("75001", "TX", "48113", 9), new ZipCodeRow("75002", "TX", "48085", null)], _store.Rows!);
        Assert.Equal(1, _unitOfWork.Transactions);
    }

    [Fact]
    public async Task Select_all_assigns_every_zip_code_of_the_checked_filter()
    {
        var invalid = await Service().AssignAsync(7, new AssignZipCodesRequest { Filter = Filter("state", states: []), SelectAll = true });
        AssertField(invalid, "States", "Please select State.");
        Assert.Empty(_store.Calls);

        var result = await Service().AssignAsync(7, new AssignZipCodesRequest { Filter = Filter("county", states: ["TX"], counties: ["DALLAS"]), SelectAll = true });

        Assert.True(result.IsSuccess);
        Assert.Equal(["assign all US 7 by 1"], _store.Calls);
        Assert.Equal((ZipAssignmentOption.County, "TX", "DALLAS"), (_store.Criteria!.Option, _store.Criteria.States.Single(), _store.Criteria.Counties.Single()));
    }

    [Fact]
    public async Task A_changed_or_unknown_row_rejects_the_whole_save()
    {
        var request = new AssignZipCodesRequest
        {
            Filter = new ZipCodeFilter { Country = "CA" },
            ZipCodes = [new ZipCodeSelection { Zip = "M5V3L9", State = "ON" }]
        };

        _store.Outcome = new ZipWriteOutcome(ZipWriteStatus.Changed, 0, 0);
        var changed = await Service().AssignAsync(7, request);
        Assert.Equal("record.concurrency_conflict", changed.Error.Code);
        Assert.Equal(ErrorType.Conflict, changed.Error.Type);

        _store.Outcome = new ZipWriteOutcome(ZipWriteStatus.UnknownZipCode, 0, 0, "M5V3L9", "QC");
        AssertField(await Service().AssignAsync(7, request), "ZipCodes", "Zip code M5V3L9 (QC) is not a zip code of Canada.");

        _store.Failure = new DuplicateKeyException("PK_emp_zip", new InvalidOperationException());
        Assert.Equal("record.concurrency_conflict", (await Service().AssignAsync(7, request)).Error.Code);
    }

    // ---- Reassign Zipcodes (usp_TechnicianArea_u_ReAssignzipcode) ----

    [Fact]
    public async Task Reassigning_needs_another_active_technician_and_the_row_version_read()
    {
        AssertField(await Service().ReassignAsync(7, new ReassignZipCodesRequest { RowVersion = [1] }), "NewEmployeeId", "Reassign To is required.");
        AssertField(
            await Service().ReassignAsync(7, new ReassignZipCodesRequest { NewEmployeeId = 7, RowVersion = [1] }),
            "NewEmployeeId",
            "Choose a technician other than employee 7 to reassign the zip codes to.");
        Assert.Equal("record.row_version_required", (await Service().ReassignAsync(7, new ReassignZipCodesRequest { NewEmployeeId = 9 })).Error.Code);
        AssertField(
            await Service().ReassignAsync(7, new ReassignZipCodesRequest { NewEmployeeId = 5, RowVersion = [1] }),
            "NewEmployeeId",
            "Employee 5 is not an active technician. Please enter a valid Employee Id.");
        Assert.Empty(_store.Calls);
    }

    [Fact]
    public async Task Reassigning_moves_every_zip_code_or_reports_why_not()
    {
        var request = new ReassignZipCodesRequest { NewEmployeeId = 9, RowVersion = [0, 0, 0, 0, 0, 0, 7, 209] };

        _store.Outcome = new ZipWriteOutcome(ZipWriteStatus.Done, 0, 12);
        var moved = await Service().ReassignAsync(7, request);
        Assert.Equal(new ZipAssignmentSaveResult(0, 12, 0), moved.Value);
        Assert.Equal(["reassign 7 to 9 by 1"], _store.Calls);
        Assert.Equal(1, _unitOfWork.Transactions);

        _store.Outcome = new ZipWriteOutcome(ZipWriteStatus.NothingAssigned, 0, 0);
        AssertField(await Service().ReassignAsync(7, request), string.Empty, "Employee 7 has no assigned zip codes to reassign.");

        _store.Outcome = new ZipWriteOutcome(ZipWriteStatus.Changed, 0, 0);
        Assert.Equal("record.concurrency_conflict", (await Service().ReassignAsync(7, request)).Error.Code);
    }

    // ---- Erase (usp_TechnicianArea_u_Erasezipcode) ----

    [Fact]
    public async Task Erasing_the_entire_assignment_erases_the_zip_codes_of_the_country()
    {
        var result = await Service().EraseAsync(7, new EraseZipCodesRequest { EntireAssignment = true, Filter = new ZipCodeFilter { Country = "ca" } });

        Assert.Equal(new ZipAssignmentSaveResult(0, 0, 3), result.Value);
        Assert.Equal(["erase CA 7 all"], _store.Calls);
    }

    [Fact]
    public async Task Erasing_a_portion_needs_a_valid_selection()
    {
        AssertField(await Service().EraseAsync(7, new EraseZipCodesRequest { Filter = Filter("areaCode", states: ["TX"]) }), "AreaCodes", "Please select Area Code.");
        Assert.Empty(_store.Calls);

        var result = await Service().EraseAsync(7, new EraseZipCodesRequest { Filter = Filter("zipCodeBlock", from: "75001", thru: "75099") });

        Assert.True(result.IsSuccess);
        Assert.Equal(["erase US 7 zipCodeBlock"], _store.Calls);
    }

    [Fact]
    public async Task Nothing_to_erase_is_the_legacy_message()
    {
        _store.Erased = 0;

        var result = await Service().EraseAsync(7, new EraseZipCodesRequest { Filter = Filter("state", states: ["TX"]) });

        AssertField(result, string.Empty, "There are no assigned zip codes to erase for this selection.");
    }

    // ---- Unassigned Zip popup ----

    [Fact]
    public async Task The_unassigned_filter_uses_the_legacy_columns_and_operators()
    {
        AssertField(await Service().GetUnassignedAsync("CA", "zone", "eq", "1", 1, 50), "Column", "Choose a Column of the list.");
        AssertField(await Service().GetUnassignedAsync("US", "zip", "like", "7", 1, 50), "Operator", "Choose an Operator of the list.");
        AssertField(await Service().GetUnassignedAsync("US", "state", "eq", " ", 1, 50), "Value", "Value is required.");
        AssertField(await Service().GetUnassignedAsync("US", "zone", "gt", "1a", 1, 50), "Value", "Zone must be a whole number.");
        AssertField(await Service().GetUnassignedAsync("US", "state", "eq", new string('X', 26), 1, 50), "Value", "Use at most 25 characters.");
    }

    [Fact]
    public async Task All_column_shows_every_unassigned_zip_code_and_values_are_normalized()
    {
        Assert.True((await Service().GetUnassignedAsync("us", "all", null, null, 2, 25)).IsSuccess);
        Assert.Equal(new UnassignedZipCriteria("US", null, null, null), _queries.LastUnassigned);

        Assert.True((await Service().GetUnassignedAsync("CA", "ZIP", "GE", " m5v 3l9 ", 1, 25)).IsSuccess);
        Assert.Equal(new UnassignedZipCriteria("CA", UnassignedZipColumn.Zip, UnassignedZipOperator.GreaterOrEqual, "M5V3L9"), _queries.LastUnassigned);
    }

    [Fact]
    public async Task Each_unassigned_zip_code_needs_an_active_technician()
    {
        var noTechnician = await Service().AssignUnassignedAsync(new AssignUnassignedZipCodesRequest
        {
            Country = "US",
            ZipCodes = [new UnassignedZipCodeAssignment { Zip = "75001", State = "TX", Fips = "48113" }]
        });
        AssertField(noTechnician, "ZipCodes", "Select a technician in the Assign column of the zip codes to save.");

        var inactive = await Service().AssignUnassignedAsync(new AssignUnassignedZipCodesRequest
        {
            Country = "US",
            ZipCodes = [new UnassignedZipCodeAssignment { Zip = "75001", State = "TX", Fips = "48113", EmployeeId = 5 }]
        });
        AssertField(inactive, "ZipCodes", "Employee 5 is not an active technician. Please enter a valid Employee Id.");
        Assert.Empty(_store.Calls);
    }

    [Fact]
    public async Task The_unassigned_zip_codes_are_added_to_the_technician_of_each_row()
    {
        var result = await Service().AssignUnassignedAsync(new AssignUnassignedZipCodesRequest
        {
            Country = "US",
            ZipCodes =
            [
                new UnassignedZipCodeAssignment { Zip = "75001", State = "TX", Fips = "48113", EmployeeId = 7 },
                new UnassignedZipCodeAssignment { Zip = "75002", State = "TX", Fips = "48085", EmployeeId = 9 }
            ]
        });

        Assert.True(result.IsSuccess);
        Assert.Equal(["add unassigned US by 1"], _store.Calls);
        Assert.Equal([new ZipCodeRow("75001", "TX", "48113", 7), new ZipCodeRow("75002", "TX", "48085", 9)], _store.Rows!);

        _store.Outcome = new ZipWriteOutcome(ZipWriteStatus.Changed, 0, 0);
        var changed = await Service().AssignUnassignedAsync(new AssignUnassignedZipCodesRequest
        {
            Country = "US",
            ZipCodes = [new UnassignedZipCodeAssignment { Zip = "75001", State = "TX", Fips = "48113", EmployeeId = 7 }]
        });
        Assert.Equal("record.concurrency_conflict", changed.Error.Code);
    }

    [Fact]
    public async Task The_popup_level_is_the_btnUnasszip_operation_of_the_menu()
    {
        _permissions.Operations[(LegacyMenus.ZipCodeAssignment, LegacyMenus.UnassignedZipCodeOperation)] = PermissionLevel.View;

        Assert.Equal("View", (await Service().GetOptionsAsync()).UnassignedZipCodePermission);
        Assert.Equal([1], _permissions.EmployeesAsked);

        _user = null;
        Assert.Equal("None", (await Service().GetOptionsAsync()).UnassignedZipCodePermission);
    }

    private static EmployeeSearchResult Employee(int id, string lastName) => new(id, lastName, "JOHN", "TECHNICIAN", "Y", null);

    private sealed class FakeZipQueries : IZipCodeAssignmentQueries
    {
        public HashSet<int> Technicians { get; } = [7, 9, 11];

        public List<(string? Prefix, IReadOnlyCollection<int>? Ids)> TechnicianCalls { get; } = [];

        public ZipCodeCriteria? LastCriteria { get; private set; }

        public (string Sort, bool Descending, int Page, int PageSize)? LastPage { get; private set; }

        public (int EmployeeId, string Country, string Sort, bool Descending, int Page, int PageSize)? LastAssigned { get; private set; }

        public UnassignedZipCriteria? LastUnassigned { get; private set; }

        public (string Country, string State)? LastList { get; private set; }

        public Task<IReadOnlyList<TechnicianOption>> GetTechniciansAsync(string? idPrefix, IReadOnlyCollection<int>? employeeIds, CancellationToken ct = default)
        {
            TechnicianCalls.Add((idPrefix, employeeIds));
            var ids = employeeIds ?? (IReadOnlyCollection<int>)Technicians;
            var matches = ids
                .Where(Technicians.Contains)
                .Where(id => idPrefix is null || id.ToString(CultureInfo.InvariantCulture).StartsWith(idPrefix, StringComparison.Ordinal))
                .Distinct()
                .Select(id => new TechnicianOption(id, $"TECH, {id}", "TX", 2))
                .ToList();
            return Task.FromResult<IReadOnlyList<TechnicianOption>>(matches);
        }

        public Task<IReadOnlyList<string>> GetAreaCodesAsync(string country, string state, CancellationToken ct = default) => List(country, state, "214");

        public Task<IReadOnlyList<string>> GetCountiesAsync(string state, CancellationToken ct = default) => List("US", state, "DALLAS");

        public Task<IReadOnlyList<string>> GetCitiesAsync(string country, string state, CancellationToken ct = default) => List(country, state, "DALLAS");

        public Task<PagedResult<AssignedZipCodeDto>> GetAssignedAsync(int employeeId, string country, string sort, bool descending, int page, int pageSize, CancellationToken ct = default)
        {
            LastAssigned = (employeeId, country, sort, descending, page, pageSize);
            return Task.FromResult(new PagedResult<AssignedZipCodeDto>([], page, pageSize, 0));
        }

        public Task<PagedResult<ZipCodeCandidateDto>> GetCandidatesAsync(ZipCodeCriteria criteria, string sort, bool descending, int page, int pageSize, CancellationToken ct = default)
        {
            LastCriteria = criteria;
            LastPage = (sort, descending, page, pageSize);
            return Task.FromResult(new PagedResult<ZipCodeCandidateDto>([], page, pageSize, 0));
        }

        public Task<PagedResult<UnassignedZipCodeDto>> GetUnassignedAsync(UnassignedZipCriteria criteria, int page, int pageSize, CancellationToken ct = default)
        {
            LastUnassigned = criteria;
            return Task.FromResult(new PagedResult<UnassignedZipCodeDto>([], page, pageSize, 0));
        }

        private Task<IReadOnlyList<string>> List(string country, string state, string value)
        {
            LastList = (country, state);
            return Task.FromResult<IReadOnlyList<string>>([value]);
        }
    }

    private sealed class FakeZipStore : IZipCodeAssignmentStore
    {
        public ZipWriteOutcome Outcome { get; set; } = new(ZipWriteStatus.Done, 2, 1);

        public int Erased { get; set; } = 3;

        public Exception? Failure { get; set; }

        public List<string> Calls { get; } = [];

        public IReadOnlyList<ZipCodeRow>? Rows { get; private set; }

        public ZipCodeCriteria? Criteria { get; private set; }

        public Task<ZipWriteOutcome> AssignAsync(string country, int employeeId, IReadOnlyList<ZipCodeRow> rows, int userId, CancellationToken ct = default)
        {
            Rows = rows;
            return Done($"assign {country} {employeeId} by {userId}");
        }

        public Task<ZipWriteOutcome> AssignMatchingAsync(ZipCodeCriteria criteria, int employeeId, int userId, CancellationToken ct = default)
        {
            Criteria = criteria;
            return Done($"assign all {criteria.Country} {employeeId} by {userId}");
        }

        public Task<ZipWriteOutcome> ReassignAsync(int employeeId, int newEmployeeId, byte[] rowVersion, int userId, CancellationToken ct = default) =>
            Done($"reassign {employeeId} to {newEmployeeId} by {userId}");

        public Task<int> EraseAsync(int employeeId, string country, ZipCodeCriteria? criteria, CancellationToken ct = default)
        {
            Calls.Add($"erase {country} {employeeId} {criteria?.Option ?? "all"}");
            return Task.FromResult(Erased);
        }

        public Task<ZipWriteOutcome> AddUnassignedAsync(string country, IReadOnlyList<ZipCodeRow> rows, int userId, CancellationToken ct = default)
        {
            Rows = rows;
            return Done($"add unassigned {country} by {userId}");
        }

        private Task<ZipWriteOutcome> Done(string call)
        {
            Calls.Add(call);
            return Failure is null ? Task.FromResult(Outcome) : Task.FromException<ZipWriteOutcome>(Failure);
        }
    }

    private sealed class FakeLastNameSearch : IEmployeeSearchQueries
    {
        public List<EmployeeSearchResult> Results { get; } = [];

        public string? LastPrefix { get; private set; }

        public Task<IReadOnlyList<EmployeeSearchResult>> SearchByLastNameAsync(string lastNamePrefix, CancellationToken ct = default)
        {
            LastPrefix = lastNamePrefix;
            return Task.FromResult<IReadOnlyList<EmployeeSearchResult>>(Results);
        }

        public Task<IReadOnlyList<EmployeeTypeOption>> GetEmployeeTypesAsync(CancellationToken ct = default) => throw new NotSupportedException();

        public Task<IReadOnlyList<RegionOption>> GetRegionsAsync(CancellationToken ct = default) => throw new NotSupportedException();

        public Task<IReadOnlyList<DispatchZoneOption>> GetDispatchZonesAsync(CancellationToken ct = default) => throw new NotSupportedException();
    }

    /// <summary>The states of WarehouseQueries (only GetStatesAsync is read by the screen).</summary>
    private sealed class FakeStates : IWarehouseQueries
    {
        public Task<IReadOnlyList<WarehouseStateOption>> GetStatesAsync(string? country, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<WarehouseStateOption>>([new("TX", "TEXAS", "US"), new("OK", "OKLAHOMA", "US")]);

        public Task<bool> IsActiveCountryAsync(string country, CancellationToken ct = default) => throw new NotSupportedException();

        public Task<EmployeeFacts?> FindEmployeeAsync(int empId, CancellationToken ct = default) => throw new NotSupportedException();

        public Task<int?> FindOtherNonDepotWarehouseAsync(int empId, int? excludeWhseId, CancellationToken ct = default) => throw new NotSupportedException();

        public Task<int> CountTestRoomsAsync(int parentWhseId, int? excludeWhseId, CancellationToken ct = default) => throw new NotSupportedException();

        public Task<WarehouseFacts?> FindWarehouseAsync(int whseId, CancellationToken ct = default) => throw new NotSupportedException();

        public Task<bool> BinExistsAsync(string rack, byte upright, string shelf, CancellationToken ct = default) => throw new NotSupportedException();

        public Task<IReadOnlyList<SubWarehouseDto>> GetSubWarehousesAsync(int parentWhseId, CancellationToken ct = default) => throw new NotSupportedException();

        public Task<IReadOnlyList<ParentWarehouseOption>> GetParentWarehousesAsync(CancellationToken ct = default) => throw new NotSupportedException();

        public Task<IReadOnlyList<WarehouseEmployeeOption>> GetEmployeesAsync(CancellationToken ct = default) => throw new NotSupportedException();

        public Task<IReadOnlyList<WarehouseCountryOption>> GetCountriesAsync(CancellationToken ct = default) => throw new NotSupportedException();

        public Task<IReadOnlyList<string>> GetBinRacksAsync(CancellationToken ct = default) => throw new NotSupportedException();

        public Task<IReadOnlyList<byte>> GetBinUprightsAsync(CancellationToken ct = default) => throw new NotSupportedException();

        public Task<IReadOnlyList<string>> GetBinShelvesAsync(CancellationToken ct = default) => throw new NotSupportedException();

        public Task<IReadOnlyList<BinLocationOption>> GetBinLocationsAsync(string? rack, byte? upright, CancellationToken ct = default) => throw new NotSupportedException();
    }
}
