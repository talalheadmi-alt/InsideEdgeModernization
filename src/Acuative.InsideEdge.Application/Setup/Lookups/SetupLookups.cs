namespace Acuative.InsideEdge.Application.Setup.Lookups;

/// <summary>A setup table used as a dropdown source: the column stored in other tables and the column shown.</summary>
public sealed record LookupTarget(string Route, string ValueProperty, string LabelProperty);

/// <summary>One dropdown option.</summary>
public sealed record LookupItem(object Value, string Label);

/// <summary>
/// A legacy combo filled from a BusinessData.xml root (the Business Data Maintenance store). The column stores the
/// VALUE_MEMBER, or the DISPLAY_MEMBER when <paramref name="StoresDisplay"/> is set (the legacy combo kept the shown text).
/// </summary>
public sealed record BusinessDataList(string Root, bool StoresDisplay)
{
    public const string RoutePrefix = "business-data/";

    /// <summary>Lookup route served by /api/setup/lookups: "business-data/{ROOT}" or "business-data/{ROOT}/display".</summary>
    public string Route => RoutePrefix + Root + (StoresDisplay ? "/display" : string.Empty);

    /// <summary>Parses a lookup route; null when it is not a business data list.</summary>
    public static BusinessDataList? FromRoute(string? route)
    {
        var trimmed = route?.Trim().Trim('/');
        if (trimmed is null || !trimmed.StartsWith(RoutePrefix, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var parts = trimmed[RoutePrefix.Length..].Split('/');
        return parts switch
        {
            [{ Length: > 0 } root] => new BusinessDataList(root, false),
            [{ Length: > 0 } root, var mode] when mode.Equals("display", StringComparison.OrdinalIgnoreCase) => new BusinessDataList(root, true),
            _ => null
        };
    }
}

/// <summary>
/// A legacy combo whose rows were written in the screen code (a DataTable built in the form), not read from a table.
/// The column stores the code itself; the blank row of the legacy combo is the empty value.
/// </summary>
public sealed record FixedList(string Name, IReadOnlyList<string> Values)
{
    public const string RoutePrefix = "fixed/";

    /// <summary>Lookup route served by /api/setup/lookups: "fixed/{name}".</summary>
    public string Route => RoutePrefix + Name;

    /// <summary>True for an empty value or one of the listed codes (case is ignored; the grid upper-cased it).</summary>
    public bool Allows(string? value) =>
        string.IsNullOrWhiteSpace(value) || Values.Contains(value.Trim(), StringComparer.OrdinalIgnoreCase);
}

/// <summary>
/// Which setup fields hold a code of another setup table (first release: the 13 high-confidence links).
/// Keys are "route.Property" with the C# property names of the generated DTOs; a unit test checks them.
/// </summary>
public static class SetupLookups
{
    public static IReadOnlyDictionary<string, LookupTarget> Targets { get; } = new Dictionary<string, LookupTarget>(StringComparer.OrdinalIgnoreCase)
    {
        ["countries"] = new("countries", "CountryCode", "CountryName"),
        ["zones"] = new("zones", "ZoneId", "ZoneDesc"),
        ["shipping-methods"] = new("shipping-methods", "ShipCd", "ShipDesc"),
        ["shipping-carriers"] = new("shipping-carriers", "CarrierCd", "CarrierDesc"),
        ["carriers"] = new("carriers", "CarrierId", "CarrierName"),
        ["employee-types"] = new("employee-types", "EmpTypeCd", "EmpTypeDesc"),
        ["labor-ticket-types"] = new("labor-ticket-types", "OrderLaborTypeCd", "OrderLaborTypeDesc")
    };

    /// <summary>"route.Property" of the source field -> route of the lookup table.</summary>
    public static IReadOnlyDictionary<string, string> Fields { get; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["states.Country"] = "countries",
        ["offices.OfficeCountry"] = "countries",
        ["offices.RemitCountry"] = "countries",
        ["carriers.CarrierCountry"] = "countries",
        ["country-shipping-methods.Country"] = "countries",
        ["country-shipping-requirements.Country"] = "countries",
        ["states.Zone"] = "zones",
        ["country-shipping-methods.ShipCd"] = "shipping-methods",
        ["shipping-methods.CarrierCd"] = "shipping-carriers",
        ["ship-via.CarrierCd"] = "shipping-carriers",
        ["carrier-pic-codes.CarrierId"] = "carriers",
        ["automated-reports/project-status.EmpTypeCd"] = "employee-types"
    };

    /// <summary>"route.Property" of a field whose legacy combo had hard-coded rows -> the list.</summary>
    public static IReadOnlyDictionary<string, FixedList> FixedFields { get; } = new Dictionary<string, FixedList>(StringComparer.OrdinalIgnoreCase)
    {
        // Service Types: Default Order Labor Type Cd offers blank, LAB and REM only (GenericMaintanceForm, ClientServiceTypeColumns).
        ["service-types.DefOrderLaborTypeCd"] = new("order-labor-types", ["LAB", "REM"])
    };

    /// <summary>"route.Property" of a field whose legacy screen used a BusinessData.xml combo -> the list.</summary>
    public static IReadOnlyDictionary<string, BusinessDataList> ListFields { get; } = new Dictionary<string, BusinessDataList>(StringComparer.OrdinalIgnoreCase)
    {
        ["contract-coverages.ProdInd"] = new("PRODIND", false),
        ["contract-coverages.SpareDesc"] = new("SPAREIND", true),
        ["contract-coverages.LaborProvided"] = new("LABORPROVIDED", true),
        ["comment-types.ProgramInd"] = new("PROGRAM", false),
        ["reason-codes.ReasonCdCategory"] = new("CDCATGRY", false),
        ["client-billing-frequencies.BillingTypeInd"] = new("BILLINGFREQIND", false),
        ["client-billing-types.BillingTypeInd"] = new("BILLINGIND", false),
        ["service-types.TktTypeInd"] = new("TKTIND", true),
        ["billing-periods.PeriodYr"] = new("YEAR", true),
        ["billing-periods.PeriodMo"] = new("MONTH", true),
        ["product-market-value-factors.TermYear"] = new("TERMYEAR", true),
        ["automated-reports/client-inventory-levels.RptFreq"] = new("CLNINVFREQ", false),
        ["automated-reports/code-off.RptFreq"] = new("CLNINVFREQ", false),
        ["automated-reports/open-labor.RptFreq"] = new("CLNINVFREQ", false),
        ["automated-reports/project-status.RptFreq"] = new("CLNINVFREQ", false),
        ["automated-reports/shipped.RptFreq"] = new("CLNINVFREQ", false),
        ["automated-reports/client-inventory-levels.RptFormat"] = new("CLNINVTYPE", true),
        ["automated-reports/code-off.RptFormat"] = new("CLNINVTYPE", true),
        ["automated-reports/open-labor.RptFormat"] = new("CLNINVTYPE", true),
        ["automated-reports/project-status.RptFormat"] = new("CLNINVTYPE", true),
        ["automated-reports/shipped.RptFormat"] = new("CLNINVTYPE", true)
    };

    public const int DefaultTake = 20;
    public const int MaxTake = 100;

    public static LookupTarget? FindTarget(string? route) =>
        string.IsNullOrWhiteSpace(route) ? null : Targets.GetValueOrDefault(route.Trim().Trim('/'));

    /// <summary>The lookup route of a field, or null when the field is a plain input.</summary>
    public static string? RouteFor(string tableRoute, string propertyName) =>
        Fields.GetValueOrDefault($"{tableRoute}.{propertyName}")
        ?? ListFor(tableRoute, propertyName)?.Route
        ?? FixedFor(tableRoute, propertyName)?.Route;

    /// <summary>The hard-coded legacy list of a field, or null.</summary>
    public static FixedList? FixedFor(string tableRoute, string propertyName) =>
        FixedFields.GetValueOrDefault($"{tableRoute}.{propertyName}");

    /// <summary>A hard-coded list by its lookup route ("fixed/{name}"), or null.</summary>
    public static FixedList? FindFixed(string? route)
    {
        var trimmed = route?.Trim().Trim('/');
        return trimmed is null
            ? null
            : FixedFields.Values.FirstOrDefault(list => list.Route.Equals(trimmed, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>The BusinessData.xml list of a field, or null.</summary>
    public static BusinessDataList? ListFor(string tableRoute, string propertyName) =>
        ListFields.GetValueOrDefault($"{tableRoute}.{propertyName}");
}
