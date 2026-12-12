using Acuative.InsideEdge.Application;
using Acuative.InsideEdge.Application.Common.Exceptions;
using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Setup.Inventory.Contracts;
using Acuative.InsideEdge.Application.Setup.Inventory.Persistence;
using Acuative.InsideEdge.Application.Setup.Inventory.Services;
using Acuative.InsideEdge.Application.Setup.Inventory.Validators;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.UnitTests.Application;

/// <summary>Field validation, legacy normalisation, search modes and the save rules of the Trucks screen and its Truck Maintenance popup.</summary>
public sealed class TruckServiceTests
{
    private static readonly byte[] Version = [0, 0, 0, 0, 0, 0, 7, 209];
    private static readonly DateTimeOffset Now = new(2026, 12, 9, 15, 30, 0, TimeSpan.Zero);
    private readonly FakeTruckDb _db = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly FakeOperationPermissions _permissions = new();

    public TruckServiceTests()
    {
        DependencyInjection.ConfigureValidation();
        _db.Employees[700] = Employee(700, "SMITH", "ANN", "Y");
        _db.Employees[701] = Employee(701, "JONES", "BOB", "Y");
        _db.Employees[702] = Employee(702, "LEE", "CY", "N");
    }

    private TruckService Trucks(int? userId = 42) => new(
        _unitOfWork, _db, _db, new CreateTruckRequestValidator(), new UpdateTruckRequestValidator(), _permissions,
        new FakeCurrentUser(userId), new FixedTimeProvider(Now));

    private TruckMaintenanceService Maintenance() =>
        new(_unitOfWork, _db, _db, new SaveTruckMaintenanceRequestValidator(), new FakeCurrentUser(42), new FixedTimeProvider(Now));

    private static TruckEmployeeOption Employee(int id, string last, string first, string active) =>
        new() { EmployeeId = id, LastName = last, FirstName = first, ActiveIndicator = active, EmployeeTypeCode = "TECH" };

    private static CreateTruckRequest Valid() => new()
    {
        AssignedTruckNumber = 760,
        Vin = " 1gcwgafp2s1264527 ",
        KeyNumber = "k-12",
        Year = 2025,
        Make = "chevy",
        Model = "express 2500",
        CapNumber = 0,
        LicensePlateNumber = "xslu84",
        RegistrationNumber = "nj-(a)",
        RegistrationExpireDate = new DateTime(2027, 3, 31, 10, 15, 0),
        Mileage = 10,
        Condition = "new",
        WexCardNumber = "wex 1",
        Comments = "  front bumper scratched  ",
        AssignedEmployeeId = 700,
    };

    private void StoreTruck(int truckId = 5, int number = 645, int? employeeId = 700) =>
        _db.Trucks[truckId] = new TruckDto
        {
            TruckId = truckId,
            AssignedTruckNumber = number,
            Vin = "1GTW7AFP9P1137667",
            Mileage = 100,
            AcIndicator = "Y",
            ActiveIndicator = "Y",
            GpsEnabled = true,
            AssignedEmployeeId = employeeId,
            RowVersion = Version,
        };

    private static UpdateTruckRequest ValidUpdate(int? employeeId = 701) => new()
    {
        Vin = "1GTW7AFP9P1137667",
        Mileage = 1200,
        AcIndicator = "Y",
        ActiveIndicator = "N",
        GpsEnabled = true,
        AssignedEmployeeId = employeeId,
        RowVersion = Version,
    };

    private static string[] Errors<T>(Result<T> result, string field)
    {
        Assert.True(result.IsFailure, "Expected a validation failure.");
        Assert.Equal("validation.failed", result.Error.Code);
        return result.Error.ValidationErrors!.GetValueOrDefault(field) ?? [];
    }

    // ---- Trucks ----

    [Fact]
    public async Task Required_fields_are_reported_with_the_legacy_captions()
    {
        var result = await Trucks().CreateAsync(new CreateTruckRequest { Vin = " ", AssignedTruckNumber = 0 });

        Assert.Equal(["Assigned Truck Num is required."], Errors(result, "AssignedTruckNumber"));
        Assert.Equal(["VIN is required."], Errors(result, "Vin"));
        Assert.Equal(["Mileage is required."], Errors(result, "Mileage"));
        Assert.Equal(3, result.Error.ValidationErrors!.Count);
        Assert.Empty(_db.Saves);
    }

    [Fact]
    public async Task A_new_truck_is_saved_like_the_legacy_screen_and_assigned_to_its_employee()
    {
        var result = await Trucks().CreateAsync(Valid());

        Assert.True(result.IsSuccess, result.IsFailure ? string.Join(" ", result.Error.ValidationErrors?.SelectMany(e => e.Value) ?? []) : null);
        var save = Assert.Single(_db.Saves);
        Assert.Equal(0, save.TruckId);
        Assert.Null(save.RowVersion);
        Assert.Equal(42, save.UserId);
        var values = save.Values;
        Assert.Equal(760, values.AssignedTruckNumber);
        Assert.Equal("1GCWGAFP2S1264527", values.Vin);
        Assert.Equal("K-12", values.KeyNumber);
        Assert.Equal(("CHEVY", "EXPRESS 2500", "XSLU84", "NJ-(A)", "NEW", "WEX 1"), (values.Make, values.Model, values.LicensePlateNumber, values.RegistrationNumber, values.Condition, values.WexCardNumber));
        Assert.Null(values.CapNumber);
        Assert.Equal(new DateTime(2027, 3, 31), values.RegistrationExpireDate);
        Assert.Equal("front bumper scratched", values.Comments);
        Assert.Equal(("Y", "Y", false), (values.AcIndicator, values.ActiveIndicator, values.GpsEnabled));
        Assert.Equal((result.Value.TruckId, (int?)700, (int?)null, 42), Assert.Single(_db.Assignments));
    }

    [Fact]
    public async Task The_check_boxes_and_text_are_kept_as_entered()
    {
        var request = Valid();
        request.AcIndicator = "n";
        request.ActiveIndicator = "N";
        request.GpsEnabled = true;
        request.Year = 0;
        request.Make = "  ";

        var result = await Trucks().CreateAsync(request);

        Assert.True(result.IsSuccess);
        var values = Assert.Single(_db.Saves).Values;
        Assert.Equal(("N", "N", true), (values.AcIndicator, values.ActiveIndicator, values.GpsEnabled));
        Assert.Null(values.Year);
        Assert.Null(values.Make);
    }

    [Theory]
    [InlineData(40000, "Enter an assigned truck number from 1 to 32767.")]
    [InlineData(-3, "Enter an assigned truck number from 1 to 32767.")]
    [InlineData(645, "Truck number 645 already exists.")]
    public async Task The_assigned_truck_number_is_1_to_32767_and_not_used_yet(int number, string message)
    {
        StoreTruck(number: 645);
        var request = Valid();
        request.AssignedTruckNumber = number;

        var result = await Trucks().CreateAsync(request);

        Assert.Equal([message], Errors(result, "AssignedTruckNumber"));
        Assert.Empty(_db.Saves);
    }

    [Theory]
    [InlineData(2029, false)]
    [InlineData(2028, true)]
    [InlineData(1998, true)]
    [InlineData(-5, false)]
    public async Task The_year_is_at_most_two_years_ahead(int year, bool accepted)
    {
        var request = Valid();
        request.Year = year;

        var result = await Trucks().CreateAsync(request);

        if (accepted)
        {
            Assert.True(result.IsSuccess);
        }
        else
        {
            Assert.Equal(["Enter a year from 1 to 2028."], Errors(result, "Year"));
        }
    }

    [Fact]
    public async Task Numbers_dates_and_text_keep_the_legacy_limits()
    {
        var request = Valid();
        request.CapNumber = 40000;
        request.Mileage = 3_000_000_000;
        request.RegistrationExpireDate = new DateTime(2080, 1, 1);
        request.KeyNumber = "12345678901";
        request.Vin = "1GC<WGAFP";
        request.LicensePlateNumber = "123456789";

        var result = await Trucks().CreateAsync(request);

        Assert.Equal(["Enter a cap number from 0 to 32767."], Errors(result, "CapNumber"));
        Assert.Equal(["Enter a mileage from 0 to 2147483647."], Errors(result, "Mileage"));
        Assert.Equal(["Enter a registration expiry date from 01/01/1900 to 06/06/2079."], Errors(result, "RegistrationExpireDate"));
        Assert.Equal(["Use at most 10 characters."], Errors(result, "KeyNumber"));
        Assert.Equal(["Do not use the characters < or >."], Errors(result, "Vin"));
        Assert.Equal(["Use at most 8 characters."], Errors(result, "LicensePlateNumber"));
    }

    [Fact]
    public async Task Assigned_to_needs_an_active_employee_unless_it_is_the_stored_one()
    {
        var request = Valid();
        request.AssignedEmployeeId = 702;
        var inactive = await Trucks().CreateAsync(request);
        request.AssignedEmployeeId = 999;
        var unknown = await Trucks().CreateAsync(request);

        StoreTruck(employeeId: 702);
        var unchanged = await Trucks().UpdateAsync(5, ValidUpdate(employeeId: 702));

        Assert.Equal(["Employee 702 does not exist or is not active."], Errors(inactive, "AssignedEmployeeId"));
        Assert.Equal(["Employee 999 does not exist or is not active."], Errors(unknown, "AssignedEmployeeId"));
        Assert.True(unchanged.IsSuccess);
    }

    [Fact]
    public async Task An_update_keeps_the_truck_number_and_passes_the_previous_employee()
    {
        StoreTruck();
        var request = ValidUpdate(employeeId: 701);

        var result = await Trucks().UpdateAsync(5, request);

        Assert.True(result.IsSuccess);
        var save = Assert.Single(_db.Saves);
        Assert.Equal((5, 645), (save.TruckId, save.Values.AssignedTruckNumber));
        Assert.Equal(Version, save.RowVersion);
        Assert.Equal("N", save.Values.ActiveIndicator);
        Assert.Equal((5, (int?)701, (int?)700, 42), Assert.Single(_db.Assignments));
    }

    [Fact]
    public async Task Unassigning_the_employee_sends_no_employee()
    {
        StoreTruck();

        var result = await Trucks().UpdateAsync(5, ValidUpdate(employeeId: null));

        Assert.True(result.IsSuccess);
        Assert.Equal((5, (int?)null, (int?)700, 42), Assert.Single(_db.Assignments));
    }

    [Fact]
    public async Task An_update_needs_the_row_version_the_truck_and_no_other_change()
    {
        StoreTruck();
        var missing = ValidUpdate();
        missing.RowVersion = null;
        var stale = ValidUpdate();
        stale.RowVersion = [1, 2, 3];

        Assert.Equal("record.row_version_required", (await Trucks().UpdateAsync(5, missing)).Error.Code);
        Assert.Equal("record.concurrency_conflict", (await Trucks().UpdateAsync(5, stale)).Error.Code);
        Assert.Equal("record.not_found", (await Trucks().UpdateAsync(99, ValidUpdate())).Error.Code);
        Assert.Empty(_db.Assignments);
    }

    [Fact]
    public async Task An_update_needs_the_check_boxes()
    {
        StoreTruck();
        var request = ValidUpdate();
        request.AcIndicator = null;
        request.ActiveIndicator = "X";
        request.GpsEnabled = null;

        var result = await Trucks().UpdateAsync(5, request);

        Assert.Equal(["AC Indicator is required."], Errors(result, "AcIndicator"));
        Assert.Equal(["Use Y or N."], Errors(result, "ActiveIndicator"));
        Assert.Equal(["GPS Enabled? is required."], Errors(result, "GpsEnabled"));
    }

    [Fact]
    public async Task A_save_the_procedure_did_not_confirm_is_reported_and_not_assigned()
    {
        _db.SaveConfirmed = false;

        var result = await Trucks().CreateAsync(Valid());

        Assert.Equal("truck.not_saved", result.Error.Code);
        Assert.Equal("The truck record was not saved.", result.Error.Message);
        Assert.Empty(_db.Assignments);
    }

    [Fact]
    public async Task Saving_needs_a_signed_in_user()
    {
        var result = await Trucks(userId: null).CreateAsync(Valid());

        Assert.True(result.IsFailure);
        Assert.Empty(_db.Saves);
    }

    [Theory]
    [InlineData("employeeId", "14743", "EmployeeId")]
    [InlineData("EMPLOYEEID", " 14743 ", "EmployeeId")]
    [InlineData("truckNumber", "645", "TruckNumber")]
    [InlineData("employeeLastName", " gross ", "EmployeeLastNamePrefix")]
    [InlineData("vin", "1gcw", "VinPrefix")]
    public async Task The_search_modes_are_the_legacy_search_by(string mode, string text, string condition)
    {
        var result = await Trucks().GetPageAsync(new TruckListQuery { SearchBy = mode, Search = text });

        Assert.True(result.IsSuccess);
        var search = _db.LastSearch!;
        var conditions = new Dictionary<string, object?>
        {
            ["EmployeeId"] = search.EmployeeId,
            ["TruckNumber"] = search.TruckNumber,
            ["EmployeeLastNamePrefix"] = search.EmployeeLastNamePrefix,
            ["VinPrefix"] = search.VinPrefix,
        };
        Assert.Single(conditions, c => c.Value is not null);
        Assert.NotNull(conditions[condition]);
        Assert.Equal(text.Trim(), conditions[condition]!.ToString());
    }

    [Theory]
    [InlineData("employeeId", "12a", "Search", "Use digits only.")]
    [InlineData("employeeId", "123456", "Search", "Use digits only.")]
    [InlineData("truckNumber", "40000", "Search", "Enter an assigned truck number from 1 to 32767.")]
    [InlineData("color", "red", "SearchBy", "Search by employeeId, employeeLastName, truckNumber or vin.")]
    [InlineData(null, "red", "SearchBy", "Search by employeeId, employeeLastName, truckNumber or vin.")]
    public async Task Invalid_searches_are_rejected(string? mode, string text, string field, string message)
    {
        var result = await Trucks().GetPageAsync(new TruckListQuery { SearchBy = mode, Search = text });

        Assert.Equal([message], Errors(result, field));
        Assert.Null(_db.LastSearch);
    }

    [Fact]
    public async Task Sorting_paging_and_the_active_filter_are_validated()
    {
        var sorted = await Trucks().GetPageAsync(new TruckListQuery { SortBy = "VIN", Descending = true, PageSize = 9999, Page = 0, ActiveOnly = true, SearchBy = "color" });
        Assert.True(sorted.IsSuccess);
        Assert.Equal(new TruckSearch(1, PageRequest.MaxPageSize, "vin", true, true), _db.LastSearch);

        var unsorted = await Trucks().GetPageAsync(new TruckListQuery { Descending = true });
        Assert.Equal(new TruckSearch(1, PageRequest.DefaultPageSize, null, false, false), _db.LastSearch);
        Assert.True(unsorted.IsSuccess);

        var invalid = await Trucks().GetPageAsync(new TruckListQuery { SortBy = "color" });
        Assert.Equal("query.invalid_sort", invalid.Error.Code);
        Assert.Equal("The trucks cannot be sorted by 'color'.", invalid.Error.Message);
    }

    [Fact]
    public async Task Every_sort_field_is_accepted()
    {
        foreach (var field in TruckText.SortFields)
        {
            Assert.True((await Trucks().GetPageAsync(new TruckListQuery { SortBy = field })).IsSuccess, field);
        }
    }

    [Fact]
    public async Task The_employee_search_is_trimmed_and_limited()
    {
        await Trucks().SearchEmployeesAsync("  smi ");
        Assert.Equal(("smi", TruckService.EmployeeOptionRows), _db.LastEmployeeSearch);

        await Trucks().SearchEmployeesAsync(new string('a', 40));
        Assert.Equal(new string('a', 30), _db.LastEmployeeSearch!.Value.Prefix);

        await Trucks().SearchEmployeesAsync(" ");
        Assert.Null(_db.LastEmployeeSearch!.Value.Prefix);
    }

    [Fact]
    public async Task One_employee_and_the_history_need_existing_records()
    {
        Assert.Equal("LEE", (await Trucks().GetEmployeeAsync(702)).Value.LastName);
        Assert.Equal("record.not_found", (await Trucks().GetEmployeeAsync(999)).Error.Code);
        Assert.Equal("record.not_found", (await Trucks().GetHistoryAsync(99)).Error.Code);
        StoreTruck();
        Assert.Single((await Trucks().GetHistoryAsync(5)).Value);
        Assert.Equal("record.not_found", (await Trucks().GetAsync(99)).Error.Code);
    }

    [Fact]
    public async Task The_options_are_the_truck_maintenance_sub_form_permission()
    {
        _permissions.Operations[(LegacyMenus.Truck, LegacyMenus.TruckMaintenanceOperation)] = PermissionLevel.View;

        Assert.Equal(new TruckOptions("View"), await Trucks().GetOptionsAsync());
        Assert.Equal(new TruckOptions("None"), await Trucks(userId: null).GetOptionsAsync());
        Assert.Equal("TruckMaintain", LegacyMenus.TruckMaintenanceOperation);
    }

    // ---- Truck Maintenance ----

    private static SaveTruckMaintenanceRequest ValidRecord() => new()
    {
        MaintenanceDate = new DateTime(2026, 12, 1),
        Mileage = 0,
        ServicedBy = " pep boys ",
        PurchaseOrderNumber = "po-1",
        Comments = "  oil change  ",
        DriverEmployeeId = 700,
        ApprovedByEmployeeId = 0,
    };

    private void StoreRecord(DateTime date, int? driver = 700, int? approver = 702) =>
        _db.Maintenance.Add(new TruckMaintenanceDto
        {
            TruckId = 5,
            MaintenanceDate = date,
            MaintenanceAmount = 10m,
            DriverEmployeeId = driver,
            ApprovedByEmployeeId = approver,
            RowVersion = Version,
        });

    [Fact]
    public async Task A_maintenance_record_needs_a_date_not_later_than_today()
    {
        StoreTruck();
        var noDate = ValidRecord();
        noDate.MaintenanceDate = null;
        var tomorrow = ValidRecord();
        tomorrow.MaintenanceDate = Now.Date.AddDays(1);
        var today = ValidRecord();
        today.MaintenanceDate = Now.Date.AddHours(23);

        Assert.Equal(["Maint Date is required."], Errors(await Maintenance().CreateAsync(5, noDate), "MaintenanceDate"));
        Assert.Equal(["The maintenance date cannot be later than today."], Errors(await Maintenance().CreateAsync(5, tomorrow), "MaintenanceDate"));
        Assert.True((await Maintenance().CreateAsync(5, today)).IsSuccess);
    }

    [Fact]
    public async Task Maintenance_text_is_upper_cased_and_an_empty_amount_is_zero()
    {
        StoreTruck();

        var result = await Maintenance().CreateAsync(5, ValidRecord());

        Assert.True(result.IsSuccess);
        var values = Assert.Single(_db.MaintenanceSaves);
        Assert.Equal(new DateTime(2026, 12, 1), values.MaintenanceDate);
        Assert.Equal(("PEP BOYS", "PO-1", "oil change"), (values.ServicedBy, values.PurchaseOrderNumber, values.Comments));
        Assert.Equal(0m, values.MaintenanceAmount);
        Assert.Null(values.Mileage);
        Assert.Equal((700, (int?)null), (values.DriverEmployeeId, values.ApprovedByEmployeeId));
        Assert.Equal(new DateTime(2026, 12, 1, 15, 30, 0), result.Value.MaintenanceDate);
    }

    [Theory]
    [InlineData("1000000", "Enter a maintenance amount from 0.00 to 999999.99.")]
    [InlineData("-1", "Enter a maintenance amount from 0.00 to 999999.99.")]
    [InlineData("12.345", "Use at most 6 digits before and 2 after the decimal point.")]
    public async Task The_maintenance_amount_keeps_the_legacy_currency_cell(string amount, string message)
    {
        StoreTruck();
        var request = ValidRecord();
        request.MaintenanceAmount = decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture);

        Assert.Equal([message], Errors(await Maintenance().CreateAsync(5, request), "MaintenanceAmount"));
    }

    [Fact]
    public async Task Maintenance_mileage_and_text_keep_the_legacy_limits()
    {
        StoreTruck();
        var request = ValidRecord();
        request.Mileage = 3_000_000_000;
        request.ServicedBy = new string('A', 16);
        request.PurchaseOrderNumber = "PO<1>";
        request.Comments = new string('c', 501);

        var result = await Maintenance().CreateAsync(5, request);

        Assert.Equal(["Enter a mileage from 0 to 2147483647."], Errors(result, "Mileage"));
        Assert.Equal(["Use at most 15 characters."], Errors(result, "ServicedBy"));
        Assert.Equal(["Do not use the characters < or >."], Errors(result, "PurchaseOrderNumber"));
        Assert.Equal(["Use at most 500 characters."], Errors(result, "Comments"));
    }

    [Fact]
    public async Task Driver_and_approver_must_be_active_unless_they_are_the_stored_ones()
    {
        StoreTruck();
        var request = ValidRecord();
        request.DriverEmployeeId = 702;
        request.ApprovedByEmployeeId = 999;
        var created = await Maintenance().CreateAsync(5, request);

        var stored = new DateTime(2026, 11, 2, 9, 0, 0);
        StoreRecord(stored, driver: 700, approver: 702);
        var update = ValidRecord();
        update.ApprovedByEmployeeId = 702;
        update.RowVersion = Version;
        var updated = await Maintenance().UpdateAsync(5, stored, update);

        Assert.Equal(["Employee 702 does not exist or is not active."], Errors(created, "DriverEmployeeId"));
        Assert.Equal(["Employee 999 does not exist or is not active."], Errors(created, "ApprovedByEmployeeId"));
        Assert.True(updated.IsSuccess);
    }

    [Fact]
    public async Task A_maintenance_update_needs_its_row_version_and_gets_the_new_date()
    {
        StoreTruck();
        var stored = new DateTime(2026, 11, 2, 9, 0, 0);
        StoreRecord(stored);
        var missing = ValidRecord();
        var stale = ValidRecord();
        stale.RowVersion = [9];
        var good = ValidRecord();
        good.RowVersion = Version;

        Assert.Equal("record.row_version_required", (await Maintenance().UpdateAsync(5, stored, missing)).Error.Code);
        Assert.Equal("record.not_found", (await Maintenance().UpdateAsync(5, stored.AddDays(1), good)).Error.Code);
        Assert.Equal("record.concurrency_conflict", (await Maintenance().UpdateAsync(5, stored, stale)).Error.Code);
        var updated = await Maintenance().UpdateAsync(5, stored, good);

        Assert.True(updated.IsSuccess);
        Assert.Equal(new DateTime(2026, 12, 1, 15, 30, 0), updated.Value.MaintenanceDate);
        Assert.Equal(stored, Assert.Single(_db.MaintenanceUpdates));
    }

    [Fact]
    public async Task Deleting_a_maintenance_record_matches_its_row_version()
    {
        StoreTruck();
        var stored = new DateTime(2026, 11, 2, 9, 0, 0);
        StoreRecord(stored);

        Assert.Equal("record.row_version_required", (await Maintenance().DeleteAsync(5, stored, null)).Error.Code);
        Assert.Equal("record.concurrency_conflict", (await Maintenance().DeleteAsync(5, stored, [1, 2])).Error.Code);
        Assert.Equal("record.not_found", (await Maintenance().DeleteAsync(5, stored.AddDays(-1), Version)).Error.Code);
        Assert.True((await Maintenance().DeleteAsync(5, stored, Version)).IsSuccess);
        Assert.Empty(_db.Maintenance);
    }

    [Fact]
    public async Task The_maintenance_of_an_unknown_truck_is_not_found()
    {
        Assert.Equal("record.not_found", (await Maintenance().GetAsync(99)).Error.Code);
        Assert.Equal("record.not_found", (await Maintenance().CreateAsync(99, ValidRecord())).Error.Code);
        StoreTruck();
        StoreRecord(new DateTime(2026, 11, 2));
        Assert.Single((await Maintenance().GetAsync(5)).Value);
    }
}

/// <summary>In-memory trucks, employees, history and maintenance records, with the writes the services asked for.</summary>
internal sealed class FakeTruckDb : ITruckQueries, ITruckStore
{
    private int _nextTruckId = 800;

    public Dictionary<int, TruckDto> Trucks { get; } = new();

    public Dictionary<int, TruckEmployeeOption> Employees { get; } = new();

    public List<TruckMaintenanceDto> Maintenance { get; } = [];

    public List<(TruckValues Values, int TruckId, byte[]? RowVersion, int UserId)> Saves { get; } = [];

    public List<(int TruckId, int? To, int? From, int UserId)> Assignments { get; } = [];

    public List<TruckMaintenanceValues> MaintenanceSaves { get; } = [];

    public List<DateTime> MaintenanceUpdates { get; } = [];

    /// <summary>False: usp_Trucks_Save returns no success message.</summary>
    public bool SaveConfirmed { get; set; } = true;

    public TruckSearch? LastSearch { get; private set; }

    public (string? Prefix, int Take)? LastEmployeeSearch { get; private set; }

    public Task<PagedResult<TruckDto>> GetPageAsync(TruckSearch search, CancellationToken ct = default)
    {
        LastSearch = search;
        return Task.FromResult(new PagedResult<TruckDto>(Trucks.Values.ToList(), search.Page, search.PageSize, Trucks.Count));
    }

    public Task<TruckDto?> FindAsync(int truckId, CancellationToken ct = default) => Task.FromResult(Trucks.GetValueOrDefault(truckId));

    public Task<bool> TruckNumberExistsAsync(int truckNumber, CancellationToken ct = default) =>
        Task.FromResult(Trucks.Values.Any(t => t.AssignedTruckNumber == truckNumber));

    public Task<IReadOnlyList<TruckEmployeeOption>> SearchEmployeesAsync(string? prefix, int take, CancellationToken ct = default)
    {
        LastEmployeeSearch = (prefix, take);
        return Task.FromResult<IReadOnlyList<TruckEmployeeOption>>(Employees.Values.Where(e => e.ActiveIndicator == "Y").ToList());
    }

    public Task<TruckEmployeeOption?> FindEmployeeAsync(int employeeId, CancellationToken ct = default) =>
        Task.FromResult(Employees.GetValueOrDefault(employeeId));

    public Task<IReadOnlyList<TruckHistoryDto>> GetHistoryAsync(int truckId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<TruckHistoryDto>>([new TruckHistoryDto { TruckId = truckId, ToEmployeeId = 700, ToEmployeeName = "700 - SMITH, ANN" }]);

    public Task<IReadOnlyList<TruckMaintenanceDto>> GetMaintenanceAsync(int truckId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<TruckMaintenanceDto>>(Maintenance.Where(m => m.TruckId == truckId).ToList());

    public Task<TruckMaintenanceDto?> FindMaintenanceAsync(int truckId, DateTime maintenanceDate, CancellationToken ct = default) =>
        Task.FromResult(Maintenance.FirstOrDefault(m => m.TruckId == truckId && m.MaintenanceDate == maintenanceDate));

    public Task<int?> SaveTruckAsync(TruckValues values, int truckId, byte[]? rowVersion, int userId, CancellationToken ct = default)
    {
        Saves.Add((values, truckId, rowVersion, userId));
        if (!SaveConfirmed)
        {
            return Task.FromResult<int?>(null);
        }

        if (truckId == 0)
        {
            truckId = _nextTruckId++;
            Trucks[truckId] = new TruckDto { TruckId = truckId, RowVersion = [1] };
        }
        else if (!Trucks[truckId].RowVersion.SequenceEqual(rowVersion ?? []))
        {
            throw new ConcurrencyConflictException("stale");
        }

        var truck = Trucks[truckId];
        truck.AssignedTruckNumber = values.AssignedTruckNumber;
        truck.Vin = values.Vin;
        truck.Mileage = values.Mileage;
        truck.ActiveIndicator = values.ActiveIndicator;
        truck.RowVersion = [2];
        return Task.FromResult<int?>(truckId);
    }

    public Task AssignEmployeeAsync(int truckId, int? toEmployeeId, int? fromEmployeeId, int userId, CancellationToken ct = default)
    {
        Assignments.Add((truckId, toEmployeeId, fromEmployeeId, userId));
        Trucks[truckId].AssignedEmployeeId = toEmployeeId;
        return Task.CompletedTask;
    }

    /// <summary>Like usp_Trucks_SaveTruckMaint: the entered date with the time of the save (15:30 here).</summary>
    public Task<DateTime> InsertMaintenanceAsync(int truckId, TruckMaintenanceValues values, int userId, CancellationToken ct = default)
    {
        MaintenanceSaves.Add(values);
        var date = values.MaintenanceDate.Date.AddHours(15).AddMinutes(30);
        Maintenance.Add(new TruckMaintenanceDto
        {
            TruckId = truckId,
            MaintenanceDate = date,
            MaintenanceAmount = values.MaintenanceAmount,
            DriverEmployeeId = values.DriverEmployeeId,
            ApprovedByEmployeeId = values.ApprovedByEmployeeId,
            RowVersion = [1],
        });
        return Task.FromResult(date);
    }

    public Task<DateTime> UpdateMaintenanceAsync(
        int truckId, DateTime originalDate, TruckMaintenanceValues values, byte[] rowVersion, int userId, CancellationToken ct = default)
    {
        var row = Maintenance.First(m => m.TruckId == truckId && m.MaintenanceDate == originalDate);
        if (!row.RowVersion.SequenceEqual(rowVersion))
        {
            throw new ConcurrencyConflictException("stale");
        }

        MaintenanceUpdates.Add(originalDate);
        row.MaintenanceDate = row.MaintenanceDate.Date == values.MaintenanceDate.Date ? originalDate : values.MaintenanceDate.Date.AddHours(15).AddMinutes(30);
        row.MaintenanceAmount = values.MaintenanceAmount;
        row.RowVersion = [3];
        return Task.FromResult(row.MaintenanceDate);
    }

    public Task DeleteMaintenanceAsync(int truckId, DateTime maintenanceDate, byte[] rowVersion, CancellationToken ct = default)
    {
        var row = Maintenance.FirstOrDefault(m => m.TruckId == truckId && m.MaintenanceDate == maintenanceDate && m.RowVersion.SequenceEqual(rowVersion))
            ?? throw new ConcurrencyConflictException("stale");
        Maintenance.Remove(row);
        return Task.CompletedTask;
    }
}
