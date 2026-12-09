namespace Acuative.InsideEdge.Application.Setup.Metadata;

/// <summary>
/// Hand-maintained facts the schema extract does not hold: which char(1) columns are Y/N flags and label overrides.
/// Property names are the C# (PascalCase) names of the generated DTOs; a unit test checks that each one exists.
/// </summary>
public static class SetupFieldOverrides
{
    /// <summary>Y/N flag on every table that has it.</summary>
    public const string ActiveFlag = "ActiveInd";

    /// <summary>char(1) Y/N columns, per route (besides ActiveInd). Other *Ind columns are type codes.</summary>
    public static IReadOnlyDictionary<string, IReadOnlySet<string>> Flags { get; } = new Dictionary<string, IReadOnlySet<string>>(StringComparer.OrdinalIgnoreCase)
    {
        ["product-types"] = Set("ClientOwnedInd", "EmpOrderInd", "VndrOrderInd", "ClientOrderInd", "MaintResponseInd"),
        ["service-types"] = Set(
            "CommonInd", "ReportableInd", "MaintInd", "AutoRmaInd", "StagingInd", "MaintResponseInd", "EmpOrderInd", "VndrOrderInd",
            "ClientOrderInd", "EngineeringInd", "BillableInd", "St360ValidInd", "InternalTktInd", "CoordInd", "ImplInd", "RemoteImplInd",
            "AllowDispatchInd", "AllowRemoteInd"),
        ["contract-coverages"] = Set("MonitoringInd", "DepotInd", "ProdInd", "FieldServiceInd", "SoftwareInd", "RemoteMacInd"),
        ["states"] = Set("TaxableServiceInd", "TaxableProdInd", "TaxableMaintInd", "TaxableFreightInd"),
        ["zones"] = Set("EmpInd", "SiteInd", "OrdersInd"),
        ["countries"] = Set("UsTerritoryInd", "StateReqInd"),
        ["employee-types"] = Set("ZoneReqInd", "DispatchZoneReqInd"),
        ["reason-codes"] = Set("CommentsReqInd"),
        ["billing-periods"] = Set("ClosedInd"),
        ["payroll-schedules"] = Set("ClosedInd"),
        ["activity-types"] = Set("WorkTimeInd"),
        ["severity-levels"] = Set("SendResponseAlert", "SendResolveAlert"),
        ["warehouses"] = Set("TestroomInd", "DepotInd"),
        ["manufacturers"] = Set("AllowCodeoffInd")
    };

    /// <summary>Labels for every table.</summary>
    public static IReadOnlyDictionary<string, string> CommonLabels { get; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["LastUpdateUserId"] = "Last Updated By",
        ["LastUpdateDt"] = "Last Updated",
        [ActiveFlag] = "Active"
    };

    /// <summary>Labels for one table, keyed "route.Property".</summary>
    public static IReadOnlyDictionary<string, string> TableLabels { get; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["zones.ZoneId"] = "Region ID",
        ["zones.ZoneDesc"] = "Region Description",
        ["warehouses.WhseId"] = "Warehouse ID",
        ["warehouses.WhseDesc"] = "Warehouse Description",
        ["warehouses.WhseLocation"] = "Location",
        ["warehouses.WhseAddr1"] = "Address 1",
        ["warehouses.WhseAddr2"] = "Address 2",
        ["warehouses.WhseCity"] = "City",
        ["warehouses.WhseState"] = "State",
        ["warehouses.WhseZip"] = "ZIP Code",
        ["warehouses.WhsePhoneNum"] = "Phone Number",
        ["warehouses.WhseCountry"] = "Country",
        ["warehouses.ParentWhseId"] = "Parent Warehouse",
        ["warehouses.TestroomInd"] = "Test Room",
        ["warehouses.EmpId"] = "Employee",
        ["warehouses.DepotInd"] = "Depot",
        ["manufacturers.ManufId"] = "Manufacturer ID",
        ["manufacturers.ManufName"] = "Manufacturer Long Name",
        ["manufacturers.ManufShortName"] = "Manufacturer Short Name",
        ["manufacturers.ManufAddr1"] = "Address 1",
        ["manufacturers.ManufAddr2"] = "Address 2",
        ["manufacturers.ManufCity"] = "City",
        ["manufacturers.ManufState"] = "State",
        ["manufacturers.ManufZip"] = "ZIP Code",
        ["manufacturers.ManufPhoneNum"] = "Phone Number",
        ["manufacturers.ManufPhoneExt"] = "Extension",
        ["manufacturers.ManufCountry"] = "Country",
        ["manufacturers.GlManufCd"] = "GL Manufacturer Code",
        ["manufacturers.AllowCodeoffInd"] = "Allow Code Off",
        ["automated-reports/client-inventory.RecordId"] = "Record ID",
        ["automated-reports/client-inventory.ClientId"] = "Client",
        ["automated-reports/client-inventory.ContractCd"] = "Contract",
        ["automated-reports/client-inventory.IncludeSubWhse"] = "Include Sub Warehouse",
        ["automated-reports/client-inventory.AppAttributes"] = "Serial Attributes",
        ["automated-reports/client-receiving.RecordId"] = "Record ID",
        ["automated-reports/client-receiving.ClientId"] = "Client",
        ["automated-reports/client-receiving.SubclientId"] = "Subclient",
        ["automated-reports/client-receiving.ContractCd"] = "Contract",
        ["automated-reports/client-receiving.IncludeRma"] = "Include RMA",
        ["automated-reports/client-receiving.AppAttributes"] = "Serial Attributes",
        ["client-shipping-markup.ClientId"] = "Client ID",
        ["client-shipping-markup.ContractCd"] = "Contract Code",
        ["client-shipping-markup.ShipCd"] = "Shipping Code",
        ["client-shipping-markup.MarkupPct"] = "Markup Percentage",
        ["vendors.VndrId"] = "Vendor ID",
        ["vendors.VndrName"] = "Vendor Name",
        ["vendors.VndrTypeCd"] = "Vendor Type",
        ["vendors.TermsCd"] = "Terms",
        ["vendors.VndrAddr1"] = "Address 1",
        ["vendors.VndrAddr2"] = "Address 2",
        ["vendors.VndrCity"] = "City",
        ["vendors.VndrState"] = "State",
        ["vendors.VndrZip"] = "ZIP Code",
        ["vendors.VndrCountry"] = "Country",
        ["vendors.VndrPhoneNum"] = "Phone Number",
        ["vendors.VndrPhoneExt"] = "Extension",
        ["vendors.VndrCustId"] = "Customer ID",
        ["vendors.AcctngVndrCd"] = "Accounting Code",
        ["vendors.FedTaxId"] = "Federal Tax ID",
        ["vendors.VndrWebAddr"] = "Web Address",
        ["vendors.VndrEmail"] = "Email",
        ["vendors.VndrOrdEmail"] = "PO Email",
        ["vendors.EnteredDt"] = "Entered Date"
    };

    public static bool IsFlag(string route, string propertyName) =>
        string.Equals(propertyName, ActiveFlag, StringComparison.OrdinalIgnoreCase)
        || (Flags.TryGetValue(route, out var flags) && flags.Contains(propertyName));

    public static string? LabelFor(string route, string propertyName) =>
        TableLabels.GetValueOrDefault($"{route}.{propertyName}") ?? CommonLabels.GetValueOrDefault(propertyName);

    private static IReadOnlySet<string> Set(params string[] names) => new HashSet<string>(names, StringComparer.OrdinalIgnoreCase);
}
