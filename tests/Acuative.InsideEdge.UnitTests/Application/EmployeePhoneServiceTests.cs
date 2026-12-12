using Acuative.InsideEdge.Application.Common.Exceptions;
using Acuative.InsideEdge.Application.Setup.Catalog;
using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using Acuative.InsideEdge.Application.Setup.Employees.Persistence;
using Acuative.InsideEdge.Application.Setup.Employees.Services;
using Acuative.InsideEdge.Application.Setup.Shared;
using Acuative.InsideEdge.SharedKernel.Paging;

namespace Acuative.InsideEdge.UnitTests.Application;

/// <summary>Legacy EmpPhone: the rules of the phone rows (usp_employee_i_u_emp_phone and the grid validation).</summary>
public sealed class EmployeePhoneServiceTests
{
    private static readonly byte[] Version = [0, 0, 0, 0, 0, 0, 7, 209];

    private readonly FakePhoneQueries _queries = new();
    private readonly FakePhoneRepository _repository = new();
    private readonly MultiUnitOfWork _unitOfWork = new();
    private readonly EmployeePhoneService _service;

    public EmployeePhoneServiceTests() =>
        _service = new EmployeePhoneService(_unitOfWork, _queries, new FakeEmployeeSearch(), _repository);

    private static CreateEmployeePhoneRequest Create(string? type = "HOM", string? number = "(949) 555-1234", string? extension = null, int? carrier = null, int? priority = null) =>
        new() { TypeCode = type, Number = number, Extension = extension, CarrierId = carrier, Priority = priority };

    [Fact]
    public async Task A_us_number_is_stored_with_digits_only_and_the_type_is_upper_cased()
    {
        var result = await _service.CreateAsync(7, Create(type: " hom ", extension: " 12 ", carrier: 3, priority: 2));

        Assert.True(result.IsSuccess);
        var added = Assert.Single(_repository.Added);
        Assert.Equal((7, new EmployeePhoneValues("HOM", "9495551234", "12", 3, 2)), (added.EmployeeId, added.Values));
        Assert.Equal((1, 1), (_unitOfWork.Saves, _unitOfWork.Transactions));
        Assert.Equal(900, result.Value.PhoneId);
    }

    [Fact]
    public async Task A_number_outside_north_america_is_kept_as_entered()
    {
        var result = await _service.CreateAsync(8, Create(number: " 4412345678 "));

        Assert.True(result.IsSuccess);
        Assert.Equal("4412345678", Assert.Single(_repository.Added).Values.Number);
    }

    [Fact]
    public async Task The_type_and_number_are_required_with_the_legacy_wording()
    {
        var result = await _service.CreateAsync(7, Create(type: " ", number: ""));

        Assert.Equal(["Phone Type is required."], result.Error.ValidationErrors![EmployeePhoneService.TypeCodeField]);
        Assert.Equal(["Phone Number is required."], result.Error.ValidationErrors![EmployeePhoneService.NumberField]);
        Assert.Empty(_repository.Added);
        Assert.Equal(0, _unitOfWork.Saves);
    }

    [Fact]
    public async Task The_number_must_fill_the_phone_mask_of_the_country()
    {
        var result = await _service.CreateAsync(7, Create(number: "555-1234"));

        Assert.Equal(
            ["Enter a valid phone number. The format for this country is (000) 000-0000."],
            result.Error.ValidationErrors![EmployeePhoneService.NumberField]);
    }

    [Fact]
    public async Task An_unknown_type_or_carrier_is_rejected_and_priority_is_0_to_255()
    {
        var result = await _service.CreateAsync(7, Create(type: "ZZZ", carrier: 99, priority: 300));

        Assert.Equal(["Select an active phone type."], result.Error.ValidationErrors![EmployeePhoneService.TypeCodeField]);
        Assert.Equal(["The carrier does not exist."], result.Error.ValidationErrors![EmployeePhoneService.CarrierField]);
        Assert.Equal(["Enter a priority between 0 and 255."], result.Error.ValidationErrors![EmployeePhoneService.PriorityField]);
    }

    [Fact]
    public async Task An_employee_has_one_number_per_type()
    {
        var result = await _service.CreateAsync(7, Create(type: "CEL"));

        Assert.Equal(["More than one record cannot be saved with the same Phone Type."], result.Error.ValidationErrors![EmployeePhoneService.TypeCodeField]);
    }

    [Fact]
    public async Task The_lengths_are_those_of_the_profile_page()
    {
        var result = await _service.CreateAsync(8, Create(number: new string('9', 21), extension: new string('1', 11)));

        Assert.Equal(["Use at most 20 characters."], result.Error.ValidationErrors![EmployeePhoneService.NumberField]);
        Assert.Equal(["Use at most 10 characters."], result.Error.ValidationErrors![EmployeePhoneService.ExtensionField]);
    }

    [Fact]
    public async Task An_unknown_employee_is_not_found()
    {
        Assert.Equal("record.not_found", (await _service.CreateAsync(5, Create())).Error.Code);
        Assert.Equal("record.not_found", (await _service.GetPhonesAsync(5)).Error.Code);
    }

    [Fact]
    public async Task Update_needs_the_row_version_and_keeps_the_own_type()
    {
        var update = new UpdateEmployeePhoneRequest { TypeCode = "WRK", Number = "9495550000" };

        Assert.Equal("record.row_version_required", (await _service.UpdateAsync(7, 11, update)).Error.Code);

        update.RowVersion = Version;
        var result = await _service.UpdateAsync(7, 11, update);

        Assert.True(result.IsSuccess);
        Assert.Equal((7, 11, "9495550000"), (_repository.Updated[0].EmployeeId, _repository.Updated[0].PhoneId, _repository.Updated[0].Values.Number));
        Assert.Equal(Version, _repository.Updated[0].RowVersion);
    }

    [Fact]
    public async Task Update_of_a_phone_of_another_employee_is_not_found_and_a_stale_version_is_a_conflict()
    {
        var update = new UpdateEmployeePhoneRequest { TypeCode = "WRK", Number = "9495550000", RowVersion = Version };

        Assert.Equal("record.not_found", (await _service.UpdateAsync(7, 21, update)).Error.Code);

        _unitOfWork.SaveException = new ConcurrencyConflictException("stale");
        Assert.Equal("record.concurrency_conflict", (await _service.UpdateAsync(7, 11, update)).Error.Code);
    }

    [Fact]
    public async Task Delete_removes_the_own_phone_only()
    {
        Assert.Equal("record.not_found", (await _service.DeleteAsync(7, 21)).Error.Code);

        var result = await _service.DeleteAsync(7, 11);

        Assert.True(result.IsSuccess);
        Assert.Equal([11], _repository.Deleted);
        Assert.Equal(1, _unitOfWork.Saves);
    }

    [Fact]
    public async Task The_employee_list_is_paged_and_a_zero_id_is_invalid()
    {
        var invalid = await _service.GetEmployeesAsync(0, null, null, false, 1, 50);
        Assert.Equal(["Please enter a valid Employee Id."], invalid.Error.ValidationErrors!["EmployeeId"]);

        var result = await _service.GetEmployeesAsync(null, " tech ", 4, true, 0, 5000);

        Assert.True(result.IsSuccess);
        Assert.Equal(new EmployeePhoneEmployeeFilter(null, "TECH", 4, true), _queries.LastFilter);
        Assert.Equal((1, EmployeePhoneService.MaxPageSize), (_queries.LastPage, _queries.LastPageSize));
    }

    [Theory]
    [InlineData("(000) 000-0000", "(949) 555-1234", true)]
    [InlineData("(000) 000-0000", "9495551234", true)]
    [InlineData("(000) 000-0000", "949555123", false)]
    [InlineData("(000) 000-0000", "94955512345", false)]
    [InlineData("(000) 000-0000", "949555123A", false)]
    [InlineData("9999999999999999999", "441234", true)]
    [InlineData("9999999999999999999", "", true)]
    [InlineData("LL00", "AB12", true)]
    [InlineData("LL00", "1B12", false)]
    [InlineData(null, "anything", true)]
    public void Mask_matching_follows_the_masked_text_box_rules(string? mask, string number, bool expected) =>
        Assert.Equal(expected, PhoneNumberRules.MatchesMask(number, mask));

    [Theory]
    [InlineData("US ", null, "(949) 555-1234", "9495551234")]
    [InlineData("CA", "N", "949.555.1234", "9495551234")]
    [InlineData("PR", "Y", "(787) 555-1234", "7875551234")]
    [InlineData("GB", "N", " +44 12 34 ", "+44 12 34")]
    public void Normalisation_keeps_digits_for_north_america_only(string country, string? territory, string number, string expected) =>
        Assert.Equal(expected, PhoneNumberRules.Normalize(number, country, territory));

    [Fact]
    public void The_menu_opens_the_employee_phone_numbers_screen()
    {
        Assert.Equal("employee-phone-numbers", SetupCatalog.RouteForMenu("EmpPhone"));
        Assert.Null(SetupCatalog.FindByMenuName("EmpPhone"));
    }

    private sealed class FakePhoneQueries : IEmployeePhoneQueries
    {
        private static readonly EmployeePhoneEmployeeDto Us = Employee(7, "US", "(000) 000-0000", "N");
        private static readonly EmployeePhoneEmployeeDto Gb = Employee(8, "GB", null, "N");

        private readonly List<EmployeePhoneDto> _phones =
        [
            Phone(11, 7, "WRK", "Work"),
            Phone(12, 7, "CEL", "Cell"),
            Phone(21, 8, "WRK", "Work")
        ];

        public EmployeePhoneEmployeeFilter? LastFilter { get; private set; }

        public int LastPage { get; private set; }

        public int LastPageSize { get; private set; }

        private static EmployeePhoneEmployeeDto Employee(int id, string country, string? mask, string territory) =>
            new(id, "DOE", "JOHN", "DALLAS", "TX", "75001", country, "DAL", 4, "N", "Y", "TECHNICIAN", mask, territory);

        private static EmployeePhoneDto Phone(int id, int employeeId, string type, string description) =>
            new(id, employeeId, type, description, "9495550000", null, null, null, null, 1, new DateTime(2026, 1, 1), Version);

        public Task<PagedResult<EmployeePhoneEmployeeDto>> GetEmployeesAsync(EmployeePhoneEmployeeFilter filter, int page, int pageSize, CancellationToken ct = default)
        {
            (LastFilter, LastPage, LastPageSize) = (filter, page, pageSize);
            return Task.FromResult(new PagedResult<EmployeePhoneEmployeeDto>([Us], page, pageSize, 1));
        }

        public Task<EmployeePhoneEmployeeDto?> FindEmployeeAsync(int employeeId, CancellationToken ct = default) =>
            Task.FromResult<EmployeePhoneEmployeeDto?>(employeeId == 7 ? Us : employeeId == 8 ? Gb : null);

        public Task<IReadOnlyList<EmployeePhoneDto>> GetPhonesAsync(int employeeId, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<EmployeePhoneDto>>(_phones.Where(p => p.EmployeeId == employeeId).ToList());

        public Task<EmployeePhoneDto?> FindPhoneAsync(int phoneId, CancellationToken ct = default) =>
            Task.FromResult(_phones.FirstOrDefault(p => p.PhoneId == phoneId) ?? (phoneId == 900 ? Phone(900, 7, "WRK", "Work") : null));

        public Task<IReadOnlyList<EmployeePhoneTypeOption>> GetPhoneTypesAsync(CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<EmployeePhoneTypeOption>>([new("WRK", "Work"), new("CEL", "Cell"), new("HOM", "Home")]);

        public Task<IReadOnlyList<PhoneCarrierOption>> GetCarriersAsync(CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<PhoneCarrierOption>>([new(3, "VERIZON", "vtext.com")]);

        public Task<bool> HasPhoneOfTypeAsync(int employeeId, string typeCode, int? excludePhoneId, CancellationToken ct = default) =>
            Task.FromResult(_phones.Any(p => p.EmployeeId == employeeId && p.TypeCode == typeCode && p.PhoneId != excludePhoneId));
    }

    private sealed class FakeEmployeeSearch : IEmployeeSearchQueries
    {
        public Task<IReadOnlyList<EmployeeSearchResult>> SearchByLastNameAsync(string lastNamePrefix, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<EmployeeSearchResult>>([new(7, "DOE", "JOHN", "TECHNICIAN", "Y", "DALLAS")]);

        public Task<IReadOnlyList<EmployeeTypeOption>> GetEmployeeTypesAsync(CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<EmployeeTypeOption>>([]);

        public Task<IReadOnlyList<RegionOption>> GetRegionsAsync(CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<RegionOption>>([]);

        public Task<IReadOnlyList<DispatchZoneOption>> GetDispatchZonesAsync(CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<DispatchZoneOption>>([]);
    }

    private sealed class FakePhoneRepository : IEmployeePhoneRepository
    {
        public List<(int EmployeeId, EmployeePhoneValues Values)> Added { get; } = [];

        public List<(int EmployeeId, int PhoneId, EmployeePhoneValues Values, byte[] RowVersion)> Updated { get; } = [];

        public List<int> Deleted { get; } = [];

        public Task<StagedEmployeePhone> StageAddAsync(int employeeId, EmployeePhoneValues values, CancellationToken ct = default)
        {
            Added.Add((employeeId, values));
            return Task.FromResult(new StagedEmployeePhone(() => 900));
        }

        public Task<bool> StageUpdateAsync(int employeeId, int phoneId, EmployeePhoneValues values, byte[] rowVersion, CancellationToken ct = default)
        {
            Updated.Add((employeeId, phoneId, values, rowVersion));
            return Task.FromResult(true);
        }

        public Task<bool> StageDeleteAsync(int employeeId, int phoneId, CancellationToken ct = default)
        {
            Deleted.Add(phoneId);
            return Task.FromResult(true);
        }
    }
}
