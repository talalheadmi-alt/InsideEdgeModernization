namespace Acuative.InsideEdge.Application.Interfaces.Integrations;

/// <summary>The engine's answer for one document. Lines are empty and Messages say why when it did not succeed.</summary>
public sealed record TaxResult(string DocumentCode, bool Succeeded, IReadOnlyList<TaxLineResult> Lines, IReadOnlyList<string> Messages)
{
    public decimal TotalTax => Lines.Sum(l => l.Tax);
}
