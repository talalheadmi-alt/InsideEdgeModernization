using Acuative.InsideEdge.Application;
using Acuative.InsideEdge.Application.Common.Exceptions;
using Acuative.InsideEdge.Application.Setup.Sites.Contracts;
using Acuative.InsideEdge.Application.Setup.Sites.Services;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.UnitTests.Application;

/// <summary>The rules of the Site Contacts popup (legacy ContactScreen in SiteContact mode, usp_site_contacts).</summary>
public sealed class SiteContactServiceTests
{
    private const int OpenSite = 20;
    private const int LockedSite = 21;
    private static readonly byte[] Version = [0, 0, 0, 0, 0, 0, 7, 210];
    private readonly FakeSiteDb _db = new();
    private readonly SiteContactService _service;

    public SiteContactServiceTests()
    {
        DependencyInjection.ConfigureValidation();
        _service = new SiteContactService(new StubUnitOfWork<object>(new StubRepository<object>()), _db, _db, new FakeCurrentUser(42));
        _db.Contacts[(OpenSite, 7)] = new SiteContactDto { ContactId = 7, SiteId = OpenSite, ContactTypeCd = "B-C", ActiveInd = "Y" };
        _db.Contacts[(LockedSite, 8)] = new SiteContactDto { ContactId = 8, SiteId = LockedSite, ContactTypeCd = "B-C", ActiveInd = "Y" };
    }

    private static SaveSiteContactRequest Valid() => new()
    {
        ContactFirstName = " john ",
        ContactLastName = "smith",
        ContactTypeCd = "b-c",
        TitleDesc = "store manager",
        ContactEmailAddr = "John.Smith@acme.com, ap@acme.com",
        ContactAddr1 = "1 main st",
        ContactCity = "irvine",
        ContactState = "ca",
        ContactZip = "92618-1234",
        ContactCountry = "us",
        Phones =
        [
            new SiteContactPhoneRequest { ContactPhoneTypeInd = "p", ContactPhoneNum = "(949) 555-1234", ContactPhoneExt = "x12" },
            new SiteContactPhoneRequest { ContactPhoneTypeInd = "F", ContactPhoneNum = "9495550000" },
        ],
    };

    private static string[] Errors<T>(Result<T> result, string field)
    {
        Assert.True(result.IsFailure, "Expected a validation failure.");
        Assert.Equal("validation.failed", result.Error.Code);
        return result.Error.ValidationErrors!.GetValueOrDefault(field) ?? [];
    }

    [Fact]
    public async Task Required_fields_country_and_contact_type_follow_the_legacy_screen()
    {
        var result = await _service.CreateAsync(OpenSite, new SaveSiteContactRequest { ContactTypeCd = "O-P", ContactCountry = "ZZ" });

        Assert.Equal(["First Name is required."], Errors(result, "ContactFirstName"));
        Assert.Equal(["Last Name is required."], Errors(result, "ContactLastName"));
        Assert.Equal(["Select an active contact type."], Errors(result, "ContactTypeCd"));
        Assert.Equal(["The country does not exist or is not active."], Errors(result, "ContactCountry"));
        Assert.Null(_db.InsertedContact);
    }

    [Fact]
    public async Task A_new_contact_is_saved_upper_case_with_digits_only_phones()
    {
        var result = await _service.CreateAsync(OpenSite, Valid());

        Assert.True(result.IsSuccess);
        var (siteId, values) = _db.InsertedContact!.Value;
        Assert.Equal(OpenSite, siteId);
        Assert.Equal("JOHN", values.FirstName);
        Assert.Equal("SMITH", values.LastName);
        Assert.Equal("B-C", values.ContactTypeCd);
        Assert.Equal("STORE MANAGER", values.TitleDesc);
        Assert.Equal("John.Smith@acme.com, ap@acme.com", values.EmailAddr);
        Assert.Equal("IRVINE", values.City);
        Assert.Equal("CA", values.State);
        Assert.Equal("926181234", values.Zip);
        Assert.Equal("US", values.Country);
        Assert.Equal("Y", values.ActiveInd);
        var (contactId, phones) = _db.SavedPhones!.Value;
        Assert.Equal(500, contactId);
        Assert.Equal(["P", "F"], phones.Select(p => p.TypeInd));
        Assert.Equal("9495551234", phones[0].Number);
        Assert.Equal("12", phones[0].Extension);
        Assert.Null(phones[1].Extension);
    }

    [Fact]
    public async Task Phone_types_are_used_once_and_numbers_fill_the_country_mask()
    {
        var request = Valid();
        request.Phones = [new SiteContactPhoneRequest { ContactPhoneTypeInd = "P", ContactPhoneNum = "9495551234" }, new SiteContactPhoneRequest { ContactPhoneTypeInd = "P", ContactPhoneNum = "9495551235" }];
        Assert.Equal(["More than one record cannot be saved with the same Phone Type."], Errors(await _service.CreateAsync(OpenSite, request), "Phones"));

        request.Phones = [new SiteContactPhoneRequest { ContactPhoneTypeInd = "P", ContactPhoneNum = "555-1234" }];
        Assert.Equal(["Enter a valid phone number. The format for this country is (000) 000-0000."], Errors(await _service.CreateAsync(OpenSite, request), "Phones"));

        request.Phones = [new SiteContactPhoneRequest { ContactPhoneTypeInd = "X", ContactPhoneNum = "9495551234" }];
        Assert.Equal(["Select an active phone type."], Errors(await _service.CreateAsync(OpenSite, request), "Phones"));
    }

    [Fact]
    public async Task The_email_list_and_an_entered_zip_are_checked()
    {
        var request = Valid();
        request.ContactEmailAddr = "a@b.com,not-an-email";
        request.ContactZip = "9261";

        var result = await _service.CreateAsync(OpenSite, request);

        Assert.Equal(["Invalid email address: not-an-email."], Errors(result, "ContactEmailAddr"));
        Assert.Equal(["Enter a valid zip code. The format for this country is 00000-9999."], Errors(result, "ContactZip"));
    }

    [Fact]
    public async Task An_entered_zip_of_the_united_states_gives_the_city_and_state_like_the_legacy_address_control()
    {
        var request = Valid();
        request.ContactCity = null;
        request.ContactState = null;
        Assert.True((await _service.CreateAsync(OpenSite, request)).IsSuccess);
        Assert.Equal("IRVINE", _db.InsertedContact!.Value.Values.City);
        Assert.Equal("CA", _db.InsertedContact.Value.Values.State);
        Assert.Equal(("92618", false), _db.CityLookups[^1]);

        request.ContactZip = "10001";
        request.ContactCity = "brooklyn";
        Assert.Equal(["Select one of the cities of the zip code."], Errors(await _service.CreateAsync(OpenSite, request), "ContactCity"));

        request.ContactZip = "99999";
        Assert.Equal(["Enter a valid zip code."], Errors(await _service.CreateAsync(OpenSite, request), "ContactZip"));

        request.ContactZip = null;
        request.ContactCity = "anywhere";
        Assert.True((await _service.CreateAsync(OpenSite, request)).IsSuccess);
        Assert.Equal("ANYWHERE", _db.InsertedContact!.Value.Values.City);
    }

    [Fact]
    public async Task The_contacts_of_a_locked_site_are_read_only()
    {
        var create = await _service.CreateAsync(LockedSite, Valid());
        var update = Valid();
        update.RowVersion = Version;
        var change = await _service.UpdateAsync(LockedSite, 8, update);
        var delete = await _service.DeleteAsync(LockedSite, 8);

        Assert.All(new[] { create.Error, change.Error, delete.Error }, error =>
        {
            Assert.Equal("site.locked", error.Code);
            Assert.Equal(ErrorType.Conflict, error.Type);
        });
        Assert.Null(_db.InsertedContact);
        Assert.Null(_db.DeletedContact);
        Assert.True((await _service.GetAllAsync(LockedSite)).IsSuccess);
    }

    [Fact]
    public async Task An_update_needs_the_row_version_and_reports_a_concurrent_change()
    {
        var request = Valid();
        Assert.Equal("record.row_version_required", (await _service.UpdateAsync(OpenSite, 7, request)).Error.Code);

        request.RowVersion = Version;
        _db.ContactException = new ConcurrencyConflictException("changed");
        Assert.Equal("record.concurrency_conflict", (await _service.UpdateAsync(OpenSite, 7, request)).Error.Code);

        _db.ContactException = null;
        Assert.True((await _service.UpdateAsync(OpenSite, 7, request)).IsSuccess);
        Assert.Equal(Version, _db.UpdatedContact!.Value.RowVersion);
        Assert.Equal("record.not_found", (await _service.UpdateAsync(OpenSite, 99, request)).Error.Code);
    }

    [Fact]
    public async Task A_contact_used_elsewhere_is_not_deleted()
    {
        _db.ContactException = new ReferenceConstraintException("in use");
        var refused = await _service.DeleteAsync(OpenSite, 7);
        Assert.Equal("site_contact.in_use", refused.Error.Code);

        _db.ContactException = null;
        Assert.True((await _service.DeleteAsync(OpenSite, 7)).IsSuccess);
        Assert.Equal((OpenSite, 7), _db.DeletedContact);
        Assert.Equal("record.not_found", (await _service.DeleteAsync(404, 7)).Error.Code);
    }
}
