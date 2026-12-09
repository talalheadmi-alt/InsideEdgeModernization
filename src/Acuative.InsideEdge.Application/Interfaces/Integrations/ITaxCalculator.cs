namespace Acuative.InsideEdge.Application.Interfaces.Integrations;

public interface ITaxCalculator
{
    string Engine { get; }

    Task<TaxResult> CalculateAsync(TaxRequest request, CancellationToken ct = default);
    Task CommitAsync(string documentCode, CancellationToken ct = default);
    Task CancelAsync(string documentCode, CancellationToken ct = default);
}
