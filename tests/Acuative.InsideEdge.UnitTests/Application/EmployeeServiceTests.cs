using Acuative.InsideEdge.Application;
using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Identity.Models;
using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using Acuative.InsideEdge.Application.Setup.Employees.Services;
using Acuative.InsideEdge.Application.Setup.Employees.Validators;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Employees.Queries;
using Acuative.InsideEdge.SharedKernel.Results;
using Microsoft.Extensions.Logging.Abstractions;

namespace Acuative.InsideEdge.UnitTests.Application;

/// <summary>The legacy rules of the Employee form (EmployeeProfile ValidateEmployee, SaveAll and CreatePasswordAndEmail).</summary>
public sealed class EmployeeServiceTests
{
    private readonly EmployeeFakeDb _db = new();
    private readonly EmployeeFakeAddresses _addresses = new();
    private readonly EmployeeFakePermissions _permissions = new();
    private readonly EmployeeFakeAccounts _accounts = new();
    private readonly EmployeeRecordingEmailSender _mail = new();
    private readonly MultiUnitOfWork _unitOfWork = new();
    private readonly EmployeeService _service;

    public EmployeeServiceTests()
    {
        DependencyInjection.ConfigureValidation();
        _service = new EmployeeService(
            _unitOfWork, _db, _db, new EmployeeFakeZones(), _addresses, new CreateEmployeeRequestValidator(), new UpdateEmployeeRequestValidator(),
            _permissions, new FakeCurrentUser(42), _accounts, new EmployeeFixedPasswordGenerator(), new FakePasswordCipher(), _mail,
            NullLogger<EmployeeService>.Instance);
    }

    private static CreateEmployeeRequest NewAccountant() => new()
    {
        LastName = "  doe ",
        FirstName = "jane",
        EmployeeTypeCode = "acc",
        EmploymentTypeCode = "rft",
        OfficeCode = "fs",
        Company = "acme",
        Address1 = "1 main st",
        Country = "us",
        State = "ca",
        City = "irvine",
        Zip = "92618-1234",
        Email = "jane@acuative.com",
        LanId = "jdoe2",
        HireDate = new DateTime(2026, 12, 1)
    };

    private static UpdateEmployeeRequest Unchanged()
    {
        var stored = EmployeeFakeDb.StoredTechnician();
        return new UpdateEmployeeRequest
        {
            LastName = stored.LastName,
            FirstName = stored.FirstName,
            EmployeeTypeCode = stored.EmployeeTypeCode,
            EmploymentTypeCode = stored.EmploymentTypeCode,
            OfficeCode = stored.OfficeCode,
            Region = stored.Region,
            DispatchZone = stored.DispatchZone,
            Company = stored.Company,
            Address1 = stored.Address1,
            Country = stored.Country,
            State = stored.State,
            City = stored.City,
            Zip = stored.Zip,
            Email = stored.Email,
            LanId = stored.LanId,
            HireDate = stored.HireDate,
            ActiveIndicator = stored.ActiveIndicator,
            ConsultantIndicator = stored.ConsultantIndicator,
            GpsSourceCode = stored.GpsSourceCode,
            RowVersion = EmployeeFakeDb.Version
        };
    }

    private static string[] Errors<T>(Result<T> result, string field)
    {
        Assert.True(result.IsFailure, "Expected a validation failure.");
        Assert.Equal("validation.failed", result.Error.Code);
        return result.Error.ValidationErrors!.GetValueOrDefault(field) ?? [];
    }

    private static string Describe<T>(Result<T> result) =>
        result.IsFailure
            ? result.Error.Code + ": " + string.Join(" ", result.Error.ValidationErrors?.Select(e => e.Key + "=" + string.Join("|", e.Value)) ?? [result.Error.Message])
            : "ok";

    [Fact]
    public async Task Required_fields_are_reported_with_the_legacy_captions()
    {
        var result = await _service.CreateAsync(new CreateEmployeeRequest { LastName = " " });

        Assert.Equal(["Last Name is required."], Errors(result, "LastName"));
        Assert.Equal(["First Name is required."], Errors(result, "FirstName"));
        Assert.Equal(["Employee Type is required."], Errors(result, "EmployeeTypeCode"));
        Assert.Equal(["Employment Type is required."], Errors(result, "EmploymentTypeCode"));
        Assert.Equal(["Office is required."], Errors(result, "OfficeCode"));
        Assert.Equal(["Country is required."], Errors(result, "Country"));
        Assert.Equal(["Hire Date is required."], Errors(result, "HireDate"));
        Assert.Empty(_db.Saved);
    }

    [Fact]
    public async Task A_new_employee_is_saved_upper_case_with_the_legacy_defaults_and_gets_a_mailed_temporary_password()
    {
        _accounts.ActiveEmails[9001] = " jane@acuative.com ";

        var result = await _service.CreateAsync(NewAccountant());

        Assert.True(result.IsSuccess, Describe(result));
        var saved = Assert.Single(_db.Saved);
        Assert.Null(saved.EmployeeId);
        Assert.Equal("DOE", saved.LastName);
        Assert.Equal("JANE", saved.FirstName);
        Assert.Equal("ACC", saved.EmployeeTypeCode);
        Assert.Equal("RFT", saved.EmploymentTypeCode);
        Assert.Equal("ACME", saved.Company);
        Assert.Equal("1 MAIN ST", saved.Address1);
        Assert.Equal("IRVINE", saved.City);
        Assert.Equal("CA", saved.State);
        Assert.Equal("926181234", saved.Zip);
        Assert.Equal("US", saved.Country);
        Assert.Equal("JDOE2", saved.LanId);
        Assert.Equal("Y", saved.ActiveIndicator);
        Assert.Equal("N", saved.ConsultantIndicator);
        Assert.Equal("N", saved.ShipToHoldIndicator);
        Assert.Equal(EmployeeRules.NoGpsSource, saved.GpsSourceCode);
        Assert.Null(saved.ReasonCode);

        Assert.Equal(9001, result.Value.Employee.EmployeeId);
        Assert.Equal(5000, result.Value.WarehouseId);
        Assert.Equal("jane@acuative.com", result.Value.PasswordEmailedTo);
        Assert.Null(result.Value.PasswordNotice);
        var update = Assert.Single(_accounts.PasswordUpdates);
        Assert.Equal(LegacyPasswordUpdate.ForgotPassword, update.Update);
        Assert.Equal("enc:TEMP-PW-1", update.Cipher);
        Assert.Equal("ww", update.Lifetime.DatePart);
        var mail = Assert.Single(_mail.Sent);
        Assert.Equal("jane@acuative.com", mail.To);
        Assert.Equal(TemporaryPasswordEmail.Subject, mail.Subject);
        Assert.Contains("TEMP-PW-1", mail.Body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Without_an_email_address_no_temporary_password_is_set()
    {
        var result = await _service.CreateAsync(NewAccountant());

        Assert.True(result.IsSuccess, Describe(result));
        Assert.Null(result.Value.PasswordEmailedTo);
        Assert.Equal("No temporary password was sent: only an active employee with an email address can receive one.", result.Value.PasswordNotice);
        Assert.Empty(_accounts.PasswordUpdates);
        Assert.Empty(_mail.Sent);
    }

    [Fact]
    public async Task A_failed_password_mail_keeps_the_saved_employee()
    {
        _accounts.ActiveEmails[9001] = "jane@acuative.com";
        _mail.Failure = new InvalidOperationException("SMTP down");

        var result = await _service.CreateAsync(NewAccountant());

        Assert.True(result.IsSuccess, Describe(result));
        Assert.Single(_db.Saved);
        Assert.Equal("The temporary password was set, but the email could not be sent. Try again.", result.Value.PasswordNotice);
    }

    [Theory]
    [InlineData("ACC", "N", "FT", false)]
    [InlineData("ACC", "Y", "CFT", true)]
    [InlineData("TECH", "Y", "FD", true)]
    [InlineData("TECH", "N", "CFT", false)]
    [InlineData("TECH", "N", "FT", true)]
    [InlineData("RA", "N", "RFT", true)]
    public async Task The_employment_type_fits_the_employee_type_and_the_consultant_setting(string type, string consultant, string employment, bool fits)
    {
        var request = NewAccountant();
        request.EmployeeTypeCode = type;
        request.ConsultantIndicator = consultant;
        request.EmploymentTypeCode = employment;
        request.Region = 10;
        request.DispatchZone = 1;

        var result = await _service.CreateAsync(request);

        if (fits)
        {
            Assert.True(result.IsSuccess, Describe(result));
        }
        else
        {
            Assert.Equal(["Select an employment type that fits the employee type and the Consultant setting."], Errors(result, "EmploymentTypeCode"));
        }
    }

    [Fact]
    public async Task A_technician_needs_a_region_and_a_dispatch_zone()
    {
        var request = NewAccountant();
        request.EmployeeTypeCode = "TECH";
        request.EmploymentTypeCode = "FT";

        var result = await _service.CreateAsync(request);

        Assert.Equal(["Region is required."], Errors(result, "Region"));
        Assert.Equal(["Dispatch Zone is required."], Errors(result, "DispatchZone"));
    }

    [Fact]
    public async Task Lookup_codes_must_be_active()
    {
        var request = NewAccountant();
        request.TitleCode = "XYZ";
        request.DepartmentId = "NOPE";
        request.OfficeCode = "ZZ";
        request.Region = 99;
        request.ReportsTo = 555;
        request.State = "TX";
        request.Country = "ZZ";

        var result = await _service.CreateAsync(request);

        Assert.Equal(["Select a value from the list."], Errors(result, "TitleCode"));
        Assert.Equal(["Select a value from the list."], Errors(result, "DepartmentId"));
        Assert.Equal(["Select a value from the list."], Errors(result, "OfficeCode"));
        Assert.Equal(["Select a value from the list."], Errors(result, "Region"));
        Assert.Equal(["Select a value from the list."], Errors(result, "ReportsTo"));
        Assert.Equal(["The country does not exist or is not active."], Errors(result, "Country"));
    }

    [Fact]
    public async Task The_zip_fills_the_mask_of_the_country_and_a_state_belongs_to_it()
    {
        var request = NewAccountant();
        request.Zip = "9261";
        request.State = "TX";

        var result = await _service.CreateAsync(request);

        Assert.Equal(["Enter a valid zip code. The format for this country is 00000-9999."], Errors(result, "Zip"));
        Assert.Equal(["Select a value from the list."], Errors(result, "State"));
    }

    [Fact]
    public async Task The_LAN_ID_cannot_be_used_by_another_active_employee_nor_contain_special_characters()
    {
        _db.LanIds["JDOE2"] = new EmployeeReportsToOption(55, "SMITH, JOHN", null);
        var result = await _service.CreateAsync(NewAccountant());
        Assert.Equal(["LAN ID JDOE2 is already used by the active employee 55 - SMITH, JOHN."], Errors(result, "LanId"));

        var request = NewAccountant();
        request.LanId = "jdoe@acuative";
        request.LastName = "DOE <JR>";
        var invalid = await _service.CreateAsync(request);
        Assert.Equal(["The LAN ID can contain letters, digits, spaces, hyphens (-), periods (.) and underscores (_) only."], Errors(invalid, "LanId"));
        Assert.Equal(["Do not use the characters < or >."], Errors(invalid, "LastName"));
    }

    [Fact]
    public async Task A_second_employee_with_the_same_name_needs_a_confirmation()
    {
        _db.Names.Add(("DOE", "JANE"));

        var result = await _service.CreateAsync(NewAccountant());

        Assert.True(result.IsFailure);
        Assert.Equal(EmployeeService.SameNameCode, result.Error.Code);
        Assert.Equal(ErrorType.Conflict, result.Error.Type);
        Assert.Contains("JANE DOE", result.Error.Message, StringComparison.Ordinal);
        Assert.Empty(_db.Saved);

        var confirmed = NewAccountant();
        confirmed.AllowSameName = true;
        Assert.True((await _service.CreateAsync(confirmed)).IsSuccess);
        Assert.Single(_db.Saved);
    }

    [Fact]
    public async Task The_term_date_is_not_before_the_hire_date_and_dates_fit_smalldatetime()
    {
        var request = NewAccountant();
        request.ActiveIndicator = "N";
        request.TermDate = new DateTime(2026, 11, 30);
        var result = await _service.CreateAsync(request);
        Assert.Equal(["The Term Date cannot be earlier than the Hire Date."], Errors(result, "TermDate"));

        request.HireDate = new DateTime(1850, 1, 1);
        var range = await _service.CreateAsync(request);
        Assert.Equal(["Enter a date from 01/01/1900 to 06/06/2079."], Errors(range, "HireDate"));
    }

    [Fact]
    public async Task Email_lists_are_comma_separated_and_the_payroll_email_only_counts_when_the_employment_type_shows_it()
    {
        var request = NewAccountant();
        request.Email = "jane@acuative.com, not-an-address";
        request.PayrollEmail = "also bad";
        var result = await _service.CreateAsync(request);
        Assert.Equal(["Enter valid email addresses separated by commas."], Errors(result, "Email"));
        Assert.Empty(Errors(result, "PayrollEmail"));

        var hidden = NewAccountant();
        hidden.PayrollEmail = "pay@acuative.com";
        Assert.True((await _service.CreateAsync(hidden)).IsSuccess);
        Assert.Null(_db.Saved[^1].PayrollEmail);

        var tierTwo = NewAccountant();
        tierTwo.EmployeeTypeCode = "TECH";
        tierTwo.ConsultantIndicator = "Y";
        tierTwo.EmploymentTypeCode = "FT2";
        tierTwo.Region = 10;
        tierTwo.DispatchZone = 1;
        tierTwo.PayrollEmail = "pay@acuative.com";
        tierTwo.AllowSameName = true;
        var shown = await _service.CreateAsync(tierTwo);
        Assert.True(shown.IsSuccess, Describe(shown));
        Assert.Equal("pay@acuative.com", _db.Saved[^1].PayrollEmail);
    }

    [Fact]
    public async Task Vehicle_is_a_GPS_source_only_with_an_assigned_truck()
    {
        var request = NewAccountant();
        request.GpsSourceCode = "V";

        var result = await _service.CreateAsync(request);

        Assert.Equal(["Vehicle can be the GPS source only of an employee with an assigned truck."], Errors(result, "GpsSourceCode"));
    }

    [Fact]
    public async Task A_change_of_a_tracked_field_needs_a_reason_code()
    {
        var request = Unchanged();
        request.EmployeeTypeCode = "ACC";
        request.EmploymentTypeCode = "RFT";
        request.Region = null;
        request.DispatchZone = null;

        var missing = await _service.UpdateAsync(7, request);
        Assert.Equal(["Select a Reason Code: Employee Type, Employment Type changed."], Errors(missing, "ReasonCode"));

        request.ReasonCode = "term";
        var noComments = await _service.UpdateAsync(7, request);
        Assert.Equal(["The selected Reason Code requires Reason Comments."], Errors(noComments, "ReasonComments"));

        request.ReasonCode = "jr";
        request.ReasonComments = " moved to accounting ";
        var saved = await _service.UpdateAsync(7, request);
        Assert.True(saved.IsSuccess, Describe(saved));
        var values = Assert.Single(_db.Saved);
        Assert.Equal("JR", values.ReasonCode);
        Assert.Equal("moved to accounting", values.ReasonComments);
        Assert.Equal(7, values.EmployeeId);
        Assert.Equal(EmployeeFakeDb.Version, values.RowVersion);
    }

    [Fact]
    public async Task Deactivating_needs_a_reason_and_records_the_term_date()
    {
        var request = Unchanged();
        request.ActiveIndicator = "N";
        request.TermDate = new DateTime(2026, 12, 9);
        request.ReasonCode = "TERM";
        request.ReasonComments = "Left the company";

        var result = await _service.UpdateAsync(7, request);

        Assert.True(result.IsSuccess, Describe(result));
        var values = Assert.Single(_db.Saved);
        Assert.Equal("N", values.ActiveIndicator);
        Assert.Equal(new DateTime(2026, 12, 9), values.TermDate);
        Assert.Equal("TERM", values.ReasonCode);
    }

    [Fact]
    public async Task Without_a_tracked_change_the_reason_is_ignored_and_the_read_only_values_are_kept()
    {
        var request = Unchanged();
        request.Comments = "new comment";
        request.ReasonCode = "JR";

        var result = await _service.UpdateAsync(7, request);

        Assert.True(result.IsSuccess, Describe(result));
        var values = Assert.Single(_db.Saved);
        Assert.Null(values.ReasonCode);
        Assert.Equal("Y", values.ShipToHoldIndicator);
        Assert.Equal(600, values.WarehouseId);
        Assert.Equal("pay@acuative.com", values.PayrollEmail);
        Assert.Equal("new comment", values.Comments);
    }

    [Fact]
    public async Task The_address_stays_as_stored_without_the_address_field_level_permission()
    {
        _permissions.Operations.Add(new OperationPermission(47, 37, LegacyMenus.Employee, LegacyMenus.EmployeeAddressOperation, PermissionLevel.View));
        var request = Unchanged();
        request.City = "BOSTON";
        request.State = "NY";
        request.Zip = "02108";

        var result = await _service.UpdateAsync(7, request);

        Assert.True(result.IsSuccess, Describe(result));
        var values = Assert.Single(_db.Saved);
        Assert.Equal("IRVINE", values.City);
        Assert.Equal("CA", values.State);
        Assert.Equal("926181234", values.Zip);
        Assert.Equal("View", (await _service.GetOptionsAsync()).AddressPermission);
    }

    [Fact]
    public async Task Without_an_operation_row_the_address_follows_the_form_level()
    {
        Assert.Equal("Update", (await _service.GetOptionsAsync()).AddressPermission);

        _permissions.FormLevel = PermissionLevel.View;
        _permissions.Operations.Add(new OperationPermission(47, 37, LegacyMenus.Employee, LegacyMenus.EmployeeAddressOperation, PermissionLevel.Update));
        Assert.Equal("View", (await _service.GetOptionsAsync()).AddressPermission);
    }

    [Fact]
    public async Task Stored_codes_that_are_no_longer_active_are_kept_when_they_do_not_change()
    {
        _db.Employees[7].TitleCode = "OLD";
        var request = Unchanged();
        request.TitleCode = "OLD";
        Assert.True((await _service.UpdateAsync(7, request)).IsSuccess);

        request.TitleCode = "XYZ";
        Assert.Equal(["Select a value from the list."], Errors(await _service.UpdateAsync(7, request), "TitleCode"));
    }

    [Fact]
    public async Task An_update_needs_the_row_version_an_existing_employee_and_reports_concurrency()
    {
        var request = Unchanged();
        request.RowVersion = null;
        Assert.Equal("record.row_version_required", (await _service.UpdateAsync(7, request)).Error.Code);

        Assert.Equal("record.not_found", (await _service.UpdateAsync(404, Unchanged())).Error.Code);

        _db.SaveException = EmployeeFailures.Concurrency();
        Assert.Equal("record.concurrency_conflict", (await _service.UpdateAsync(7, Unchanged())).Error.Code);
    }

    [Fact]
    public async Task The_search_is_checked_and_paged_on_the_server()
    {
        var invalid = await _service.SearchAsync(new EmployeeSearchRequest { EmployeeId = 0, SortBy = "password" });
        Assert.Equal(["Enter a valid Employee ID."], Errors(invalid, "EmployeeId"));
        Assert.Equal(["Sort by one of the columns of the employee list."], Errors(invalid, "SortBy"));
        Assert.Null(_db.LastSearch);

        var result = await _service.SearchAsync(new EmployeeSearchRequest { LastName = " smi ", SortBy = "LASTNAME", Descending = true, Page = 0, PageSize = 5000 });

        Assert.True(result.IsSuccess);
        var search = _db.LastSearch!.Value;
        Assert.Equal("smi", search.Filter.LastName);
        Assert.Equal("lastName", search.SortBy);
        Assert.True(search.Descending);
        Assert.Equal(1, search.Page);
        Assert.Equal(EmployeeService.MaxPageSize, search.PageSize);
    }

    [Fact]
    public async Task Reports_to_searches_by_id_or_by_last_and_first_name()
    {
        await _service.SearchReportsToAsync("100");
        var byId = _db.LastReportsToSearch!.Value;
        Assert.Equal(100, byId.EmployeeId);
        Assert.Null(byId.Last);

        await _service.SearchReportsToAsync(" smith, jo ");
        var byName = _db.LastReportsToSearch!.Value;
        Assert.Null(byName.EmployeeId);
        Assert.Equal("smith", byName.Last);
        Assert.Equal("jo", byName.First);
    }

    [Fact]
    public async Task History_and_details_need_an_existing_employee()
    {
        Assert.Equal("record.not_found", (await _service.GetHistoryAsync(404)).Error.Code);
        Assert.Equal("record.not_found", (await _service.GetAsync(404)).Error.Code);
        Assert.True((await _service.GetHistoryAsync(7)).IsSuccess);
        Assert.Equal("DOE", (await _service.GetAsync(7)).Value.LastName);
    }

    [Fact]
    public void The_rules_of_the_legacy_text_boxes()
    {
        Assert.True(EmployeeRules.IsLanId("J.DOE_2-X"));
        Assert.False(EmployeeRules.IsLanId("ACUATIVE\\JDOE"));
        Assert.True(EmployeeRules.IsPayrollId("AB 12"));
        Assert.False(EmployeeRules.IsPayrollId("AB-12"));
        Assert.False(EmployeeRules.HasNoAngleBrackets("<B>"));
        Assert.True(EmployeeRules.IsInDateRange(new DateTime(2079, 6, 6)));
        Assert.False(EmployeeRules.IsInDateRange(new DateTime(2079, 6, 7)));
    }

    [Fact]
    public void The_tracked_changes_compare_dates_by_day()
    {
        var stored = EmployeeFakeDb.StoredTechnician();
        var same = new EmployeeSaveValues
        {
            EmployeeTypeCode = "TECH ",
            EmploymentTypeCode = "ft",
            HireDate = stored.HireDate!.Value.AddHours(5),
            ActiveIndicator = "Y",
            ConsultantIndicator = "N"
        };
        Assert.Empty(EmployeeRules.ChangesNeedingReason(stored, same));

        var changed = same with { ActiveIndicator = "N", TermDate = new DateTime(2026, 12, 9), ConsultantIndicator = "Y" };
        Assert.Equal(new[] { "Term Date", "Consultant", "Active" }, EmployeeRules.ChangesNeedingReason(stored, changed).ToArray());
    }

    [Fact]
    public void The_save_procedure_message_gives_the_new_employee_and_warehouse()
    {
        var outcome = EmployeeQueries.ParseNewEmployee(
            "Because this is a new employee the program has automatically created warehouse id for this individual.\nWarehouse Id:  700- DOE  JANE<9001<700");

        Assert.Equal(new EmployeeSaveOutcome(9001, 700), outcome);
        Assert.Throws<InvalidOperationException>(() => EmployeeQueries.ParseNewEmployee("Employee record saved.:7"));
        Assert.Equal("20261209 15:30", EmployeeQueries.SqlDate(new DateTime(2026, 12, 9, 15, 30, 0)));
        Assert.Null(EmployeeQueries.SqlDate(null));
    }
}
