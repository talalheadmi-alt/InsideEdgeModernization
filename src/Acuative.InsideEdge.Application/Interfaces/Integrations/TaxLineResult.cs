namespace Acuative.InsideEdge.Application.Interfaces.Integrations;

public sealed record TaxLineResult(string LineNumber, string TaxCode, decimal Tax, decimal Taxable, IReadOnlyList<TaxDetail> Details);
