using Acuative.InsideEdge.Application;
using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Setup.AutomatedReports.Contracts;
using Acuative.InsideEdge.Application.Setup.AutomatedReports.Services;
using Acuative.InsideEdge.Application.Setup.AutomatedReports.Validators;
using Acuative.InsideEdge.Application.Setup.Catalog;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.Domain.Setup.Administration;
using Acuative.InsideEdge.Domain.Setup.AutomatedReports;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.UnitTests.Application;

/// <summary>Legacy MaintainUnified rules of the Client Inventory and Client Receiving report screens.</summary>
public sealed class AutomatedReportServiceTests
{
    private static readonly byte[] Version = [0, 0, 0, 0, 0, 0, 1, 2];
    private readonly FakeAutomatedReportQueries _queries = new();
    private readonly FakeOperationPermissions _permissions = new();
    private readonly StubRepository<CcRptClientInventory> _inventoryRows = new();
    private readonly StubRepository<CcRptClientReceiving> _receivingRows = new();
    private readonly CcRptClientInventoryService _inventory;
    private readonly CcRptClientReceivingService _receiving;

    public AutomatedReportServiceTests()
    {
        DependencyInjection.ConfigureValidation();
        _inventory = new CcRptClientInventoryService(
            new StubUnitOfWork<CcRptClientInventory>(_inventoryRows), new StubReadRepository<CcRptClientInventory>(),
            new CreateCcRptClientInventoryRequestValidator(), new UpdateCcRptClientInventoryRequestValidator(),
            _queries, _permissions, new FakeCurrentUser(42));
        _receiving = new CcRptClientReceivingService(
            new StubUnitOfWork<CcRptClientReceiving>(_receivingRows), new StubReadRepository<CcRptClientReceiving>(),
            new CreateCcRptClientReceivingRequestValidator(), new UpdateCcRptClientReceivingRequestValidator(),
            _queries, _permissions, new FakeCurrentUser(42));
    }

    private static CreateCcRptClientInventoryRequest Inventory() => new()
    {
        ClientId = 19,
        ContractCd = "ATTS001",
        ToEmail = "ops@acuative.com; it@acuative.com",
        RptFreq = "d",
        RptFormat = "xls"
    };

    private static CreateCcRptClientReceivingRequest Receiving() => new()
    {
        ClientId = 19,
        ContractCd = "ATTS001",
        ToEmail = "ops@acuative.com",
        RptFreq = "W",
        RptFormat = "PDF"
    };

    private void AllowMultipleContracts(string menu, string operation) => _permissions.Operations[(menu, operation)] = PermissionLevel.Update;

    private static string[] Errors<T>(Result<T> result, string field)
    {
        Assert.True(result.IsFailure, "Expected a validation failure.");
        Assert.Equal("validation.failed", result.Error.Code);
        return result.Error.ValidationErrors!.GetValueOrDefault(field) ?? [];
    }

    [Fact]
    public async Task Client_to_email_frequency_and_format_are_required()
    {
        var result = await _inventory.CreateAsync(new CreateCcRptClientInventoryRequest());

        Assert.Equal(["Client is required."], Errors(result, "ClientId"));
        Assert.Equal(["To Email is required."], Errors(result, "ToEmail"));
        Assert.Equal(["Report Frequency is required."], Errors(result, "RptFreq"));
        Assert.Equal(["Report Format is required."], Errors(result, "RptFormat"));
    }

    [Fact]
    public async Task Create_normalises_and_keeps_the_column_defaults()
    {
        var result = await _inventory.CreateAsync(Inventory());

        Assert.True(result.IsSuccess, result.IsFailure ? string.Join(" ", result.Error.ValidationErrors?.SelectMany(e => e.Value) ?? []) : null);
        var saved = Assert.Single(_inventoryRows.Added);
        Assert.Equal("D", saved.RptFreq);
        Assert.Equal("XLS", saved.RptFormat);
        Assert.Equal("Y", saved.ActiveInd);
        Assert.Equal(1, saved.IncludeField);
        Assert.Equal(0, saved.IncludeSubWhse);
        Assert.Equal(0, saved.OnlyShortages);
        Assert.Contains(42, _permissions.EmployeesAsked);
    }

    [Fact]
    public async Task Without_the_sub_form_permission_exactly_one_contract_is_required()
    {
        var none = Inventory();
        none.ContractCd = " ";
        Assert.Equal(["Contract is required."], Errors(await _inventory.CreateAsync(none), "ContractCd"));

        var two = Inventory();
        two.ContractCd = "ATTS001,ATTS002";
        Assert.Single(Errors(await _inventory.CreateAsync(two), "ContractCd"));
    }

    [Fact]
    public async Task With_AllowMultipleContracts_the_contract_is_optional_and_several_are_joined_with_commas()
    {
        AllowMultipleContracts(LegacyMenus.CcRptClientInventory, LegacyMenus.ClientInventoryAllowMultipleContracts);
        var request = Inventory();
        request.ContractCd = " ATTS001 , ATTS002,,ATTS001";

        Assert.True((await _inventory.CreateAsync(request)).IsSuccess);
        Assert.Equal("ATTS001,ATTS002", _inventoryRows.Added[0].ContractCd);

        var empty = Inventory();
        empty.ContractCd = null;
        Assert.True((await _inventory.CreateAsync(empty)).IsSuccess);
        Assert.True((await _inventory.GetOptionsAsync()).AllowMultipleContracts);
    }

    [Fact]
    public async Task A_contract_must_belong_to_the_client()
    {
        var request = Inventory();
        request.ContractCd = "OTHER01";

        Assert.Equal(["Contract OTHER01 does not belong to the client."], Errors(await _inventory.CreateAsync(request), "ContractCd"));
    }

    [Fact]
    public async Task Every_address_of_the_email_lists_is_checked_with_the_legacy_rule()
    {
        var request = Inventory();
        request.ToEmail = "ops@acuative.com;not-an-email";
        request.BccEmail = "a@b";

        var result = await _inventory.CreateAsync(request);

        Assert.Equal(["Invalid email address: not-an-email."], Errors(result, "ToEmail"));
        Assert.Equal(["Invalid email address: a@b."], Errors(result, "BccEmail"));
    }

    [Fact]
    public async Task Frequency_format_and_lookups_must_be_list_values()
    {
        var request = Inventory();
        request.RptFreq = "X";
        request.RptFormat = "DOC";
        request.ReportType = 9;
        request.OnlyShortages = 7;
        request.IncludeVendor = 2;

        var result = await _inventory.CreateAsync(request);

        Assert.Equal(["Select a value from the list."], Errors(result, "RptFreq"));
        Assert.Equal(["Select a value from the list."], Errors(result, "RptFormat"));
        Assert.Equal(["Select a value from the list."], Errors(result, "ReportType"));
        Assert.Equal(["Select a value from the list."], Errors(result, "OnlyShortages"));
        Assert.Equal(["Use 0 or 1."], Errors(result, "IncludeVendor"));
    }

    [Fact]
    public async Task At_most_three_known_serial_attributes()
    {
        var four = Inventory();
        four.AppAttributes = "1-3,1-4,3-1,3-2";
        Assert.Equal(["Select at most 3 serial attributes."], Errors(await _inventory.CreateAsync(four), "AppAttributes"));

        var unknown = Inventory();
        unknown.AppAttributes = "1-3,9-9";
        Assert.Equal(["Serial attribute 9-9 does not exist or is not active."], Errors(await _inventory.CreateAsync(unknown), "AppAttributes"));
    }

    [Fact]
    public async Task An_unknown_client_is_rejected()
    {
        var request = Inventory();
        request.ClientId = 777;

        Assert.Equal(["The client does not exist."], Errors(await _inventory.CreateAsync(request), "ClientId"));
    }

    [Fact]
    public async Task Update_can_deactivate_and_needs_the_row_version()
    {
        _inventoryRows.Existing = new CcRptClientInventory { RecordId = 3, ClientId = 19, ActiveInd = "Y", IncludeField = 1 };
        var request = new UpdateCcRptClientInventoryRequest
        {
            ClientId = 19, ContractCd = "ATTS002", ToEmail = "ops@acuative.com", RptFreq = "M", RptFormat = "PDF", ActiveInd = "N", RowVersion = Version
        };

        Assert.True((await _inventory.UpdateAsync([3], request)).IsSuccess);
        Assert.Equal("N", _inventoryRows.Existing.ActiveInd);
        Assert.Equal("ATTS002", _inventoryRows.Existing.ContractCd);

        request.RowVersion = null;
        Assert.Contains("RowVersion", (await _inventory.UpdateAsync([3], request)).Error.ValidationErrors!.Keys);
    }

    [Fact]
    public async Task Receiving_report_checks_its_own_permission_subclients_and_rma_flag()
    {
        var request = Receiving();
        request.SubclientId = "1, 2,x,5";
        request.IncludeRma = 3;

        var result = await _receiving.CreateAsync(request);

        Assert.Equal(["Sub-client x does not belong to the client.", "Sub-client 5 does not belong to the client."], Errors(result, "SubclientId"));
        Assert.Equal(["Use 0 or 1."], Errors(result, "IncludeRma"));
        Assert.False((await _receiving.GetOptionsAsync()).AllowMultipleContracts);

        AllowMultipleContracts(LegacyMenus.CcRptClientReceiving, LegacyMenus.ClientReceivingAllowMultipleContracts);
        var multiple = Receiving();
        multiple.ContractCd = "ATTS001,ATTS003";
        multiple.SubclientId = "2,1";
        Assert.True((await _receiving.CreateAsync(multiple)).IsSuccess);
        var saved = Assert.Single(_receivingRows.Added);
        Assert.Equal("2,1", saved.SubclientId);
        Assert.Equal(1, saved.IncludeRma);
        Assert.Equal("Y", saved.ActiveInd);
    }

    [Fact]
    public async Task The_inventory_permission_does_not_open_multiple_contracts_on_the_receiving_report()
    {
        AllowMultipleContracts(LegacyMenus.CcRptClientInventory, LegacyMenus.ClientInventoryAllowMultipleContracts);
        var request = Receiving();
        request.ContractCd = null;

        Assert.Equal(["Contract is required."], Errors(await _receiving.CreateAsync(request), "ContractCd"));
    }

    [Fact]
    public void Both_reports_are_catalog_tables_with_hard_delete()
    {
        Assert.Equal("automated-reports/client-inventory", SetupCatalog.FindByMenuName("Client Inventory Report")!.Route);
        Assert.Equal("automated-reports/client-receiving", SetupCatalog.FindByMenuName("Client Receiving Report")!.Route);
        Assert.Equal(SetupDeleteMode.Hard, SetupCatalog.FindByRoute("automated-reports/client-inventory")!.DeleteMode);
        Assert.Equal(SetupDeleteMode.Hard, SetupCatalog.FindByRoute("automated-reports/client-receiving")!.DeleteMode);
        Assert.Equal(["D", "W", "E", "M"], AutomatedReportLists.Frequencies.Select(f => f.Value));
        Assert.Equal(["RTF", "XLS", "PDF"], AutomatedReportLists.Formats.Select(f => f.Value));
    }
}
