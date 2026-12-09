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
        ["severity-levels"] = Set("SendResponseAlert", "SendResolveAlert")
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
        ["zones.ZoneDesc"] = "Region Description"
    };

    public static bool IsFlag(string route, string propertyName) =>
        string.Equals(propertyName, ActiveFlag, StringComparison.OrdinalIgnoreCase)
        || (Flags.TryGetValue(route, out var flags) && flags.Contains(propertyName));

    public static string? LabelFor(string route, string propertyName) =>
        TableLabels.GetValueOrDefault($"{route}.{propertyName}") ?? CommonLabels.GetValueOrDefault(propertyName);

    private static IReadOnlySet<string> Set(params string[] names) => new HashSet<string>(names, StringComparer.OrdinalIgnoreCase);
}
