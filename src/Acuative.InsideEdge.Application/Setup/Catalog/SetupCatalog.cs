using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Setup.Administration.Contracts;
using Acuative.InsideEdge.Application.Setup.AutomatedReports.Contracts;
using Acuative.InsideEdge.Application.Setup.Clients.Contracts;
using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using Acuative.InsideEdge.Application.Setup.Geography.Contracts;
using Acuative.InsideEdge.Application.Setup.Inventory.Contracts;
using Acuative.InsideEdge.Application.Setup.Labor.Contracts;
using Acuative.InsideEdge.Application.Setup.Payroll.Contracts;
using Acuative.InsideEdge.Application.Setup.Products.Contracts;
using Acuative.InsideEdge.Application.Setup.ReferenceCodes.Contracts;
using Acuative.InsideEdge.Application.Setup.Scheduling.Contracts;
using Acuative.InsideEdge.Application.Setup.Shipping.Contracts;
using Acuative.InsideEdge.Application.Setup.Telecom.Contracts;
using Acuative.InsideEdge.Application.Setup.Vendors.Contracts;
using Acuative.InsideEdge.Domain.Setup;
using Acuative.InsideEdge.Domain.Setup.Administration;
using Acuative.InsideEdge.Domain.Setup.AutomatedReports;
using Acuative.InsideEdge.Domain.Setup.Clients;
using Acuative.InsideEdge.Domain.Setup.Employees;
using Acuative.InsideEdge.Domain.Setup.Geography;
using Acuative.InsideEdge.Domain.Setup.Inventory;
using Acuative.InsideEdge.Domain.Setup.Labor;
using Acuative.InsideEdge.Domain.Setup.Payroll;
using Acuative.InsideEdge.Domain.Setup.Products;
using Acuative.InsideEdge.Domain.Setup.ReferenceCodes;
using Acuative.InsideEdge.Domain.Setup.Scheduling;
using Acuative.InsideEdge.Domain.Setup.Shipping;
using Acuative.InsideEdge.Domain.Setup.Telecom;
using Acuative.InsideEdge.Domain.Setup.Vendors;

namespace Acuative.InsideEdge.Application.Setup.Catalog;

/// <summary>
/// "manufacturers", "automated-reports/client-inventory", "automated-reports/client-receiving" and
/// "client-shipping-markup" (they have their own service rules, read repositories and endpoints and are not generated).
/// A new table needs an entry here too; the integration test SetupCatalogDriftTests fails when this list and the mapped
/// endpoints differ. Screens that are not one table are listed in <see cref="Screens"/>.
/// </summary>
public static class SetupCatalog
{
    private const SetupDeleteMode Hard = SetupDeleteMode.Hard;
    private const SetupDeleteMode NoDelete = SetupDeleteMode.None;

    public static IReadOnlyList<SetupTableDefinition> Tables { get; } =
    [
        Table<TermsOfBilling, TermsOfBillingDto, CreateTermsOfBillingRequest, UpdateTermsOfBillingRequest>("billing-terms", "Billing Terms", LegacyMenus.TermsOfBilling, NoDelete),
        Table<ServiceType, ServiceTypeDto, CreateServiceTypeRequest, UpdateServiceTypeRequest>("service-types", "Service Types", LegacyMenus.ServiceType, NoDelete),
        Table<CommentType, CommentTypeDto, CreateCommentTypeRequest, UpdateCommentTypeRequest>("comment-types", "Comment Types", LegacyMenus.CommentType, NoDelete),
        Table<ContactType, ContactTypeDto, CreateContactTypeRequest, UpdateContactTypeRequest>("contact-types", "Contact Types", LegacyMenus.ContactType, NoDelete),
        Table<Country, CountryDto, CreateCountryRequest, UpdateCountryRequest>("countries", "Country Codes", LegacyMenus.Country, NoDelete),
        Table<Package, PackageDto, CreatePackageRequest, UpdatePackageRequest>("packages", "Packages", LegacyMenus.Package, NoDelete),
        Table<Period, PeriodDto, CreatePeriodRequest, UpdatePeriodRequest>("billing-periods", "Billing Periods", LegacyMenus.Period, NoDelete),
        Table<ReasonCode, ReasonCodeDto, CreateReasonCodeRequest, UpdateReasonCodeRequest>("reason-codes", "Reason Codes", LegacyMenus.ReasonCode, NoDelete),
        Table<State, StateDto, CreateStateRequest, UpdateStateRequest>("states", "State Codes", LegacyMenus.State, NoDelete),
        Table<Status, StatusDto, CreateStatusRequest, UpdateStatusRequest>("status-codes", "Status Codes", LegacyMenus.Status, NoDelete),
        Table<Office, OfficeDto, CreateOfficeRequest, UpdateOfficeRequest>("offices", "Office Codes", LegacyMenus.Office, NoDelete),
        Table<Zone, ZoneDto, CreateZoneRequest, UpdateZoneRequest>("zones", "Regions", LegacyMenus.Zone, NoDelete),
        Table<EquipMounting, EquipMountingDto, CreateEquipMountingRequest, UpdateEquipMountingRequest>("equipment-mountings", "Equipment Mounting", LegacyMenus.EquipMounting, NoDelete),
        Table<ContractApproval, ContractApprovalDto, CreateContractApprovalRequest, UpdateContractApprovalRequest>("contract-approvals", "Contract Approval Codes", LegacyMenus.ContractApproval, NoDelete),
        Table<ContractCoverage, ContractCoverageDto, CreateContractCoverageRequest, UpdateContractCoverageRequest>("contract-coverages", "Contract Coverage Codes", LegacyMenus.ContractCoverage, NoDelete),
        Table<ClientAcctType, ClientAcctTypeDto, CreateClientAcctTypeRequest, UpdateClientAcctTypeRequest>("client-account-types", "Client Account Types", LegacyMenus.ClientAcctType, NoDelete),
        Table<ClientBillingFreq, ClientBillingFreqDto, CreateClientBillingFreqRequest, UpdateClientBillingFreqRequest>("client-billing-frequencies", "Client Billing Frequency", LegacyMenus.ClientBillingFreq, NoDelete),
        Table<ClientBillingType, ClientBillingTypeDto, CreateClientBillingTypeRequest, UpdateClientBillingTypeRequest>("client-billing-types", "Client Billing Types", LegacyMenus.ClientBillingType, NoDelete),
        Table<ClientBusType, ClientBusTypeDto, CreateClientBusTypeRequest, UpdateClientBusTypeRequest>("client-business-types", "Client Business Types", LegacyMenus.ClientBusType, NoDelete),
        Table<Department, DepartmentDto, CreateDepartmentRequest, UpdateDepartmentRequest>("departments", "Department Codes", LegacyMenus.Department, NoDelete),
        Table<EmpPhoneType, EmpPhoneTypeDto, CreateEmpPhoneTypeRequest, UpdateEmpPhoneTypeRequest>("employee-phone-types", "Employee Phone Types", LegacyMenus.EmpPhoneType, NoDelete),
        Table<EmpSkillSet, EmpSkillSetDto, CreateEmpSkillSetRequest, UpdateEmpSkillSetRequest>("employee-skills", "Employee Skill Codes", LegacyMenus.EmpSkillSet, NoDelete),
        Table<EmpTitle, EmpTitleDto, CreateEmpTitleRequest, UpdateEmpTitleRequest>("employee-titles", "Employee Title Codes", LegacyMenus.EmpTitle, NoDelete),
        Table<EmpType, EmpTypeDto, CreateEmpTypeRequest, UpdateEmpTypeRequest>("employee-types", "Employee Types", LegacyMenus.EmpType, NoDelete),
        Table<CorpCreditCards, CorpCreditCardsDto, CreateCorpCreditCardsRequest, UpdateCorpCreditCardsRequest>("credit-card-types", "Credit Card Types", LegacyMenus.CorpCreditCards, NoDelete),
        Table<ConfirmedApptmt, ConfirmedApptmtDto, CreateConfirmedApptmtRequest, UpdateConfirmedApptmtRequest>("appointment-types", "Appointment Types", LegacyMenus.ConfirmedApptmt, NoDelete),
        Table<LaborClass, LaborClassDto, CreateLaborClassRequest, UpdateLaborClassRequest>("labor-classes", "Labor Class Codes", LegacyMenus.LaborClass, NoDelete),
        Table<LaborType, LaborTypeDto, CreateLaborTypeRequest, UpdateLaborTypeRequest>("labor-types", "Labor Code Types", LegacyMenus.LaborType, NoDelete),
        Table<OrderLaborType, OrderLaborTypeDto, CreateOrderLaborTypeRequest, UpdateOrderLaborTypeRequest>("labor-ticket-types", "Labor Ticket Types", LegacyMenus.OrderLaborType, NoDelete),
        Table<SeverityLevel, SeverityLevelDto, CreateSeverityLevelRequest, UpdateSeverityLevelRequest>("severity-levels", "Severity Levels", LegacyMenus.SeverityLevel, NoDelete),
        Table<ProdClass, ProdClassDto, CreateProdClassRequest, UpdateProdClassRequest>("product-classes", "Product Class Codes", LegacyMenus.ProdClass, NoDelete),
        Table<ProdInvType, ProdInvTypeDto, CreateProdInvTypeRequest, UpdateProdInvTypeRequest>("inventory-tracking-codes", "Inventory Tracking Codes", LegacyMenus.ProdInvType, NoDelete),
        Table<ProdType, ProdTypeDto, CreateProdTypeRequest, UpdateProdTypeRequest>("product-types", "Product Types", LegacyMenus.ProdType, NoDelete),
        Table<StockingStatus, StockingStatusDto, CreateStockingStatusRequest, UpdateStockingStatusRequest>("stocking-codes", "Stocking Codes", LegacyMenus.StockingStatus, NoDelete),
        Table<Carrier, CarrierDto, CreateCarrierRequest, UpdateCarrierRequest>("carriers", "Carriers", LegacyMenus.Carrier, NoDelete),
        Table<CircuitInterfaceType, CircuitInterfaceTypeDto, CreateCircuitInterfaceTypeRequest, UpdateCircuitInterfaceTypeRequest>("circuit-interface-types", "Circuit Interface Types", LegacyMenus.CircuitInterfaceType, NoDelete),
        Table<CircuitSignalingType, CircuitSignalingTypeDto, CreateCircuitSignalingTypeRequest, UpdateCircuitSignalingTypeRequest>("circuit-signaling-types", "Circuit Signaling Types", LegacyMenus.CircuitSignalingType, NoDelete),
        Table<LineNumOption, LineNumOptionDto, CreateLineNumOptionRequest, UpdateLineNumOptionRequest>("line-number-options", "Line Number Options", LegacyMenus.LineNumOption, NoDelete),
        Table<LineType, LineTypeDto, CreateLineTypeRequest, UpdateLineTypeRequest>("line-types", "Line Types", LegacyMenus.LineType, NoDelete),
        Table<CarrierPicCd, CarrierPicCdDto, CreateCarrierPicCdRequest, UpdateCarrierPicCdRequest>("carrier-pic-codes", "Carrier Pic Codes", LegacyMenus.CarrierPicCd, NoDelete),
        Table<VndrType, VndrTypeDto, CreateVndrTypeRequest, UpdateVndrTypeRequest>("vendor-types", "Vendor Types", LegacyMenus.VndrType, NoDelete),
        Table<Bin, BinDto, CreateBinRequest, UpdateBinRequest>("bins", "Bins", LegacyMenus.Bin, NoDelete),
        Table<WhseBin, WhseBinDto, CreateWhseBinRequest, UpdateWhseBinRequest>("warehouse-bins", "Warehouse Bin Locations", LegacyMenus.WhseBin, NoDelete),
        Table<Warehouse, WarehouseDto, CreateWarehouseRequest, UpdateWarehouseRequest>("warehouses", "Warehouses", LegacyMenus.Warehouse, NoDelete),
        Table<ShipCarrier, ShipCarrierDto, CreateShipCarrierRequest, UpdateShipCarrierRequest>("shipping-carriers", "Shipping Carriers", LegacyMenus.ShipCarrier, NoDelete),
        Table<ShipMethod, ShipMethodDto, CreateShipMethodRequest, UpdateShipMethodRequest>("shipping-methods", "Shipping Methods", LegacyMenus.ShipMethod, NoDelete),
        Table<ShipToLocation, ShipToLocationDto, CreateShipToLocationRequest, UpdateShipToLocationRequest>("ship-to-locations", "Ship To Locations", LegacyMenus.ShipToLocation, NoDelete),
        Table<ShipVia, ShipViaDto, CreateShipViaRequest, UpdateShipViaRequest>("ship-via", "Ship Via", LegacyMenus.ShipVia, NoDelete, canUpdate: false),
        Table<CountryShipMethod, CountryShipMethodDto, CreateCountryShipMethodRequest, UpdateCountryShipMethodRequest>("country-shipping-methods", "Country Shipping Methods", LegacyMenus.CountryShipMethod, NoDelete),
        Table<CountryShippingReq, CountryShippingReqDto, CreateCountryShippingReqRequest, UpdateCountryShippingReqRequest>("country-shipping-requirements", "Country Shipping Requirements", LegacyMenus.CountryShippingReq, NoDelete),
        Table<Compensation, CompensationDto, CreateCompensationRequest, UpdateCompensationRequest>("compensation-types", "Compensation Types", LegacyMenus.Compensation, NoDelete),
        Table<Holiday, HolidayDto, CreateHolidayRequest, UpdateHolidayRequest>("holidays", "Holidays", LegacyMenus.Holiday, NoDelete),
        Table<PayrollSchedule, PayrollScheduleDto, CreatePayrollScheduleRequest, UpdatePayrollScheduleRequest>("payroll-schedules", "Payroll Schedules", LegacyMenus.PayrollSchedule, NoDelete),
        Table<SchedActivityType, SchedActivityTypeDto, CreateSchedActivityTypeRequest, UpdateSchedActivityTypeRequest>("activity-types", "Private Activity Types", LegacyMenus.SchedActivityType, NoDelete),
        Table<AppVersion, AppVersionDto, CreateAppVersionRequest, UpdateAppVersionRequest>("versions", "Versions", LegacyMenus.AppVersion, NoDelete),
        Table<AppResource, AppResourceDto, CreateAppResourceRequest, UpdateAppResourceRequest>("app-resources", "Application Resources", LegacyMenus.AppResource, NoDelete),
        Table<Email, EmailDto, CreateEmailRequest, UpdateEmailRequest>("email-formats", "Application Email Format", LegacyMenus.Email, NoDelete),
        Table<ProdMktValFactor, ProdMktValFactorDto, CreateProdMktValFactorRequest, UpdateProdMktValFactorRequest>("product-market-value-factors", "Product Market Value Factor", LegacyMenus.ProdMktValFactor, NoDelete),
        Table<UnitCostAdj, UnitCostAdjDto, CreateUnitCostAdjRequest, UpdateUnitCostAdjRequest>("unit-cost-adjustments", "Unit Cost Adjustment Codes", LegacyMenus.UnitCostAdj, NoDelete),
        Table<CcRptClientInvLevels, CcRptClientInvLevelsDto, CreateCcRptClientInvLevelsRequest, UpdateCcRptClientInvLevelsRequest>("automated-reports/client-inventory-levels", "Client Inventory Levels Report", LegacyMenus.CcRptClientInvLevels, Hard),
        Table<CcRptCodeOff, CcRptCodeOffDto, CreateCcRptCodeOffRequest, UpdateCcRptCodeOffRequest>("automated-reports/code-off", "Code Off Report", LegacyMenus.CcRptCodeOff, Hard),
        Table<CcRptOpenLabor, CcRptOpenLaborDto, CreateCcRptOpenLaborRequest, UpdateCcRptOpenLaborRequest>("automated-reports/open-labor", "Open Labor Report", LegacyMenus.CcRptOpenLabor, Hard),
        Table<CcRptProjectStatus, CcRptProjectStatusDto, CreateCcRptProjectStatusRequest, UpdateCcRptProjectStatusRequest>("automated-reports/project-status", "Project Status Report", LegacyMenus.CcRptProjectStatus, Hard),
        Table<CcRptShipped, CcRptShippedDto, CreateCcRptShippedRequest, UpdateCcRptShippedRequest>("automated-reports/shipped", "Shipped Report", LegacyMenus.CcRptShipped, Hard),
        Table<Manufacturer, ManufacturerDto, CreateManufacturerRequest, UpdateManufacturerRequest>("manufacturers", "Manufacturers", LegacyMenus.Manufacturer, NoDelete),
        Table<CcRptClientInventory, CcRptClientInventoryDto, CreateCcRptClientInventoryRequest, UpdateCcRptClientInventoryRequest>("automated-reports/client-inventory", "Client Inventory Report", LegacyMenus.CcRptClientInventory, Hard),
        Table<CcRptClientReceiving, CcRptClientReceivingDto, CreateCcRptClientReceivingRequest, UpdateCcRptClientReceivingRequest>("automated-reports/client-receiving", "Client Receiving Report", LegacyMenus.CcRptClientReceiving, Hard),
        Table<CcShipMethod, CcShipMethodDto, CreateCcShipMethodRequest, UpdateCcShipMethodRequest>("client-shipping-markup", "Client Shipping Markup", LegacyMenus.CcShipMethod, NoDelete),
        Table<Vendor, VendorDto, CreateVendorRequest, UpdateVendorRequest>("vendors", "Vendors", LegacyMenus.Vendor, NoDelete),
    ];

    /// <summary>
    /// Hand-built screens of legacy menu items that are not one setup table (no schema, no generic CRUD), keyed by
    /// menu_name, with the route the menu API returns for them. "ClientSiteInfo" edits client_site_status and
    /// client_site_type of one Cherwell client at a time; "EmpPhone", "Employee Skill Assignment" and "EmpLoginActivity"
    /// are the employee phone numbers, skill assignment and login activity screens; "BusinessData Maintenance" edits the
    /// business data XML file (no database table). The Utilities menu screens are under "utilities/" (Dispatch
    /// Scheduling Utility has no web screen yet) and the Scrolling Reports menu screens under "scrolling-reports/".
    /// "Dashboard" is the permission-only (hidden) menu of the portal home page, at the root route.
    /// </summary>
    public static IReadOnlyDictionary<string, string> Screens { get; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        [LegacyMenus.ClientSiteInfo] = "client-site-lookups",
        [LegacyMenus.EmployeePhone] = "employee-phone-numbers",
        [LegacyMenus.EmployeeSkillAssignment] = "employee-skill-assignment",
        [LegacyMenus.EmployeeLoginActivity] = "employee-login-activity",
        [LegacyMenus.BusinessData] = "business-data",
        [LegacyMenus.RoleMaster] = "roles",
        [LegacyMenus.MenuMaster] = "menus",
        [LegacyMenus.OperationsMaster] = "operations",
        [LegacyMenus.AssignPermission] = "role-permissions",
        [LegacyMenus.RoleEmployeeAssociation] = "role-employee-association",
        [LegacyMenus.EmployeeRoleDetails] = "employee-role-details",
        [LegacyMenus.Employee] = "employees",
        [LegacyMenus.EmployeeSalesQuota] = "employee-sales-quota",
        [LegacyMenus.LaborCode] = "labor-codes",
        [LegacyMenus.Product] = "products",
        [LegacyMenus.Site] = "sites",
        [LegacyMenus.Truck] = "trucks",
        [LegacyMenus.ZipCodeAssignment] = "zip-code-assignment",
        [LegacyMenus.EmployeeShiftTemplate] = "shift-templates",
        [LegacyMenus.UtilityChangePassword] = "utilities/change-password",
        [LegacyMenus.UtilityExportInvoices] = "utilities/export-invoices",
        [LegacyMenus.UtilityLaborComments] = "utilities/labor-comments",
        [LegacyMenus.UtilityPayrollExport] = "utilities/payroll-export",
        [LegacyMenus.UtilitySalesCommission] = "utilities/sales-commission",
        [LegacyMenus.UtilityShipmentTracking] = "utilities/shipment-tracking",
        [LegacyMenus.UtilitySiteUtility] = "utilities/site-utility",
        [LegacyMenus.CriticalShipments] = "scrolling-reports/critical-shipments",
        [LegacyMenus.OpenStagingTickets] = "scrolling-reports/open-staging-tickets",
        [LegacyMenus.PendingCabinetAssemblies] = "scrolling-reports/pending-cabinet-assemblies",
        [LegacyMenus.ReleasedProductTickets] = "scrolling-reports/released-product-tickets",
        [LegacyMenus.Dashboard] = string.Empty,
    };

    private static readonly Dictionary<string, SetupTableDefinition> ByRoute =
        Tables.ToDictionary(t => t.Route, StringComparer.OrdinalIgnoreCase);

    private static readonly Dictionary<string, SetupTableDefinition> ByMenuName =
        Tables.ToDictionary(t => t.MenuName, StringComparer.OrdinalIgnoreCase);

    /// <summary>The route of the screen of a legacy menu item: its setup table or its hand-built screen; null for others.</summary>
    public static string? RouteForMenu(string? menuName) =>
        FindByMenuName(menuName)?.Route
        ?? (string.IsNullOrWhiteSpace(menuName) ? null : Screens.GetValueOrDefault(menuName.Trim()));

    public static SetupTableDefinition? FindByRoute(string? route) =>
        string.IsNullOrWhiteSpace(route) ? null : ByRoute.GetValueOrDefault(route.Trim().Trim('/'));

    public static SetupTableDefinition? FindByMenuName(string? menuName) =>
        string.IsNullOrWhiteSpace(menuName) ? null : ByMenuName.GetValueOrDefault(menuName.Trim());

    private static SetupTableDefinition Table<TEntity, TDto, TCreate, TUpdate>(
        string route, string title, string menuName, SetupDeleteMode deleteMode, bool canUpdate = true)
        where TEntity : SetupEntity =>
        new(route, title, menuName, typeof(TEntity), typeof(TDto), typeof(TCreate), typeof(TUpdate), canUpdate, deleteMode);
}
