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
        // ProdInd is not a flag: it holds the PRODIND code C, M, N or T (legacy combo).
        ["contract-coverages"] = Set("MonitoringInd", "DepotInd", "FieldServiceInd", "SoftwareInd", "RemoteMacInd"),
        ["states"] = Set("LatLongInd", "TaxableServiceInd", "TaxableProdInd", "TaxableMaintInd", "TaxableFreightInd"),
        ["country-shipping-requirements"] = Set("ReqInd"),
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

    /// <summary>
    /// Values a new row starts with on the legacy grid (GenericMaintanceForm New, GMF:3838-4091), keyed "route.Property".
    /// Check boxes start checked ("Y") unless their caption is on the legacy exclusion list (GMF:3905-3935), and YesNo
    /// check boxes start unchecked ("N"). Overrides the generated entity default.
    /// </summary>
    public static IReadOnlyDictionary<string, string> Defaults { get; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["service-types.CommonInd"] = "N",
        ["service-types.ReportableInd"] = "N",
        ["service-types.MaintInd"] = "N",
        ["service-types.AutoRmaInd"] = "N",
        ["service-types.StagingInd"] = "N",
        ["service-types.MaintResponseInd"] = "N",
        ["service-types.EmpOrderInd"] = "N",
        ["service-types.VndrOrderInd"] = "N",
        ["service-types.ClientOrderInd"] = "N",
        ["service-types.EngineeringInd"] = "N",
        ["service-types.BillableInd"] = "Y",
        ["service-types.St360ValidInd"] = "Y",
        ["service-types.InternalTktInd"] = "Y",
        ["service-types.CoordInd"] = "Y",
        ["service-types.ImplInd"] = "Y",
        ["service-types.RemoteImplInd"] = "Y",
        ["service-types.AllowDispatchInd"] = "Y",
        ["service-types.AllowRemoteInd"] = "Y",
        ["contract-coverages.MonitoringInd"] = "Y",
        ["contract-coverages.DepotInd"] = "Y",
        ["countries.UsTerritoryInd"] = "Y",
        ["states.LatLongInd"] = "Y",
        ["states.TaxableServiceInd"] = "N",
        ["states.TaxableProdInd"] = "N",
        ["states.TaxableMaintInd"] = "N",
        ["states.TaxableFreightInd"] = "N",
        ["zones.EmpInd"] = "N",
        ["zones.SiteInd"] = "N",
        ["zones.OrdersInd"] = "N",
        ["employee-types.ZoneReqInd"] = "N",
        ["employee-types.DispatchZoneReqInd"] = "N",
        ["reason-codes.CommentsReqInd"] = "N",
        ["billing-periods.ClosedInd"] = "N",
        ["payroll-schedules.ClosedInd"] = "N",
        ["activity-types.WorkTimeInd"] = "Y",
        ["severity-levels.SendResponseAlert"] = "Y",
        ["severity-levels.SendResolveAlert"] = "Y",
        ["product-types.ClientOwnedInd"] = "Y",
        ["product-types.EmpOrderInd"] = "N",
        ["product-types.VndrOrderInd"] = "N",
        ["product-types.ClientOrderInd"] = "N",
        ["product-types.MaintResponseInd"] = "Y",
        ["country-shipping-requirements.ReqInd"] = "Y",
        ["appointment-types.DueTime"] = "00:00:00",
        ["shipping-methods.DiscountPct"] = "0.00",
        ["compensation-types.CompAmt"] = "0.00",
        ["product-market-value-factors.Rate"] = "0.0000"
    };

    /// <summary>Columns the legacy screen requires (mandatory colour) although the request allows them empty, keyed "route.Property".</summary>
    public static IReadOnlySet<string> Required { get; } = Set(
        "states.Zone",
        "severity-levels.ResolveMinutes",
        "client-billing-frequencies.BillingMo",
        "shipping-methods.CarrierCd",
        "shipping-methods.MarkupPct",
        "country-shipping-methods.TransitDays",
        "country-shipping-methods.DiscountPct",
        "country-shipping-requirements.LineItemNum",
        "compensation-types.CompAmt");

    /// <summary>
    /// Columns of the table that the legacy screen does not show, keyed "route.Property". They are left out of the list
    /// and hidden in the form, but their values are sent back unchanged on save (legacy UPDATE does not touch them).
    /// </summary>
    public static IReadOnlySet<string> Hidden { get; } = Set(
        "offices.OfficeAddr1", "offices.OfficeAddr2", "offices.OfficeCity", "offices.OfficeState", "offices.OfficeZip", "offices.OfficeCountry",
        "offices.OfficePhone", "offices.OfficeFax", "offices.OfficeTaxReg", "offices.RemitName", "offices.RemitAddress1", "offices.RemitAddress2",
        "offices.RemitCity", "offices.RemitState", "offices.RemitZip", "offices.RemitCountry", "offices.RemitPhone", "offices.RemitFax",
        "offices.RemitAttn", "offices.RemitEmail", "offices.ServiceRepPhone", "offices.VendorInstructions", "offices.VndrPoAcctngCd",
        "offices.DefaultCurrency", "offices.OfficeName",
        "contract-coverages.ResponseTimeCd", "contract-coverages.CoverageHrs", "contract-coverages.CoverageDays", "contract-coverages.TacSupport",
        "contract-coverages.SpareResponsibility", "contract-coverages.ManagedServiceInd", "contract-coverages.FieldServiceInd",
        "contract-coverages.SoftwareInd", "contract-coverages.RemoteMacInd",
        "countries.PhoneLen", "countries.StateReqInd", "countries.PhoneCode", "countries.RegionCd",
        "reason-codes.ReasonCdSubcategory", "reason-codes.ClientId", "reason-codes.ContractCd", "reason-codes.ClientUid", "reason-codes.SortOrder",
        "status-codes.SortOrder",
        "product-classes.CiTypeDesc", "product-classes.ActiveInd",
        "service-types.TaxCdType", "service-types.ClientPortalUpdateTkt", "service-types.CommentTypePrefix", "service-types.ServiceTypeName",
        "appointment-types.StartTimeMinutes",
        "activity-types.CommentsReq",
        "email-formats.EmailBcc", "email-formats.MimeType",
        "automated-reports/code-off.XmlExportPath", "automated-reports/open-labor.XmlExportPath");

    /// <summary>
    /// Routes of the legacy generic grid (GenericMaintanceForm) whose typed text is upper-cased (CharacterCasing.Upper,
    /// GMF:676-712). Tables with a dedicated legacy form are not listed; their services apply their own rules.
    /// </summary>
    public static IReadOnlySet<string> UpperCaseRoutes { get; } = Set(
        "billing-terms", "service-types", "comment-types", "contact-types", "countries", "packages", "billing-periods", "reason-codes", "states",
        "status-codes", "offices", "zones", "equipment-mountings", "contract-approvals", "contract-coverages", "client-account-types",
        "client-billing-frequencies", "client-billing-types", "client-business-types", "departments", "employee-phone-types", "employee-skills",
        "employee-titles", "employee-types", "credit-card-types", "appointment-types", "labor-classes", "labor-types", "labor-ticket-types",
        "severity-levels", "product-classes", "inventory-tracking-codes", "product-types", "stocking-codes", "carriers", "circuit-interface-types",
        "circuit-signaling-types", "line-number-options", "line-types", "carrier-pic-codes", "vendor-types", "bins", "shipping-carriers",
        "shipping-methods", "ship-to-locations", "ship-via", "country-shipping-methods", "country-shipping-requirements", "compensation-types",
        "holidays", "payroll-schedules", "activity-types", "versions", "app-resources", "email-formats", "product-market-value-factors",
        "unit-cost-adjustments", "automated-reports/client-inventory-levels", "automated-reports/code-off", "automated-reports/open-labor",
        "automated-reports/project-status", "automated-reports/shipped");

    /// <summary>
    /// Exceptions to <see cref="UpperCaseRoutes"/>, keyed "route.Property" or "route.*": lower-cased (to_email and every ship_via
    /// column, GMF:678-686) or kept as typed (bin comments, app_resource values, GMF:688-705; combo columns that store the
    /// display text of a BusinessData list, such as Spare Ind and Labor Provided).
    /// </summary>
    public static IReadOnlyDictionary<string, TextCase> TextCases { get; } = new Dictionary<string, TextCase>(StringComparer.OrdinalIgnoreCase)
    {
        ["ship-via.*"] = TextCase.Lower,
        ["automated-reports/client-inventory-levels.ToEmail"] = TextCase.Lower,
        ["automated-reports/code-off.ToEmail"] = TextCase.Lower,
        ["automated-reports/open-labor.ToEmail"] = TextCase.Lower,
        ["automated-reports/project-status.ToEmail"] = TextCase.Lower,
        ["automated-reports/shipped.ToEmail"] = TextCase.Lower,
        ["bins.Comments"] = TextCase.Keep,
        ["app-resources.VarcharValue"] = TextCase.Keep,
        ["app-resources.TextValue"] = TextCase.Keep,
        ["contract-coverages.ResponseTimeDesc"] = TextCase.Keep,
        ["contract-coverages.SpareDesc"] = TextCase.Keep,
        ["contract-coverages.LaborProvided"] = TextCase.Keep
    };

    /// <summary>
    /// Numeric limits of the legacy grid, keyed "route.Property": digits only (no "-") and the smallint (5030) or tinyint (5036)
    /// maximum the grid checked, or a shorter maximum where the grid limited the typed digits. Max null = only no negatives.
    /// </summary>
    public static IReadOnlyDictionary<string, (decimal Min, decimal? Max)> Ranges { get; } = new Dictionary<string, (decimal Min, decimal? Max)>(StringComparer.OrdinalIgnoreCase)
    {
        ["offices.OfficeLocation"] = (0, 32767),
        ["offices.ParentWhseId"] = (0, 2147483647),
        ["zones.ZoneId"] = (0, 32767),
        ["states.Zone"] = (0, 32767),
        ["states.ZoneGtLatLongLineNum"] = (0, 32767),
        ["states.ZoneLeLatLongLineNum"] = (0, 32767),
        ["states.LatLongLineNum"] = (0, null),
        ["client-billing-frequencies.BillingMo"] = (0, 32767),
        ["product-classes.ProdSkillLevel"] = (0, 32767),
        ["packages.MfgListPrice"] = (0, null),
        ["packages.SalePrice"] = (0, null),
        ["shipping-methods.BusinessDays"] = (0, 127),
        ["payroll-schedules.PayrollNum"] = (0, 127),
        ["unit-cost-adjustments.UnitCostAdjCd"] = (0, 127),
        ["country-shipping-methods.TransitDays"] = (0, 99)
    };

    /// <summary>Shorter text limits of the legacy grid than the column, keyed "route.Property".</summary>
    public static IReadOnlyDictionary<string, int> MaxLengths { get; } = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
    {
        ["shipping-carriers.CarrierWebAddr"] = 25,
        ["email-formats.EmailBody"] = 5000
    };

    public static (decimal Min, decimal? Max)? RangeFor(string route, string propertyName) =>
        Ranges.TryGetValue($"{route}.{propertyName}", out var range) ? range : null;

    public static int? MaxLengthFor(string route, string propertyName) =>
        MaxLengths.TryGetValue($"{route}.{propertyName}", out var length) ? length : null;

    public static string? DefaultFor(string route, string propertyName) => Defaults.GetValueOrDefault($"{route}.{propertyName}");

    public static bool IsRequired(string route, string propertyName) => Required.Contains($"{route}.{propertyName}");

    public static bool IsHidden(string route, string propertyName) => Hidden.Contains($"{route}.{propertyName}");

    /// <summary>How typed text of a column is stored on a legacy grid screen.</summary>
    public static TextCase TextCaseFor(string route, string propertyName) =>
        !UpperCaseRoutes.Contains(route) ? TextCase.Keep
        : TextCases.TryGetValue($"{route}.{propertyName}", out var exact) ? exact
        : TextCases.TryGetValue($"{route}.*", out var all) ? all
        : TextCase.Upper;

    public static bool IsFlag(string route, string propertyName) =>
        string.Equals(propertyName, ActiveFlag, StringComparison.OrdinalIgnoreCase)
        || (Flags.TryGetValue(route, out var flags) && flags.Contains(propertyName));

    public static string? LabelFor(string route, string propertyName) =>
        TableLabels.GetValueOrDefault($"{route}.{propertyName}") ?? CommonLabels.GetValueOrDefault(propertyName);

    private static IReadOnlySet<string> Set(params string[] names) => new HashSet<string>(names, StringComparer.OrdinalIgnoreCase);
}
