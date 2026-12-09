namespace Acuative.InsideEdge.Application.Interfaces.Integrations;

public sealed record TaxResult(string DocumentCode, decimal TotalTax, IReadOnlyList<TaxLineResult> Lines);
