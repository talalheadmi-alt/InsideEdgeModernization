using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.Domain.Setup;

namespace Acuative.InsideEdge.Application.Setup.Catalog;

/// <summary>
/// "manufacturers", "automated-reports/client-inventory", "automated-reports/client-receiving" and
/// "client-shipping-markup" (they have their own service rules, read repositories and endpoints and are not generated).
/// A new table needs an entry here too; the integration test SetupCatalogDriftTests fails when this list and the mapped
/// endpoints differ. Screens that are not one table are listed in <see cref="Screens"/>.
/// </summary>
public static class SetupCatalog
{
    private const SetupDeleteMode Soft = SetupDeleteMode.Soft;
    private const SetupDeleteMode Hard = SetupDeleteMode.Hard;
    private const SetupDeleteMode NoDelete = SetupDeleteMode.None;

    public static IReadOnlyList<SetupTableDefinition> Tables { get; } =
    [
        Table<TermsOfBilling, TermsOfBillingDto, CreateTermsOfBillingRequest, UpdateTermsOfBillingRequest>("billing-terms", "Billing Terms", LegacyMenus.TermsOfBilling, Soft),
        Table<ServiceType, ServiceTypeDto, CreateServiceTypeRequest, UpdateServiceTypeRequest>("service-types", "Service Types", LegacyMenus.ServiceType, Soft),
        Table<CommentType, CommentTypeDto, CreateCommentTypeRequest, UpdateCommentTypeRequest>("comment-types", "Comment Types", LegacyMenus.CommentType, Soft),
        Table<ContactType, ContactTypeDto, CreateContactTypeRequest, UpdateContactTypeRequest>("contact-types", "Contact Types", LegacyMenus.ContactType, Soft),
        Table<Country, CountryDto, CreateCountryRequest, UpdateCountryRequest>("countries", "Country Codes", LegacyMenus.Country, Soft),
        Table<Package, PackageDto, CreatePackageRequest, UpdatePackageRequest>("packages", "Packages", LegacyMenus.Package, Soft),
        Table<Period, PeriodDto, CreatePeriodRequest, UpdatePeriodRequest>("billing-periods", "Billing Periods", LegacyMenus.Period, NoDelete),
        Table<ReasonCode, ReasonCodeDto, CreateReasonCodeRequest, UpdateReasonCodeRequest>("reason-codes", "Reason Codes", LegacyMenus.ReasonCode, Soft),
        Table<State, StateDto, CreateStateRequest, UpdateStateRequest>("states", "State Codes", LegacyMenus.State, Soft),
        Table<Status, StatusDto, CreateStatusRequest, UpdateStatusRequest>("status-codes", "Status Codes", LegacyMenus.Status, Soft),
        Table<Office, OfficeDto, CreateOfficeRequest, UpdateOfficeRequest>("offices", "Office Codes", LegacyMenus.Office, Soft),
        Table<Zone, ZoneDto, CreateZoneRequest, UpdateZoneRequest>("zones", "Regions", LegacyMenus.Zone, Soft),
        Table<EquipMounting, EquipMountingDto, CreateEquipMountingRequest, UpdateEquipMountingRequest>("equipment-mountings", "Equipment Mounting", LegacyMenus.EquipMounting, NoDelete),
        Table<ContractApproval, ContractApprovalDto, CreateContractApprovalRequest, UpdateContractApprovalRequest>("contract-approvals", "Contract Approval Codes", LegacyMenus.ContractApproval, Soft),
        Table<ContractCoverage, ContractCoverageDto, CreateContractCoverageRequest, UpdateContractCoverageRequest>("contract-coverages", "Contract Coverage Codes", LegacyMenus.ContractCoverage, Soft),
        Table<ClientAcctType, ClientAcctTypeDto, CreateClientAcctTypeRequest, UpdateClientAcctTypeRequest>("client-account-types", "Client Account Types", LegacyMenus.ClientAcctType, Soft),
        Table<ClientBillingFreq, ClientBillingFreqDto, CreateClientBillingFreqRequest, UpdateClientBillingFreqRequest>("client-billing-frequencies", "Client Billing Frequency", LegacyMenus.ClientBillingFreq, Soft),
        Table<ClientBillingType, ClientBillingTypeDto, CreateClientBillingTypeRequest, UpdateClientBillingTypeRequest>("client-billing-types", "Client Billing Types", LegacyMenus.ClientBillingType, Soft),
        Table<ClientBusType, ClientBusTypeDto, CreateClientBusTypeRequest, UpdateClientBusTypeRequest>("client-business-types", "Client Business Types", LegacyMenus.ClientBusType, Soft),
        Table<Department, DepartmentDto, CreateDepartmentRequest, UpdateDepartmentRequest>("departments", "Department Codes", LegacyMenus.Department, Soft),
        Table<EmpPhoneType, EmpPhoneTypeDto, CreateEmpPhoneTypeRequest, UpdateEmpPhoneTypeRequest>("employee-phone-types", "Employee Phone Types", LegacyMenus.EmpPhoneType, Soft),
        Table<EmpSkillSet, EmpSkillSetDto, CreateEmpSkillSetRequest, UpdateEmpSkillSetRequest>("employee-skills", "Employee Skill Codes", LegacyMenus.EmpSkillSet, Soft),
        Table<EmpTitle, EmpTitleDto, CreateEmpTitleRequest, UpdateEmpTitleRequest>("employee-titles", "Employee Title Codes", LegacyMenus.EmpTitle, Soft),
        Table<EmpType, EmpTypeDto, CreateEmpTypeRequest, UpdateEmpTypeRequest>("employee-types", "Employee Types", LegacyMenus.EmpType, Soft),
        Table<CorpCreditCards, CorpCreditCardsDto, CreateCorpCreditCardsRequest, UpdateCorpCreditCardsRequest>("credit-card-types", "Credit Card Types", LegacyMenus.CorpCreditCards, Soft),
        Table<ConfirmedApptmt, ConfirmedApptmtDto, CreateConfirmedApptmtRequest, UpdateConfirmedApptmtRequest>("appointment-types", "Appointment Types", LegacyMenus.ConfirmedApptmt, Soft),
        Table<LaborClass, LaborClassDto, CreateLaborClassRequest, UpdateLaborClassRequest>("labor-classes", "Labor Class Codes", LegacyMenus.LaborClass, Soft),
        Table<LaborType, LaborTypeDto, CreateLaborTypeRequest, UpdateLaborTypeRequest>("labor-types", "Labor Code Types", LegacyMenus.LaborType, Soft),
        Table<OrderLaborType, OrderLaborTypeDto, CreateOrderLaborTypeRequest, UpdateOrderLaborTypeRequest>("labor-ticket-types", "Labor Ticket Types", LegacyMenus.OrderLaborType, Soft),
        Table<SeverityLevel, SeverityLevelDto, CreateSeverityLevelRequest, UpdateSeverityLevelRequest>("severity-levels", "Severity Levels", LegacyMenus.SeverityLevel, Soft),
        Table<ProdClass, ProdClassDto, CreateProdClassRequest, UpdateProdClassRequest>("product-classes", "Product Class Codes", LegacyMenus.ProdClass, Soft),
        Table<ProdInvType, ProdInvTypeDto, CreateProdInvTypeRequest, UpdateProdInvTypeRequest>("inventory-tracking-codes", "Inventory Tracking Codes", LegacyMenus.ProdInvType, NoDelete),
        Table<ProdType, ProdTypeDto, CreateProdTypeRequest, UpdateProdTypeRequest>("product-types", "Product Types", LegacyMenus.ProdType, Soft),
        Table<StockingStatus, StockingStatusDto, CreateStockingStatusRequest, UpdateStockingStatusRequest>("stocking-codes", "Stocking Codes", LegacyMenus.StockingStatus, Soft),
        Table<Carrier, CarrierDto, CreateCarrierRequest, UpdateCarrierRequest>("carriers", "Carriers", LegacyMenus.Carrier, NoDelete),
        Table<CircuitInterfaceType, CircuitInterfaceTypeDto, CreateCircuitInterfaceTypeRequest, UpdateCircuitInterfaceTypeRequest>("circuit-interface-types", "Circuit Interface Types", LegacyMenus.CircuitInterfaceType, Soft),
        Table<CircuitSignalingType, CircuitSignalingTypeDto, CreateCircuitSignalingTypeRequest, UpdateCircuitSignalingTypeRequest>("circuit-signaling-types", "Circuit Signaling Types", LegacyMenus.CircuitSignalingType, Soft),
        Table<LineNumOption, LineNumOptionDto, CreateLineNumOptionRequest, UpdateLineNumOptionRequest>("line-number-options", "Line Number Options", LegacyMenus.LineNumOption, NoDelete),
        Table<LineType, LineTypeDto, CreateLineTypeRequest, UpdateLineTypeRequest>("line-types", "Line Types", LegacyMenus.LineType, NoDelete),
        Table<CarrierPicCd, CarrierPicCdDto, CreateCarrierPicCdRequest, UpdateCarrierPicCdRequest>("carrier-pic-codes", "Carrier Pic Codes", LegacyMenus.CarrierPicCd, Soft),
        Table<VndrType, VndrTypeDto, CreateVndrTypeRequest, UpdateVndrTypeRequest>("vendor-types", "Vendor Types", LegacyMenus.VndrType, Soft),
        Table<Bin, BinDto, CreateBinRequest, UpdateBinRequest>("bins", "Bins", LegacyMenus.Bin, NoDelete),
        Table<WhseBin, WhseBinDto, CreateWhseBinRequest, UpdateWhseBinRequest>("warehouse-bins", "Warehouse Bin Locations", LegacyMenus.WhseBin, NoDelete),
        Table<Warehouse, WarehouseDto, CreateWarehouseRequest, UpdateWarehouseRequest>("warehouses", "Warehouses", LegacyMenus.Warehouse, NoDelete),
        Table<ShipCarrier, ShipCarrierDto, CreateShipCarrierRequest, UpdateShipCarrierRequest>("shipping-carriers", "Shipping Carriers", LegacyMenus.ShipCarrier, Soft),
        Table<ShipMethod, ShipMethodDto, CreateShipMethodRequest, UpdateShipMethodRequest>("shipping-methods", "Shipping Methods", LegacyMenus.ShipMethod, Soft),
        Table<ShipToLocation, ShipToLocationDto, CreateShipToLocationRequest, UpdateShipToLocationRequest>("ship-to-locations", "Ship To Locations", LegacyMenus.ShipToLocation, Soft),
        Table<ShipVia, ShipViaDto, CreateShipViaRequest, UpdateShipViaRequest>("ship-via", "Ship Via", LegacyMenus.ShipVia, NoDelete, canUpdate: false),
        Table<CountryShipMethod, CountryShipMethodDto, CreateCountryShipMethodRequest, UpdateCountryShipMethodRequest>("country-shipping-methods", "Country Shipping Methods", LegacyMenus.CountryShipMethod, Soft),
        Table<CountryShippingReq, CountryShippingReqDto, CreateCountryShippingReqRequest, UpdateCountryShippingReqRequest>("country-shipping-requirements", "Country Shipping Requirements", LegacyMenus.CountryShippingReq, Soft),
        Table<Compensation, CompensationDto, CreateCompensationRequest, UpdateCompensationRequest>("compensation-types", "Compensation Types", LegacyMenus.Compensation, Soft),
        Table<Holiday, HolidayDto, CreateHolidayRequest, UpdateHolidayRequest>("holidays", "Holidays", LegacyMenus.Holiday, NoDelete),
        Table<PayrollSchedule, PayrollScheduleDto, CreatePayrollScheduleRequest, UpdatePayrollScheduleRequest>("payroll-schedules", "Payroll Schedules", LegacyMenus.PayrollSchedule, NoDelete),
        Table<SchedActivityType, SchedActivityTypeDto, CreateSchedActivityTypeRequest, UpdateSchedActivityTypeRequest>("activity-types", "Private Activity Types", LegacyMenus.SchedActivityType, Soft),
        Table<AppVersion, AppVersionDto, CreateAppVersionRequest, UpdateAppVersionRequest>("versions", "Versions", LegacyMenus.AppVersion, NoDelete),
        Table<AppResource, AppResourceDto, CreateAppResourceRequest, UpdateAppResourceRequest>("app-resources", "Application Resources", LegacyMenus.AppResource, NoDelete),
        Table<Email, EmailDto, CreateEmailRequest, UpdateEmailRequest>("email-formats", "Application Email Format", LegacyMenus.Email, Soft),
        Table<ProdMktValFactor, ProdMktValFactorDto, CreateProdMktValFactorRequest, UpdateProdMktValFactorRequest>("product-market-value-factors", "Product Market Value Factor", LegacyMenus.ProdMktValFactor, Soft),
        Table<UnitCostAdj, UnitCostAdjDto, CreateUnitCostAdjRequest, UpdateUnitCostAdjRequest>("unit-cost-adjustments", "Unit Cost Adjustment Codes", LegacyMenus.UnitCostAdj, Soft),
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
    /// business data XML file (no database table).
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
