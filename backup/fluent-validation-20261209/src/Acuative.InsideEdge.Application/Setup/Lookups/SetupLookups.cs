namespace Acuative.InsideEdge.Application.Setup.Lookups;

/// <summary>A setup table used as a dropdown source: the column stored in other tables and the column shown.</summary>
public sealed record LookupTarget(string Route, string ValueProperty, string LabelProperty);

/// <summary>One dropdown option.</summary>
public sealed record LookupItem(object Value, string Label);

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
        ["automated-reports/project-status.EmpTypeCd"] = "employee-types",
        ["service-types.DefOrderLaborTypeCd"] = "labor-ticket-types"
    };

    public const int DefaultTake = 20;
    public const int MaxTake = 100;

    public static LookupTarget? FindTarget(string? route) =>
        string.IsNullOrWhiteSpace(route) ? null : Targets.GetValueOrDefault(route.Trim().Trim('/'));

    /// <summary>The lookup route of a field, or null when the field is a plain input.</summary>
    public static string? RouteFor(string tableRoute, string propertyName) =>
        Fields.GetValueOrDefault($"{tableRoute}.{propertyName}");
}
