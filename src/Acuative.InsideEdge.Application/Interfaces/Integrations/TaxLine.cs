namespace Acuative.InsideEdge.Application.Interfaces.Integrations;

public sealed record TaxLine(string LineNumber, string TaxCode, decimal Amount, decimal Quantity = 1);
