namespace Acuative.InsideEdge.Application.Interfaces.Integrations;

public sealed record AddressToVerify(IReadOnlyList<string> Lines, string Country = "USA");
