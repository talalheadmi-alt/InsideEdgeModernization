namespace Acuative.InsideEdge.Application.Interfaces.Integrations;

public sealed record TaxRequest(
    string DocumentCode,
    DateOnly DocumentDate,
    TaxAddress Origin,
    TaxAddress Destination,
    IReadOnlyList<TaxLine> Lines,
    bool IsAdjustment = false);
