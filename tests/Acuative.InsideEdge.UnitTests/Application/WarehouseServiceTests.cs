using Acuative.InsideEdge.Application;
using Acuative.InsideEdge.Application.Setup.Catalog;
using Acuative.InsideEdge.Application.Setup.Inventory.Contracts;
using Acuative.InsideEdge.Application.Setup.Inventory.Persistence;
using Acuative.InsideEdge.Application.Setup.Inventory.Services;
using Acuative.InsideEdge.Application.Setup.Inventory.Validators;
using Acuative.InsideEdge.Domain.Setup.Geography;
using Acuative.InsideEdge.Domain.Setup.Inventory;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.UnitTests.Application;

/// <summary>Field validation, legacy normalisation and the numbered save rules of the Warehouse screen.</summary>
public sealed class WarehouseServiceTests
{
    private const int Parent = 10;
    private const int Tech = 501;
    private const int Clerk = 502;
    private static readonly byte[] Version = [0, 0, 0, 0, 0, 0, 7, 209];

    private readonly FakeWarehouseQueries _queries = new();
    private readonly StubRepository<Warehouse> _repository = new();
    private readonly StubUnitOfWork<Warehouse> _unitOfWork;
    private readonly WarehouseService _service;

    public WarehouseServiceTests()
    {
        DependencyInjection.ConfigureValidation();
        _unitOfWork = new StubUnitOfWork<Warehouse>(_repository);
        _service = new WarehouseService(
            _unitOfWork, new StubReadRepository<Warehouse>(), new CreateWarehouseRequestValidator(), new UpdateWarehouseRequestValidator(), _queries);

        _queries.Warehouses[Parent] = new WarehouseFacts(Parent, "Y", null, null);
        _queries.Employees[Tech] = new EmployeeFacts(Tech, ["TECH"]);
        _queries.Employees[Clerk] = new EmployeeFacts(Clerk, ["ADMN"]);
    }

    private static CreateWarehouseRequest Valid() => new()
    {
        WhseLocation = "loc 1",
        WhseDesc = "main warehouse",
        WhseZip = "12345",
        WhsePhoneNum = "5551234567",
        WhseCountry = "USA"
    };

    private static UpdateWarehouseRequest ValidUpdate() => new()
    {
        WhseLocation = "LOC 1",
        WhseDesc = "MAIN",
        WhseZip = "12345",
        WhsePhoneNum = "5551234567",
        WhseCountry = "USA",
        RowVersion = Version
    };

    private static Warehouse Stored(int whseId, int? parent = null, string testroom = "N", string depot = "N", int? empId = null) => new()
    {
        WhseId = whseId,
        WhseLocation = "LOC",
        WhseDesc = "STORED",
        WhsePhoneNum = "5551234567",
        WhseCountry = "USA",
        ParentWhseId = parent,
        TestroomInd = testroom,
        DepotInd = depot,
        EmpId = empId
    };

    private static string[] Errors(Result<WarehouseDto> result, string field)
    {
        Assert.True(result.IsFailure, "Expected a validation failure.");
        Assert.Equal("validation.failed", result.Error.Code);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
        Assert.NotNull(result.Error.ValidationErrors);
        return result.Error.ValidationErrors.GetValueOrDefault(field) ?? [];
    }

    // ---------- Rule 1-3: field validation ----------

    [Fact]
    public async Task Rule_1_2_required_fields_are_reported_with_their_labels()
    {
        var result = await _service.CreateAsync(new CreateWarehouseRequest { WhseDesc = "  " });

        Assert.Equal(["Warehouse Description is required."], Errors(result, "WhseDesc"));
        Assert.Equal(["Location is required."], Errors(result, "WhseLocation"));
        Assert.Equal(["Phone Number is required."], Errors(result, "WhsePhoneNum"));
        Assert.Equal(["ZIP Code is required."], Errors(result, "WhseZip"));
        Assert.Equal(["Country is required."], Errors(result, "WhseCountry"));
        Assert.Equal(5, result.Error.ValidationErrors!.Count);
        Assert.Equal(0, _unitOfWork.Saves);
    }

    [Theory]
    [InlineData("WhseDesc", 66)]
    [InlineData("WhseLocation", 31)]
    [InlineData("WhseAddr1", 101)]
    [InlineData("WhseAddr2", 101)]
    [InlineData("WhseCity", 36)]
    [InlineData("WhseState", 4)]
    [InlineData("WhseZip", 10)]
    [InlineData("WhsePhoneNum", 21)]
    [InlineData("WhseCountry", 4)]
    [InlineData("Comments", 501)]
    public async Task Rule_1_2_text_longer_than_the_column_is_rejected(string field, int length)
    {
        var request = Valid();
        typeof(CreateWarehouseRequest).GetProperty(field)!.SetValue(request, new string('A', length));

        var result = await _service.CreateAsync(request);

        Assert.Equal([$"Use at most {length - 1} characters."], Errors(result, field));
    }

    [Theory]
    [InlineData("WhseDesc", "MAIN <B>")]
    [InlineData("WhseLocation", "A>B")]
    public async Task Rule_1_description_and_location_cannot_contain_angle_brackets(string field, string value)
    {
        var request = Valid();
        typeof(CreateWarehouseRequest).GetProperty(field)!.SetValue(request, value);

        var result = await _service.CreateAsync(request);

        Assert.Equal(["Do not use the characters < or >."], Errors(result, field));
    }

    [Theory]
    [InlineData("ActiveInd")]
    [InlineData("TestroomInd")]
    [InlineData("DepotInd")]
    public async Task Rule_3_flags_accept_only_Y_or_N(string field)
    {
        var request = Valid();
        typeof(CreateWarehouseRequest).GetProperty(field)!.SetValue(request, "X");

        var result = await _service.CreateAsync(request);

        Assert.Equal(["Use Y or N."], Errors(result, field));
    }

    [Fact]
    public async Task Rule_2_the_country_must_exist_and_be_active()
    {
        var request = Valid();
        request.WhseCountry = "XYZ";

        var result = await _service.CreateAsync(request);

        Assert.Equal(["The country does not exist or is not active."], Errors(result, "WhseCountry"));
    }

    // ---------- Normalisation ----------

    [Fact]
    public async Task A_valid_create_is_normalised_like_the_legacy_save()
    {
        var request = Valid();
        request.WhseAddr1 = " 1 main st ";
        request.WhseAddr2 = "   ";
        request.WhseCity = "dallas";
        request.WhseState = "tx";
        request.Comments = "";
        request.EmpId = 0;
        request.ParentWhseId = 0;

        var result = await _service.CreateAsync(request);

        Assert.True(result.IsSuccess, result.IsFailure ? result.Error.Message : null);
        var saved = Assert.Single(_repository.Added);
        Assert.Equal("MAIN WAREHOUSE", saved.WhseDesc);
        Assert.Equal("LOC 1", saved.WhseLocation);
        Assert.Equal("1 MAIN ST", saved.WhseAddr1);
        Assert.Null(saved.WhseAddr2);
        Assert.Equal("DALLAS", saved.WhseCity);
        Assert.Equal("TX", saved.WhseState);
        Assert.Null(saved.Comments);
        Assert.Null(saved.EmpId);
        Assert.Null(saved.ParentWhseId);
        Assert.Equal("Y", saved.ActiveInd);
        Assert.Equal("N", saved.TestroomInd);
        Assert.Equal("N", saved.DepotInd);
        Assert.Equal(1, _unitOfWork.Saves);
    }

    // ---------- Rule 4 ----------

    [Fact]
    public async Task Rule_4_a_warehouse_cannot_be_both_a_depot_and_a_test_room()
    {
        var request = Valid();
        request.DepotInd = "Y";
        request.TestroomInd = "Y";
        request.EmpId = Tech;

        var result = await _service.CreateAsync(request);

        Assert.Equal(["A warehouse cannot be both a depot and a test room."], Errors(result, "TestroomInd"));
    }

    // ---------- Rule 5 ----------

    [Fact]
    public async Task Rule_5_a_depot_needs_an_employee()
    {
        var request = Valid();
        request.DepotInd = "Y";

        var result = await _service.CreateAsync(request);

        Assert.Equal(["A depot needs an employee."], Errors(result, "EmpId"));
    }

    [Fact]
    public async Task Rule_5_the_depot_employee_must_be_a_technician()
    {
        var request = Valid();
        request.DepotInd = "Y";
        request.EmpId = Clerk;

        var result = await _service.CreateAsync(request);

        Assert.Equal(["The employee of a depot must be a technician (employee type TECH)."], Errors(result, "EmpId"));
    }

    [Fact]
    public async Task Rule_5_a_depot_cannot_have_a_parent()
    {
        var request = Valid();
        request.DepotInd = "Y";
        request.EmpId = Tech;
        request.ParentWhseId = Parent;

        var result = await _service.CreateAsync(request);

        Assert.Equal(["A depot cannot have a parent warehouse."], Errors(result, "ParentWhseId"));
    }

    [Fact]
    public async Task Rule_5_a_depot_with_a_technician_and_no_parent_is_saved()
    {
        var request = Valid();
        request.DepotInd = "Y";
        request.EmpId = Tech;
        _queries.NonDepotAssignments[Tech] = 77; // ignored for depots

        var result = await _service.CreateAsync(request);

        Assert.True(result.IsSuccess);
        Assert.Equal(Tech, Assert.Single(_repository.Added).EmpId);
    }

    // ---------- Rule 6 ----------

    [Fact]
    public async Task Rule_6_an_employee_already_on_another_non_depot_warehouse_is_rejected_with_its_id()
    {
        _queries.NonDepotAssignments[Clerk] = 77;
        var request = Valid();
        request.EmpId = Clerk;

        var result = await _service.CreateAsync(request);

        Assert.Equal([$"Employee {Clerk} is already assigned to warehouse 77."], Errors(result, "EmpId"));
    }

    [Fact]
    public async Task Rule_6_the_warehouse_being_edited_does_not_count_as_another_assignment()
    {
        _queries.NonDepotAssignments[Clerk] = 77;
        _repository.Existing = Stored(77, empId: Clerk);
        var request = ValidUpdate();
        request.EmpId = Clerk;

        var result = await _service.UpdateAsync([77], request);

        Assert.True(result.IsSuccess, result.IsFailure ? result.Error.Message : null);
    }

    // ---------- Rule 7 ----------

    [Fact]
    public async Task Rule_7_only_one_test_room_per_parent()
    {
        _queries.TestRooms[Parent] = [20];
        var request = Valid();
        request.TestroomInd = "Y";
        request.ParentWhseId = Parent;

        var result = await _service.CreateAsync(request);

        Assert.Equal(["The parent warehouse already has a test room."], Errors(result, "TestroomInd"));
    }

    [Fact]
    public async Task Rule_7_the_test_room_being_edited_is_excluded_from_the_count()
    {
        _queries.TestRooms[Parent] = [20];
        _repository.Existing = Stored(20, parent: Parent, testroom: "Y");
        var request = ValidUpdate();
        request.TestroomInd = "Y";
        request.ParentWhseId = Parent;

        var result = await _service.UpdateAsync([20], request);

        Assert.True(result.IsSuccess, result.IsFailure ? result.Error.Message : null);
    }

    [Fact]
    public async Task Rule_7_a_test_room_needs_a_parent()
    {
        var request = Valid();
        request.TestroomInd = "Y";

        var result = await _service.CreateAsync(request);

        Assert.Equal(["A test room needs a parent warehouse."], Errors(result, "TestroomInd"));
    }

    [Fact]
    public async Task Rule_7_an_update_that_leaves_out_the_flag_keeps_the_stored_test_room_rule()
    {
        _queries.TestRooms[Parent] = [20, 21];
        _repository.Existing = Stored(21, parent: Parent, testroom: "Y");
        var request = ValidUpdate();
        request.ParentWhseId = Parent;

        var result = await _service.UpdateAsync([21], request);

        Assert.Equal(["The parent warehouse already has a test room."], Errors(result, "TestroomInd"));
    }

    // ---------- Rule 8 ----------

    [Fact]
    public async Task Rule_8_a_warehouse_cannot_be_its_own_parent()
    {
        _repository.Existing = Stored(Parent);
        var request = ValidUpdate();
        request.ParentWhseId = Parent;

        var result = await _service.UpdateAsync([Parent], request);

        Assert.Equal(["A warehouse cannot be its own parent."], Errors(result, "ParentWhseId"));
    }

    [Fact]
    public async Task Rule_8_the_parent_must_exist()
    {
        var request = Valid();
        request.ParentWhseId = 404;

        var result = await _service.CreateAsync(request);

        Assert.Equal(["The parent warehouse does not exist."], Errors(result, "ParentWhseId"));
    }

    [Theory]
    [InlineData("N", null, null)]
    [InlineData("Y", 900, null)]
    [InlineData("Y", null, 3)]
    public async Task Rule_8_the_parent_must_be_an_active_top_level_warehouse_without_employee(string active, int? empId, int? parentOfParent)
    {
        _queries.Warehouses[30] = new WarehouseFacts(30, active, empId, parentOfParent);
        var request = Valid();
        request.ParentWhseId = 30;

        var result = await _service.CreateAsync(request);

        Assert.Equal(["The parent warehouse must be active and cannot have an employee or a parent warehouse."], Errors(result, "ParentWhseId"));
    }

    [Fact]
    public async Task Rule_8_a_valid_parent_is_accepted()
    {
        var request = Valid();
        request.ParentWhseId = Parent;

        var result = await _service.CreateAsync(request);

        Assert.True(result.IsSuccess);
        Assert.Equal(Parent, Assert.Single(_repository.Added).ParentWhseId);
    }

    // ---------- Rule 9 ----------

    [Fact]
    public async Task Rule_9_the_employee_must_exist()
    {
        var request = Valid();
        request.EmpId = 12345;

        var result = await _service.CreateAsync(request);

        Assert.Equal(["The employee does not exist."], Errors(result, "EmpId"));
    }

    // ---------- Rule 10 ----------

    [Fact]
    public async Task Rule_10_an_update_needs_the_row_version()
    {
        var request = ValidUpdate();
        request.RowVersion = null;

        var result = await _service.UpdateAsync([1], request);

        Assert.Equal(["Row Version is required."], Errors(result, "RowVersion"));
    }

    [Fact]
    public async Task Rule_10_an_update_with_an_empty_row_version_is_rejected()
    {
        var request = ValidUpdate();
        request.RowVersion = [];

        var result = await _service.UpdateAsync([1], request);

        Assert.Equal("record.row_version_required", result.Error.Code);
    }

    // ---------- Sub-warehouses and catalog ----------

    [Fact]
    public async Task Sub_warehouses_of_an_unknown_warehouse_are_not_found()
    {
        var missing = await _service.GetSubWarehousesAsync(404);
        var found = await _service.GetSubWarehousesAsync(Parent);

        Assert.Equal("record.not_found", missing.Error.Code);
        Assert.Equal(99, Assert.Single(found.Value).WhseId);
    }

    [Fact]
    public void The_warehouse_menu_maps_to_the_warehouses_route_without_delete()
    {
        var table = SetupCatalog.FindByMenuName("Warehouse");

        Assert.NotNull(table);
        Assert.Equal("warehouses", table.Route);
        Assert.Equal("Warehouses", table.Title);
        Assert.Equal(SetupDeleteMode.None, table.DeleteMode);
        Assert.Equal(SetupDeleteMode.None, SetupCatalog.FindByRoute("warehouse-bins")!.DeleteMode);
    }
}
