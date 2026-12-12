namespace Acuative.InsideEdge.Application.Interfaces.Integrations;

/// <summary>One sales invoice document for a tax engine (legacy Avalara GetTaxRequest).</summary>
public sealed record TaxRequest(
    string DocumentCode,
    DateOnly DocumentDate,
    string CustomerCode,
    string? PurchaseOrderNumber,
    string CurrencyCode,
    bool Commit,
    TaxAddress Origin,
    IReadOnlyList<TaxLine> Lines);
