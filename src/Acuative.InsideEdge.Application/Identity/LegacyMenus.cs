namespace Acuative.InsideEdge.Application.Identity;

/// <summary>
/// Legacy menu_name values (the permission keys). Partial: a screen may add its own sub-form permission (operation)
/// names in its own LegacyMenus.{Screen}.cs file.
/// </summary>
public static partial class LegacyMenus
{
    public const string TermsOfBilling = "Billing Terms";
    public const string ServiceType = "Client Service Type";
    public const string CommentType = "Comment Type";
    public const string ContactType = "Contact Type Codes";
    public const string Country = "Country Codes";
    public const string Package = "Package";
    public const string Period = "Periods";
    public const string ReasonCode = "Reason Codes";
    public const string State = "State Codes";
    public const string Status = "Status";
    public const string Office = "Telsource Office";
    public const string Zone = "Zone";
    public const string EquipMounting = "Equipment Mounting";
    public const string ContractApproval = "Contract Approval Codes";
    public const string ContractCoverage = "Contract Coverage Codes";
    public const string ClientAcctType = "Client Account Type";
    public const string ClientBillingFreq = "Client Billing Frequency";
    public const string ClientBillingType = "Client Billing Type";
    public const string ClientBusType = "Client Bus Type";
    public const string Department = "Department Codes";
    public const string EmpPhoneType = "Employee Phone Type";
    public const string EmpSkillSet = "Employee Skill Codes";
    public const string EmpTitle = "Employee Title Codes";
    public const string EmpType = "Employee Type Codes";
    public const string CorpCreditCards = "Corporate Credit Cards";
    public const string ConfirmedApptmt = "Confirmed Appointment";
    public const string LaborClass = "Labor Class";
    public const string LaborType = "Labor Type";
    public const string OrderLaborType = "Order Labor Types";
    public const string SeverityLevel = "SeverityLevels";
    public const string ProdClass = "Product Class Codes";
    public const string ProdInvType = "Product Inventory Type";
    public const string ProdType = "Product Type";
    public const string StockingStatus = "Stocking Status Codes";
    public const string Carrier = "Carrier";
    public const string CircuitInterfaceType = "Circuit Interface Types";
    public const string CircuitSignalingType = "Circuit Signaling Types";
    public const string LineNumOption = "Line Number Option";
    public const string LineType = "Line Types";
    public const string CarrierPicCd = "Carrier Pic Codes";
    public const string VndrType = "Vendor Type";
    public const string Bin = "Bin";
    public const string WhseBin = "WareHouse Bin";
    public const string Warehouse = "Warehouse";
    public const string ShipCarrier = "Ship Carrier Desc";
    public const string ShipMethod = "Ship Method";
    public const string ShipToLocation = "Ship to Location";
    public const string ShipVia = "Ship Via";
    public const string CountryShipMethod = "Country Ship Method";
    public const string CountryShippingReq = "Country Shipping Requirement";
    public const string Compensation = "Compensation";
    public const string Holiday = "Holiday";
    public const string PayrollSchedule = "Payroll Schedule";
    public const string SchedActivityType = "SchedActivityType";
    public const string AppVersion = "Versions";
    public const string AppResource = "App Resource";
    public const string Email = "Email";
    public const string ProdMktValFactor = "Product Market Value Factor";
    public const string UnitCostAdj = "Unit Cost Adjustment";
    public const string CcRptClientInvLevels = "Client Inventory Levels";
    public const string CcRptCodeOff = "Code Off Report";
    public const string CcRptOpenLabor = "Open Labor";
    public const string CcRptProjectStatus = "Project Status";
    public const string CcRptShipped = "Shipped";
    public const string Manufacturer = "Manufacturer";
    public const string CcRptClientInventory = "Client Inventory Report";
    public const string CcRptClientReceiving = "Client Receiving Report";
    public const string ClientSiteInfo = "ClientSiteInfo";
    public const string CcShipMethod = "Client Shipping Methods";
    public const string EmployeePhone = "EmpPhone";
    public const string EmployeeSkillAssignment = "Employee Skill Assignment";
    public const string EmployeeLoginActivity = "EmpLoginActivity";
    public const string BusinessData = "BusinessData Maintenance";
    public const string RoleMaster = "Role Master";
    public const string MenuMaster = "Menu Master";
    public const string OperationsMaster = "Operations Master";
    public const string AssignPermission = "Assign Permission";
    public const string RoleEmployeeAssociation = "Role Employee Association";
    public const string EmployeeRoleDetails = "Employee Role Details";
    public const string Vendor = "Vendor";
    public const string Employee = "Employee";
    public const string EmployeeSalesQuota = "EmpSalesCommission";
    public const string LaborCode = "Labor Codes";
    public const string Product = "Product Maintain";
    public const string Site = "Sites";
    public const string Truck = "Trucks";
    public const string ZipCodeAssignment = "Technician Area Assignment";
    public const string EmployeeShiftTemplate = "EmpShiftTemplate";

    /// <summary>Operation (sub-form permission) of "Vendor": the Vendor Employee popup.</summary>
    public const string VendorEmployeeOperation = "Vendor Employee";

    /// <summary>Operation (sub-form permission) of "Vendor": the Vendor Contact popup.</summary>
    public const string VendorContactOperation = "Vendor Contact";

    /// <summary>Operation (sub-form permission) of "Client Inventory Report": Update allows several contracts per report.</summary>
    public const string ClientInventoryAllowMultipleContracts = "AllowMultipleContracts";

    /// <summary>Operation (sub-form permission) of "Client Receiving Report": Update allows several contracts per report.</summary>
    public const string ClientReceivingAllowMultipleContracts = "ReceivingAllowMultipleContracts";
}
