using Acuative.InsideEdge.Application.Setup.Administration.Contracts;
using Acuative.InsideEdge.Application.Setup.Administration.Services;
using Acuative.InsideEdge.Application.Setup.Administration.Validators;
using Acuative.InsideEdge.Application.Setup.Clients.Contracts;
using Acuative.InsideEdge.Application.Setup.Clients.Services;
using Acuative.InsideEdge.Application.Setup.Clients.Validators;
using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using Acuative.InsideEdge.Application.Setup.Employees.Services;
using Acuative.InsideEdge.Application.Setup.Employees.Validators;
using Acuative.InsideEdge.Application.Setup.Geography.Contracts;
using Acuative.InsideEdge.Application.Setup.Geography.Services;
using Acuative.InsideEdge.Application.Setup.Geography.Validators;
using Acuative.InsideEdge.Application.Setup.Payroll.Contracts;
using Acuative.InsideEdge.Application.Setup.Payroll.Services;
using Acuative.InsideEdge.Application.Setup.Payroll.Validators;
using Acuative.InsideEdge.Application.Setup.Scheduling.Contracts;
using Acuative.InsideEdge.Application.Setup.Scheduling.Services;
using Acuative.InsideEdge.Application.Setup.Scheduling.Validators;
using Acuative.InsideEdge.Application.Setup.Shipping.Contracts;
using Acuative.InsideEdge.Application.Setup.Shipping.Services;
using Acuative.InsideEdge.Application.Setup.Shipping.Validators;
using Acuative.InsideEdge.Domain.Setup.Administration;
using Acuative.InsideEdge.Domain.Setup.Clients;
using Acuative.InsideEdge.Domain.Setup.Employees;
using Acuative.InsideEdge.Domain.Setup.Geography;
using Acuative.InsideEdge.Domain.Setup.Payroll;
using Acuative.InsideEdge.Domain.Setup.Scheduling;
using Acuative.InsideEdge.Domain.Setup.Shipping;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.UnitTests.Application;

/// <summary>
/// The legacy grid rules through the generic setup services, end to end with an in-memory unit of work: what is stored,
/// and the legacy checks (5017, 5020, 5023, 5026, 5032, 8014, required columns and combo lists).
/// </summary>
public sealed class LegacyMaintainServiceTests
{
    private static readonly byte[] Version = [1, 2, 3, 4, 5, 6, 7, 8];
    private readonly SetupTableUnitOfWork _unitOfWork = new();
    private readonly LegacyBusinessDataFake _store = new();

    public LegacyMaintainServiceTests()
    {
        _unitOfWork.Keys[typeof(EmpType)] = [nameof(EmpType.EmpTypeCd)];
        _unitOfWork.Keys[typeof(ConfirmedApptmt)] = [nameof(ConfirmedApptmt.ConfirmedApptmtInd)];
        _unitOfWork.Keys[typeof(ClientAcctType)] = [nameof(ClientAcctType.AcctTypeCd)];
        _unitOfWork.Keys[typeof(Office)] = [nameof(Office.OfficeCd)];
        _unitOfWork.Keys[typeof(Period)] = [nameof(Period.PeriodMo), nameof(Period.PeriodYr)];
        _unitOfWork.Keys[typeof(PayrollSchedule)] = [nameof(PayrollSchedule.StartDt), nameof(PayrollSchedule.EndDt)];
        _unitOfWork.Keys[typeof(ShipCarrier)] = [nameof(ShipCarrier.CarrierCd)];
        _unitOfWork.Keys[typeof(Email)] = [nameof(Email.EmailId)];
        _unitOfWork.Keys[typeof(State)] = [nameof(State.StateCode)];
        _unitOfWork.Keys[typeof(Country)] = [nameof(Country.CountryCode)];
        _unitOfWork.Keys[typeof(ContractCoverage)] = [nameof(ContractCoverage.ContractCoverCd)];
    }

    [Fact]
    public async Task A_new_code_is_stored_upper_case_with_its_flags()
    {
        var service = new EmpTypeService(_unitOfWork, new EmptyReadRepository<EmpType>(), new CreateEmpTypeRequestValidator(), new UpdateEmpTypeRequestValidator());

        await service.CreateAsync(new CreateEmpTypeRequest { EmpTypeCd = "tech", EmpTypeDesc = "Field tech", ActiveInd = "Y", ZoneReqInd = "n" });

        var saved = Assert.Single(_unitOfWork.Set<EmpType>().Items);
        Assert.Equal(("TECH", "FIELD TECH", "N", "N"), (saved.EmpTypeCd, saved.EmpTypeDesc, saved.ZoneReqInd, saved.DispatchZoneReqInd));
        Assert.Equal(1, _unitOfWork.Saves);
    }

    [Fact]
    public async Task An_update_keeps_the_stored_case_of_untouched_text()
    {
        _unitOfWork.Set<EmpType>().Items.Add(new EmpType { EmpTypeCd = "TECH", EmpTypeDesc = "Mixed Case", ActiveInd = "Y", ZoneReqInd = "N", DispatchZoneReqInd = "N" });
        var service = new EmpTypeService(_unitOfWork, new EmptyReadRepository<EmpType>(), new CreateEmpTypeRequestValidator(), new UpdateEmpTypeRequestValidator());

        await service.UpdateAsync(["TECH"], new UpdateEmpTypeRequest { EmpTypeDesc = "Mixed Case", ActiveInd = "N", ZoneReqInd = "Y", RowVersion = Version });

        var saved = _unitOfWork.Set<EmpType>().Items[0];
        Assert.Equal(("Mixed Case", "N", "Y"), (saved.EmpTypeDesc, saved.ActiveInd, saved.ZoneReqInd));
    }

    [Theory]
    [InlineData("25:00:00")]
    [InlineData("8 AM")]
    [InlineData("12:60:00")]
    public async Task An_appointment_due_time_must_be_a_time(string dueTime)
    {
        var service = new ConfirmedApptmtService(_unitOfWork, new EmptyReadRepository<ConfirmedApptmt>(), new CreateConfirmedApptmtRequestValidator(), new UpdateConfirmedApptmtRequestValidator());

        var result = await service.CreateAsync(new CreateConfirmedApptmtRequest { ConfirmedApptmtInd = "A", ConfirmedApptmtDesc = "AM", ActiveInd = "Y", DueTime = dueTime });

        Assert.Equal(["Please Enter Valid Time."], Messages(result.Error, nameof(CreateConfirmedApptmtRequest.DueTime)));
        Assert.Empty(_unitOfWork.Set<ConfirmedApptmt>().Items);
    }

    [Theory]
    [InlineData("00:00:00")]
    [InlineData("08:30:00")]
    [InlineData("23:59:59")]
    public async Task A_valid_due_time_is_saved(string dueTime)
    {
        var service = new ConfirmedApptmtService(_unitOfWork, new EmptyReadRepository<ConfirmedApptmt>(), new CreateConfirmedApptmtRequestValidator(), new UpdateConfirmedApptmtRequestValidator());

        await service.CreateAsync(new CreateConfirmedApptmtRequest { ConfirmedApptmtInd = "A", ConfirmedApptmtDesc = "AM", ActiveInd = "Y", DueTime = dueTime });

        Assert.Equal(dueTime, Assert.Single(_unitOfWork.Set<ConfirmedApptmt>().Items).DueTime);
    }

    [Theory]
    [InlineData("12", false)]
    [InlineData("12A4", false)]
    [InlineData("0123", true)]
    [InlineData(null, true)]
    public async Task A_gl_account_type_code_has_four_digits(string? glCode, bool valid)
    {
        var service = new ClientAcctTypeService(_unitOfWork, new EmptyReadRepository<ClientAcctType>(), new CreateClientAcctTypeRequestValidator(), new UpdateClientAcctTypeRequestValidator());

        var result = await service.CreateAsync(new CreateClientAcctTypeRequest { AcctTypeCd = "A", AcctTypeDesc = "ACCOUNT", ActiveInd = "Y", GlAcctTypeCd = glCode });

        Assert.Equal(valid ? [] : ["Enter a four-digit GL Acct Type Cd."], Messages(result.Error, nameof(CreateClientAcctTypeRequest.GlAcctTypeCd)));
    }

    [Fact]
    public async Task An_office_gl_code_and_location_are_digits_only()
    {
        var service = new OfficeService(_unitOfWork, new EmptyReadRepository<Office>(), new CreateOfficeRequestValidator(), new UpdateOfficeRequestValidator());

        var result = await service.CreateAsync(new CreateOfficeRequest { OfficeCd = "DAL", OfficeDesc = "DALLAS", OfficeLocation = -5, GlDeptCd = "1A", ActiveInd = "Y" });

        Assert.Equal(["Enter a number between 0 and 32767."], Messages(result.Error, nameof(CreateOfficeRequest.OfficeLocation)));
        var digits = await service.CreateAsync(new CreateOfficeRequest { OfficeCd = "DAL", OfficeDesc = "DALLAS", OfficeLocation = 5, GlDeptCd = "1A", ActiveInd = "Y" });
        Assert.Equal(["Use digits only."], Messages(digits.Error, nameof(CreateOfficeRequest.GlDeptCd)));
    }

    [Fact]
    public async Task A_billing_period_cannot_end_before_it_starts()
    {
        var service = new PeriodService(_store, _unitOfWork, new EmptyReadRepository<Period>(), new CreatePeriodRequestValidator(), new UpdatePeriodRequestValidator());

        var result = await service.CreateAsync(new CreatePeriodRequest { PeriodMo = 2, PeriodYr = 2024, StartDt = new DateTime(2024, 2, 29), EndDt = new DateTime(2024, 2, 1), ClosedInd = "N" });

        Assert.Equal(["End Date should be greater than Start Date."], Messages(result.Error, nameof(CreatePeriodRequest.EndDt)));
    }

    [Fact]
    public async Task A_payroll_schedule_keeps_its_pay_date_on_update()
    {
        var start = new DateTime(2024, 1, 1);
        var end = new DateTime(2024, 1, 14);
        _unitOfWork.Set<PayrollSchedule>().Items.Add(new PayrollSchedule { StartDt = start, EndDt = end, PayDt = new DateTime(2024, 1, 19), PayrollNum = 1, W2Year = 2024, ClosedInd = "N" });
        var service = new PayrollScheduleService(_unitOfWork, new EmptyReadRepository<PayrollSchedule>(), new CreatePayrollScheduleRequestValidator(), new UpdatePayrollScheduleRequestValidator());

        await service.UpdateAsync([start, end], new UpdatePayrollScheduleRequest { PayDt = new DateTime(2030, 1, 1), PayrollNum = 2, W2Year = 2024, ClosedInd = "Y", RowVersion = Version });

        var saved = _unitOfWork.Set<PayrollSchedule>().Items[0];
        Assert.Equal((new DateTime(2024, 1, 19), (byte)2, "Y"), (saved.PayDt, saved.PayrollNum, saved.ClosedInd));
    }

    [Fact]
    public async Task A_payroll_schedule_cannot_end_before_it_starts_and_its_number_fits_a_tinyint()
    {
        var service = new PayrollScheduleService(_unitOfWork, new EmptyReadRepository<PayrollSchedule>(), new CreatePayrollScheduleRequestValidator(), new UpdatePayrollScheduleRequestValidator());

        var result = await service.CreateAsync(new CreatePayrollScheduleRequest
        {
            StartDt = new DateTime(2024, 1, 14), EndDt = new DateTime(2024, 1, 1), PayDt = new DateTime(2024, 1, 19), PayrollNum = 128, W2Year = 2024, ClosedInd = "N"
        });

        Assert.Equal(["Enter a number between 0 and 127."], Messages(result.Error, nameof(CreatePayrollScheduleRequest.PayrollNum)));
        var dates = await service.CreateAsync(new CreatePayrollScheduleRequest
        {
            StartDt = new DateTime(2024, 1, 14), EndDt = new DateTime(2024, 1, 1), PayDt = new DateTime(2024, 1, 19), PayrollNum = 1, W2Year = 2024, ClosedInd = "N"
        });
        Assert.Equal(["End Date should be greater than Start Date."], Messages(dates.Error, nameof(CreatePayrollScheduleRequest.EndDt)));
    }

    [Theory]
    [InlineData("www.ups.com", true)]
    [InlineData("https://fedex.com", true)]
    [InlineData("not a url", false)]
    [InlineData("ftp://ups.com", false)]
    [InlineData("localhost", false)]
    public async Task A_carrier_web_address_must_be_a_url(string address, bool valid)
    {
        var service = new ShipCarrierService(_unitOfWork, new EmptyReadRepository<ShipCarrier>(), new CreateShipCarrierRequestValidator(), new UpdateShipCarrierRequestValidator());

        var result = await service.CreateAsync(new CreateShipCarrierRequest { CarrierCd = "UPS", CarrierDesc = "UPS", ActiveInd = "Y", CarrierWebAddr = address });

        Assert.Equal(valid ? [] : ["Enter a valid web address."], Messages(result.Error, nameof(CreateShipCarrierRequest.CarrierWebAddr)));
    }

    [Fact]
    public async Task Email_addresses_are_checked_one_by_one()
    {
        var service = new EmailService(_unitOfWork, new EmptyReadRepository<Email>(), new CreateEmailRequestValidator(), new UpdateEmailRequestValidator());

        var result = await service.CreateAsync(new CreateEmailRequest
        {
            EmailResourceName = "WELCOME", EmailFrom = "it@acuative.com", EmailTo = "ops@acuative.com;not-an-address", EmailCc = "bad", EmailBody = "Hello", ActiveInd = "Y"
        });

        Assert.Equal(["Invalid email address: not-an-address."], Messages(result.Error, nameof(CreateEmailRequest.EmailTo)));
        Assert.Equal(["Invalid email address: bad."], Messages(result.Error, nameof(CreateEmailRequest.EmailCc)));
        Assert.Empty(Messages(result.Error, nameof(CreateEmailRequest.EmailFrom)));
    }

    [Fact]
    public async Task An_email_body_keeps_the_legacy_limit()
    {
        var service = new EmailService(_unitOfWork, new EmptyReadRepository<Email>(), new CreateEmailRequestValidator(), new UpdateEmailRequestValidator());

        var result = await service.CreateAsync(new CreateEmailRequest
        {
            EmailResourceName = "WELCOME", EmailFrom = "it@acuative.com", EmailTo = "ops@acuative.com", EmailBody = new string('x', 5001), ActiveInd = "Y"
        });

        Assert.Equal(["Use at most 5000 characters."], Messages(result.Error, nameof(CreateEmailRequest.EmailBody)));
    }

    [Fact]
    public async Task A_state_needs_an_active_country_and_a_zone()
    {
        _unitOfWork.Set<Country>().Items.Add(new Country { CountryCode = "USA", CountryName = "UNITED STATES", ActiveInd = "Y" });
        _unitOfWork.Set<Country>().Items.Add(new Country { CountryCode = "OLD", CountryName = "OLD COUNTRY", ActiveInd = "N" });
        var service = new StateService(_unitOfWork, new EmptyReadRepository<State>(), new CreateStateRequestValidator(), new UpdateStateRequestValidator());

        var inactive = await service.CreateAsync(NewState("OLD", zone: 3));
        var noZone = await service.CreateAsync(NewState("USA", zone: null));
        await service.CreateAsync(NewState("USA", zone: 3));

        Assert.Equal(["The country does not exist or is not active."], Messages(inactive.Error, nameof(CreateStateRequest.Country)));
        Assert.Equal(["Zone is required."], Messages(noZone.Error, nameof(CreateStateRequest.Zone)));
        Assert.Equal("TX", Assert.Single(_unitOfWork.Set<State>().Items).StateCode);
    }

    [Fact]
    public async Task A_state_whose_country_was_deactivated_can_still_be_edited()
    {
        _unitOfWork.Set<Country>().Items.Add(new Country { CountryCode = "OLD", CountryName = "OLD COUNTRY", ActiveInd = "N" });
        _unitOfWork.Set<State>().Items.Add(new State { StateCode = "TX", StateName = "TEXAS", Country = "OLD", Zone = 3, ActiveInd = "Y" });
        var service = new StateService(_unitOfWork, new EmptyReadRepository<State>(), new CreateStateRequestValidator(), new UpdateStateRequestValidator());

        var result = await service.UpdateAsync(["TX"], new UpdateStateRequest
        {
            StateName = "Texas", Country = "OLD", Zone = 4, ActiveInd = "Y", LatLongInd = "Y",
            TaxableServiceInd = "N", TaxableProdInd = "N", TaxableMaintInd = "N", TaxableFreightInd = "N", RowVersion = Version
        });

        Assert.NotEqual(ErrorType.Validation, result.IsFailure ? result.Error.Type : ErrorType.Failure);
        Assert.Equal(("TEXAS", (short?)4), (_unitOfWork.Set<State>().Items[0].StateName, _unitOfWork.Set<State>().Items[0].Zone));
    }

    [Fact]
    public async Task A_contract_coverage_product_indicator_comes_from_its_list()
    {
        var service = new ContractCoverageService(_store, _unitOfWork, new EmptyReadRepository<ContractCoverage>(), new CreateContractCoverageRequestValidator(), new UpdateContractCoverageRequestValidator());

        var wrong = await service.CreateAsync(new CreateContractCoverageRequest { ContractCoverCd = "GLD", ContractCoverageDesc = "GOLD", ProdInd = "Y", ActiveInd = "Y", MonitoringInd = "Y", DepotInd = "Y" });
        await service.CreateAsync(new CreateContractCoverageRequest
        {
            ContractCoverCd = "gld", ContractCoverageDesc = "Gold", ProdInd = "t", SpareDesc = "Customer Spares", ActiveInd = "Y", MonitoringInd = "Y", DepotInd = "Y"
        });

        Assert.Equal(["Select a Product Indicator from the list."], Messages(wrong.Error, nameof(CreateContractCoverageRequest.ProdInd)));
        var saved = Assert.Single(_unitOfWork.Set<ContractCoverage>().Items);
        Assert.Equal(("GLD", "GOLD", "T", "Customer Spares"), (saved.ContractCoverCd, saved.ContractCoverageDesc, saved.ProdInd, saved.SpareDesc));
    }

    [Fact]
    public async Task Ship_via_needs_a_client_with_contracts_and_one_of_its_contracts_like_message_5019()
    {
        var clients = new FakeAutomatedReportQueries();
        clients.Contracts[20] = [];
        var service = new ShipViaService(clients, _unitOfWork, new EmptyReadRepository<ShipVia>(), new CreateShipViaRequestValidator(), new UpdateShipViaRequestValidator());

        var noContracts = await service.CreateAsync(new CreateShipViaRequest { ClientId = 20, ContractCd = "ATTS001", CarrierCd = "UPS" });
        var unknownClient = await service.CreateAsync(new CreateShipViaRequest { ClientId = 99, ContractCd = "ATTS001", CarrierCd = "UPS" });
        var otherContract = await service.CreateAsync(new CreateShipViaRequest { ClientId = 19, ContractCd = "XYZ001", CarrierCd = "UPS" });
        var saved = await service.CreateAsync(new CreateShipViaRequest { ClientId = 19, ContractCd = "atts002", CarrierCd = "UPS" });

        Assert.Equal(["The client does not exist."], Messages(noContracts.Error, nameof(CreateShipViaRequest.ClientId)));
        Assert.Equal(["The client does not exist."], Messages(unknownClient.Error, nameof(CreateShipViaRequest.ClientId)));
        Assert.Equal(["Contract XYZ001 does not belong to the client."], Messages(otherContract.Error, nameof(CreateShipViaRequest.ContractCd)));
        Assert.NotEqual(ErrorType.Validation, saved.IsFailure ? saved.Error.Type : ErrorType.Failure);
        Assert.Equal(19, Assert.Single(_unitOfWork.Set<ShipVia>().Items).ClientId);
    }

    private static CreateStateRequest NewState(string country, short? zone) => new()
    {
        StateCode = "TX", StateName = "Texas", Country = country, Zone = zone, ActiveInd = "Y", LatLongInd = "Y",
        TaxableServiceInd = "N", TaxableProdInd = "N", TaxableMaintInd = "N", TaxableFreightInd = "N"
    };

    private static string[] Messages(Error? error, string field) =>
        error?.ValidationErrors is { } details && details.TryGetValue(field, out var messages) ? messages : [];
}
