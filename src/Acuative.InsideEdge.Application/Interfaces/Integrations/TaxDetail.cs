namespace Acuative.InsideEdge.Application.Interfaces.Integrations;

/// <summary>The tax of one jurisdiction on a line: JurisdictionType is Country, State, County, City or Special.</summary>
public sealed record TaxDetail(string JurisdictionType, string Country, decimal Tax);
