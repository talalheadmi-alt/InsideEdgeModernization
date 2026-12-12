using Acuative.InsideEdge.Application;
using Acuative.InsideEdge.Application.Common.Exceptions;
using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Setup.Shared;
using Acuative.InsideEdge.Application.Setup.Vendors.Contracts;
using Acuative.InsideEdge.Application.Setup.Vendors.Persistence;
using Acuative.InsideEdge.Application.Setup.Vendors.Services;
using Acuative.InsideEdge.Application.Setup.Vendors.Validators;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.Domain.Setup.Geography;
using Acuative.InsideEdge.Domain.Setup.Vendors;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.UnitTests.Application;

/// <summary>Field validation, legacy normalisation and the save rules of the Vendor screen and its two popups.</summary>
public sealed class VendorServiceTests
{
    private static readonly byte[] Version = [0, 0, 0, 0, 0, 0, 7, 209];
    private static readonly DateTimeOffset Now = new(2026, 12, 9, 15, 30, 0, TimeSpan.Zero);
    private readonly FakeVendorDb _db = new();
    private readonly FakeOperationPermissions _permissions = new();
    private readonly StubRepository<Vendor> _repository = new();
    private readonly StubUnitOfWork<Vendor> _unitOfWork;
    private readonly VendorService _service;

    public VendorServiceTests()
    {
        DependencyInjection.ConfigureValidation();
        _unitOfWork = new StubUnitOfWork<Vendor>(_repository);
        _service = new VendorService(
            _unitOfWork, new StubReadRepository<Vendor>(), new CreateVendorRequestValidator(), new UpdateVendorRequestValidator(),
            _db, new FakeWarehouseQueries(), _permissions, new FakeCurrentUser(42), new FixedTimeProvider(Now));
    }

    private static CreateVendorRequest Valid() => new()
    {
        VndrName = "  acme parts  ",
        VndrTypeCd = "l",
        TermsCd = "net 30",
        VndrAddr1 = "1 main st",
        VndrCity = "irvine",
        VndrState = "ca",
        VndrZip = "92618-1234",
        VndrCountry = "us",
        VndrPhoneNum = "(949) 555-1234",
        VndrCustId = "c-12",
        AcctngVndrCd = "acme001",
        FedTaxId = "12-3456789",
        VndrEmail = "sales@acme.com, ap@acme.com,",
        VndrOrdEmail = "po@acme.com"
    };

    private static UpdateVendorRequest ValidUpdate(string type = "L") => new()
    {
        VndrName = "ACME",
        VndrTypeCd = type,
        TermsCd = "NET 30",
        VndrZip = "92618",
        VndrCountry = "US",
        VndrPhoneNum = "9495551234",
        RowVersion = Version
    };

    private static string[] Errors<T>(Result<T> result, string field)
    {
        Assert.True(result.IsFailure, "Expected a validation failure.");
        Assert.Equal("validation.failed", result.Error.Code);
        return result.Error.ValidationErrors!.GetValueOrDefault(field) ?? [];
    }

    [Fact]
    public async Task Required_fields_are_reported_with_the_legacy_captions()
    {
        var result = await _service.CreateAsync(new CreateVendorRequest { VndrName = " " });

        Assert.Equal(["Vendor Name is required."], Errors(result, "VndrName"));
        Assert.Equal(["Vendor Type is required."], Errors(result, "VndrTypeCd"));
        Assert.Equal(["Terms is required."], Errors(result, "TermsCd"));
        Assert.Equal(["ZIP Code is required."], Errors(result, "VndrZip"));
        Assert.Equal(["Country is required."], Errors(result, "VndrCountry"));
        Assert.Equal(["Phone Number is required."], Errors(result, "VndrPhoneNum"));
        Assert.Equal(6, result.Error.ValidationErrors!.Count);
        Assert.Equal(0, _unitOfWork.Saves);
    }

    [Fact]
    public async Task A_new_vendor_is_saved_like_the_legacy_masked_text_boxes()
    {
        var result = await _service.CreateAsync(Valid());

        Assert.True(result.IsSuccess, result.IsFailure ? string.Join(" ", result.Error.ValidationErrors?.SelectMany(e => e.Value) ?? []) : null);
        var saved = Assert.Single(_repository.Added);
        Assert.Equal("ACME PARTS", saved.VndrName);
        Assert.Equal("L", saved.VndrTypeCd);
        Assert.Equal("NET 30", saved.TermsCd);
        Assert.Equal("1 MAIN ST", saved.VndrAddr1);
        Assert.Equal("IRVINE", saved.VndrCity);
        Assert.Equal("CA", saved.VndrState);
        Assert.Equal("926181234", saved.VndrZip);
        Assert.Equal("US", saved.VndrCountry);
        Assert.Equal("9495551234", saved.VndrPhoneNum);
        Assert.Equal("C-12", saved.VndrCustId);
        Assert.Equal("ACME001", saved.AcctngVndrCd);
        Assert.Equal("123456789", saved.FedTaxId);
        Assert.Equal("sales@acme.com, ap@acme.com,", saved.VndrEmail);
        Assert.Equal("Y", saved.ActiveInd);
        Assert.Equal(Now.Date, saved.EnteredDt);
        Assert.Equal(1, _unitOfWork.Saves);
    }

    [Fact]
    public async Task Inactive_type_terms_and_country_are_rejected()
    {
        var request = Valid();
        request.VndrTypeCd = "X";
        request.TermsCd = "OLD";
        request.VndrCountry = "ZZ";
        request.VndrZip = "92618";

        var result = await _service.CreateAsync(request);

        Assert.Equal(["The vendor type does not exist or is not active."], Errors(result, "VndrTypeCd"));
        Assert.Equal(["The terms code does not exist or is not active."], Errors(result, "TermsCd"));
        Assert.Equal(["The country does not exist or is not active."], Errors(result, "VndrCountry"));
    }

    [Fact]
    public async Task Zip_and_phone_must_fill_the_masks_of_the_country()
    {
        var request = Valid();
        request.VndrZip = "9261";
        request.VndrPhoneNum = "555-1234";

        var result = await _service.CreateAsync(request);

        Assert.Equal(["Enter a valid zip code. The format for this country is 00000-9999."], Errors(result, "VndrZip"));
        Assert.Equal(["Enter a valid phone number. The format for this country is (000) 000-0000."], Errors(result, "VndrPhoneNum"));
    }

    [Fact]
    public async Task Optional_masks_accept_short_international_numbers()
    {
        var request = Valid();
        request.VndrCountry = "GB";
        request.VndrZip = "SW1A 1AA";
        request.VndrPhoneNum = "+44 20 7946 0958";

        var result = await _service.CreateAsync(request);

        Assert.True(result.IsSuccess);
        var saved = Assert.Single(_repository.Added);
        Assert.Equal("SW1A 1AA", saved.VndrZip);
        Assert.Equal("442079460958", saved.VndrPhoneNum);
    }

    [Fact]
    public async Task Every_address_of_the_comma_separated_email_lists_is_checked()
    {
        var request = Valid();
        request.VndrEmail = "sales@acme.com,not-an-address";
        request.VndrOrdEmail = "po@";

        var result = await _service.CreateAsync(request);

        Assert.Equal(["Invalid email address: not-an-address."], Errors(result, "VndrEmail"));
        Assert.Equal(["Invalid email address: po@."], Errors(result, "VndrOrdEmail"));
    }

    [Theory]
    [InlineData("12A456789")]
    [InlineData("1234567890")]
    public async Task The_federal_tax_id_is_up_to_nine_digits(string value)
    {
        var request = Valid();
        request.FedTaxId = value;

        var result = await _service.CreateAsync(request);

        Assert.NotEmpty(Errors(result, "FedTaxId"));
    }

    [Fact]
    public async Task Product_only_is_refused_while_employees_are_assigned()
    {
        _repository.Existing = new Vendor { VndrId = 5, VndrTypeCd = "L", TermsCd = "NET 30", VndrCountry = "US" };
        _db.Employees.Add(new FakeVendorDb.Assignment(5, 700, Version));

        var result = await _service.UpdateAsync([5], ValidUpdate("P"));

        Assert.Equal(["Employees are assigned to this vendor, so its type cannot be changed to Product Only."], Errors(result, "VndrTypeCd"));
        Assert.Equal(0, _unitOfWork.Saves);
    }

    [Fact]
    public async Task An_update_keeps_the_entered_date_and_the_phone_extension()
    {
        var entered = new DateTime(2016, 4, 20);
        _repository.Existing = new Vendor { VndrId = 5, VndrTypeCd = "L", TermsCd = "NET 30", VndrCountry = "US", EnteredDt = entered, VndrPhoneExt = "12", ActiveInd = "N" };

        var result = await _service.UpdateAsync([5], ValidUpdate("P"));

        Assert.True(result.IsSuccess);
        Assert.Equal(entered, _repository.Existing.EnteredDt);
        Assert.Equal("12", _repository.Existing.VndrPhoneExt);
        Assert.Equal("P", _repository.Existing.VndrTypeCd);
        Assert.Equal("N", _repository.Existing.ActiveInd);
    }

    [Fact]
    public async Task The_options_are_the_sub_form_permissions()
    {
        _permissions.Operations[(LegacyMenus.Vendor, LegacyMenus.VendorEmployeeOperation)] = PermissionLevel.Update;
        _permissions.Operations[(LegacyMenus.Vendor, LegacyMenus.VendorContactOperation)] = PermissionLevel.View;

        var options = await _service.GetOptionsAsync();

        Assert.Equal(new VendorOptions("Update", "View"), options);
    }

    [Fact]
    public async Task Finding_by_employee_needs_an_id_or_a_name()
    {
        Assert.Empty(await _service.FindByEmployeeAsync(null, "  "));
        Assert.Equal((null, null), _db.LastEmployeeSearch);

        await _service.FindByEmployeeAsync(null, " smi ");
        Assert.Null(_db.LastEmployeeSearch.EmpId);
        Assert.Equal("smi", _db.LastEmployeeSearch.LastName);

        await _service.FindByEmployeeAsync(10212, "ignored");
        Assert.Equal(10212, _db.LastEmployeeSearch.EmpId);
        Assert.Null(_db.LastEmployeeSearch.LastName);
    }

    // ---- Vendor Employee popup ----

    private VendorEmployeeService Employees() => new(_unitOfWork, _db, _db, new FakeCurrentUser(42));

    [Fact]
    public async Task Only_eligible_unassigned_employees_can_be_added()
    {
        _db.Vendors[5] = "L";
        _db.Vendors[6] = "A";
        _db.Eligible.UnionWith([700, 701]);
        _db.Employees.Add(new FakeVendorDb.Assignment(6, 701, Version));

        var notEligible = await Employees().AddAsync(5, new AddVendorEmployeeRequest { EmpId = 999 });
        var elsewhere = await Employees().AddAsync(5, new AddVendorEmployeeRequest { EmpId = 701 });
        var added = await Employees().AddAsync(5, new AddVendorEmployeeRequest { EmpId = 700 });
        var again = await Employees().AddAsync(5, new AddVendorEmployeeRequest { EmpId = 700 });

        Assert.Equal(["Employee 999 is not an active consultant technician (employee type TECH or TS)."], Errors(notEligible, "EmpId"));
        Assert.Equal(["Employee 701 is already assigned to vendor 6."], Errors(elsewhere, "EmpId"));
        Assert.True(added.IsSuccess);
        Assert.Equal(["Employee 700 is already assigned to this vendor."], Errors(again, "EmpId"));
        Assert.Contains(_db.Employees, e => e.VndrId == 5 && e.EmpId == 700);
    }

    [Fact]
    public async Task Product_only_vendors_have_no_employees()
    {
        _db.Vendors[5] = "P";
        _db.Eligible.Add(700);

        var result = await Employees().AddAsync(5, new AddVendorEmployeeRequest { EmpId = 700 });

        Assert.Equal(["Employees cannot be assigned to a Product Only vendor."], Errors(result, "EmpId"));
        Assert.Empty(_db.Employees);
    }

    [Fact]
    public async Task Removing_an_employee_matches_its_row_version()
    {
        _db.Vendors[5] = "L";
        _db.Employees.Add(new FakeVendorDb.Assignment(5, 700, Version));

        var missingVersion = await Employees().RemoveAsync(5, 700, null);
        var stale = await Employees().RemoveAsync(5, 700, [1, 2, 3]);
        var removed = await Employees().RemoveAsync(5, 700, Version);

        Assert.Equal("record.row_version_required", missingVersion.Error.Code);
        Assert.Equal("record.concurrency_conflict", stale.Error.Code);
        Assert.True(removed.IsSuccess);
        Assert.Empty(_db.Employees);
    }

    // ---- Vendor Contact popup ----

    private VendorContactService Contacts() => new(_unitOfWork, _db, _db, new FakeCurrentUser(42));

    private static SaveVendorContactRequest ValidContact() => new()
    {
        ContactFirstName = " jane ",
        ContactLastName = "doe",
        ContactTypeCd = "v-p",
        TitleDesc = "buyer",
        ContactEmailAddr = "jane@acme.com",
        ContactCountry = "us",
        Phones = [new VendorContactPhoneRequest { ContactPhoneTypeInd = "P", ContactPhoneNum = "(949) 555-1234" }]
    };

    [Fact]
    public async Task A_contact_needs_names_an_active_type_and_a_country()
    {
        _db.Vendors[5] = "L";

        var result = await Contacts().CreateAsync(5, new SaveVendorContactRequest { ContactTypeCd = "O-P" });

        Assert.Equal(["First Name is required."], Errors(result, "ContactFirstName"));
        Assert.Equal(["Last Name is required."], Errors(result, "ContactLastName"));
        Assert.Equal(["Select an active contact type."], Errors(result, "ContactTypeCd"));
        Assert.Equal(["Country is required."], Errors(result, "ContactCountry"));
    }

    [Fact]
    public async Task A_new_contact_is_upper_cased_and_its_north_american_numbers_are_digits()
    {
        _db.Vendors[5] = "L";

        var result = await Contacts().CreateAsync(5, ValidContact());

        Assert.True(result.IsSuccess);
        var contact = Assert.Single(_db.Contacts.Values);
        Assert.Equal(("JANE", "DOE", "V-P", "BUYER", "jane@acme.com", "Y"), (contact.Values.FirstName, contact.Values.LastName, contact.Values.ContactTypeCd, contact.Values.TitleDesc, contact.Values.EmailAddr, contact.Values.ActiveInd));
        var phone = Assert.Single(contact.Phones);
        Assert.Equal(("P", "9495551234"), (phone.TypeInd, phone.Number));
    }

    [Fact]
    public async Task Each_phone_type_is_used_once_and_numbers_fill_the_mask()
    {
        _db.Vendors[5] = "L";
        var request = ValidContact();
        request.Phones =
        [
            new VendorContactPhoneRequest { ContactPhoneTypeInd = "P", ContactPhoneNum = "9495551234" },
            new VendorContactPhoneRequest { ContactPhoneTypeInd = "P", ContactPhoneNum = "9495550000" },
            new VendorContactPhoneRequest { ContactPhoneTypeInd = "F", ContactPhoneNum = "555-0000" },
            new VendorContactPhoneRequest { ContactPhoneTypeInd = "X", ContactPhoneNum = "9495551111" },
        ];

        var result = await Contacts().CreateAsync(5, request);

        Assert.Equal(
            ["More than one record cannot be saved with the same Phone Type.", "Enter a valid phone number. The format for this country is (000) 000-0000.", "Select an active phone type."],
            Errors(result, "Phones"));
        Assert.Empty(_db.Contacts);
    }

    [Fact]
    public async Task An_entered_zip_fills_the_zip_mask()
    {
        _db.Vendors[5] = "L";
        var request = ValidContact();
        request.ContactZip = "123";

        var result = await Contacts().CreateAsync(5, request);

        Assert.Equal(["Enter a valid zip code. The format for this country is 00000-9999."], Errors(result, "ContactZip"));
    }

    [Fact]
    public async Task A_contact_on_a_purchase_order_is_not_deleted()
    {
        _db.Vendors[5] = "L";
        var created = await Contacts().CreateAsync(5, ValidContact());
        _db.ContactsOnPurchaseOrders.Add(created.Value.ContactId);

        var result = await Contacts().DeleteAsync(5, created.Value.ContactId);

        Assert.Equal("vendor_contact.in_use", result.Error.Code);
        Assert.Single(_db.Contacts);
    }

    [Fact]
    public async Task A_contact_update_needs_its_row_version()
    {
        _db.Vendors[5] = "L";
        var created = await Contacts().CreateAsync(5, ValidContact());

        var result = await Contacts().UpdateAsync(5, created.Value.ContactId, ValidContact());

        Assert.Equal("record.row_version_required", result.Error.Code);
    }

    [Theory]
    [InlineData("12345-6789", "00000-9999", "123456789")]
    [InlineData("K1A 0B1", "L0L 0L0", "K1A0B1")]
    [InlineData("SW1A 1AA", "CCCCCCCCC", "SW1A 1AA")]
    [InlineData("12345", null, "12345")]
    public void Mask_literals_are_not_stored(string value, string? mask, string expected) =>
        Assert.Equal(expected, MaskRules.RemoveLiterals(value, mask));

    [Theory]
    [InlineData("(949) 555-1234", "(000) 000-0000", "9495551234")]
    [InlineData("+44 20 7946 0958", "9999999999999999999", "442079460958")]
    [InlineData(" 555 ", null, "555")]
    public void Phone_numbers_are_stored_like_the_masked_box(string value, string? mask, string expected) =>
        Assert.Equal(expected, MaskRules.NormalizePhone(value, mask));
}

/// <summary>In-memory vendor, vendor employee and vendor contact tables.</summary>
internal sealed class FakeVendorDb : IVendorQueries, IVendorStore
{
    public sealed record Assignment(int VndrId, int EmpId, byte[] RowVersion);

    public sealed record StoredContact(int VndrId, VendorContactValues Values, byte[] RowVersion, List<VendorContactPhoneValues> Phones);

    private int _nextContactId = 100;

    public Dictionary<int, string> Vendors { get; } = new();

    public List<Assignment> Employees { get; } = [];

    public HashSet<int> Eligible { get; } = [];

    public Dictionary<int, StoredContact> Contacts { get; } = new();

    public HashSet<int> ContactsOnPurchaseOrders { get; } = [];

    public (int? EmpId, string? LastName) LastEmployeeSearch { get; private set; }

    private static readonly Dictionary<string, CountryMaskFacts> Countries = new(StringComparer.OrdinalIgnoreCase)
    {
        ["US"] = new("US", "00000-9999", "(000) 000-0000", null, true),
        ["GB"] = new("GB", "CCCCCCCCC", "9999999999999999999", null, true),
        ["ZZ"] = new("ZZ", null, null, null, false),
    };

    public Task<CountryMaskFacts?> FindCountryAsync(string country, CancellationToken ct = default) =>
        Task.FromResult(Countries.GetValueOrDefault(country));

    public Task<IReadOnlyList<VendorCodeOption>> GetVendorTypesAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<VendorCodeOption>>([new("A", "ALL SERVICES"), new("L", "LABOR ONLY"), new("P", "PRODUCT ONLY")]);

    public Task<IReadOnlyList<VendorCodeOption>> GetTermsAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<VendorCodeOption>>([new("NET 30", "NET 30 DAYS")]);

    public Task<IReadOnlyDictionary<string, string>> GetVendorTypeNamesAsync(CancellationToken ct = default) => throw new NotSupportedException();

    public Task<IReadOnlyDictionary<string, string>> GetTermsNamesAsync(CancellationToken ct = default) => throw new NotSupportedException();

    public Task<string?> FindVendorTypeAsync(int vndrId, CancellationToken ct = default) => Task.FromResult(Vendors.GetValueOrDefault(vndrId));

    public Task<int> CountEmployeesAsync(int vndrId, CancellationToken ct = default) => Task.FromResult(Employees.Count(e => e.VndrId == vndrId));

    public Task<IReadOnlyList<VendorEmployeeDto>> GetEmployeesAsync(int vndrId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<VendorEmployeeDto>>(Employees.Where(e => e.VndrId == vndrId)
            .Select(e => new VendorEmployeeDto(e.VndrId, e.EmpId, "LAST", "FIRST", "TECH", 42, DateTime.Today, "42 - ADMIN, A", e.RowVersion)).ToList());

    public Task<IReadOnlyList<VendorEmployeeCandidate>> GetEmployeeCandidatesAsync(CancellationToken ct = default) => throw new NotSupportedException();

    public Task<bool> IsEligibleEmployeeAsync(int empId, CancellationToken ct = default) => Task.FromResult(Eligible.Contains(empId));

    public Task<int?> FindVendorOfEmployeeAsync(int empId, CancellationToken ct = default) =>
        Task.FromResult(Employees.FirstOrDefault(e => e.EmpId == empId)?.VndrId);

    public Task<IReadOnlyList<VendorEmployeeMatch>> FindVendorsByEmployeeAsync(int? empId, string? lastNamePrefix, CancellationToken ct = default)
    {
        LastEmployeeSearch = (empId, lastNamePrefix);
        return Task.FromResult<IReadOnlyList<VendorEmployeeMatch>>([]);
    }

    public Task<IReadOnlyList<VendorContactSummary>> GetContactsAsync(int vndrId, CancellationToken ct = default) => throw new NotSupportedException();

    public Task<VendorContactDto?> FindContactAsync(int vndrId, int contactId, CancellationToken ct = default) =>
        Task.FromResult(Contacts.TryGetValue(contactId, out var stored) && stored.VndrId == vndrId
            ? new VendorContactDto { ContactId = contactId, VndrId = vndrId, RowVersion = stored.RowVersion }
            : null);

    public Task<IReadOnlyList<ContactTypeOption>> GetContactTypesAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<ContactTypeOption>>([new("V-P", "VENDOR PRIMARY"), new("V-R", "VENDOR RESOURCE")]);

    public Task InsertEmployeeAsync(int vndrId, int empId, int userId, CancellationToken ct = default)
    {
        Employees.Add(new Assignment(vndrId, empId, [9]));
        return Task.CompletedTask;
    }

    public Task DeleteEmployeeAsync(int vndrId, int empId, byte[] rowVersion, CancellationToken ct = default)
    {
        var row = Employees.FirstOrDefault(e => e.VndrId == vndrId && e.EmpId == empId && e.RowVersion.SequenceEqual(rowVersion))
            ?? throw new ConcurrencyConflictException("stale");
        Employees.Remove(row);
        return Task.CompletedTask;
    }

    public Task<int> InsertContactAsync(int vndrId, VendorContactValues values, int userId, CancellationToken ct = default)
    {
        var id = _nextContactId++;
        Contacts[id] = new StoredContact(vndrId, values, [1], []);
        return Task.FromResult(id);
    }

    public Task UpdateContactAsync(int contactId, VendorContactValues values, byte[] rowVersion, int userId, CancellationToken ct = default)
    {
        var stored = Contacts[contactId];
        if (!stored.RowVersion.SequenceEqual(rowVersion))
        {
            throw new ConcurrencyConflictException("stale");
        }

        Contacts[contactId] = stored with { Values = values };
        return Task.CompletedTask;
    }

    public Task<bool> DeleteContactAsync(int vndrId, int contactId, CancellationToken ct = default)
    {
        if (ContactsOnPurchaseOrders.Contains(contactId))
        {
            return Task.FromResult(false);
        }

        return Task.FromResult(Contacts.Remove(contactId));
    }

    public Task SavePhonesAsync(int contactId, IReadOnlyList<VendorContactPhoneValues> phones, int userId, CancellationToken ct = default)
    {
        Contacts[contactId].Phones.Clear();
        Contacts[contactId].Phones.AddRange(phones);
        return Task.CompletedTask;
    }
}
