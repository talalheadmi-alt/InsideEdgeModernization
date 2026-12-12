namespace Acuative.InsideEdge.Application.Interfaces.Integrations;

/// <summary>
/// One line of a <see cref="TaxRequest"/>. Origin is set only when the line ships from somewhere other than the
/// document origin; ExemptionNumber and CustomerUsageType are empty when the line is not exempt.
/// </summary>
public sealed record TaxLine(
    string LineNumber,
    string TaxCode,
    string ItemCode,
    decimal Quantity,
    decimal Amount,
    string Ref1,
    string Ref2,
    TaxAddress Destination,
    TaxAddress? Origin = null,
    string ExemptionNumber = "",
    string CustomerUsageType = "");
