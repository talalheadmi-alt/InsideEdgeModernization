using Acuative.InsideEdge.Application.Interfaces.Integrations;
using Microsoft.Extensions.Options;

namespace Acuative.InsideEdge.Integrations.EzTax;

public sealed class EzTaxCalculator(IOptions<EzTaxOptions> options) : ITaxCalculator
{
    private readonly EzTaxOptions _options = options.Value;

    public string Engine => TaxEngines.EzTax;

    public Task<TaxResult> CalculateAsync(TaxRequest request, CancellationToken ct = default) => throw new NotImplementedException();
    public Task CommitAsync(string documentCode, CancellationToken ct = default) => throw new NotImplementedException();
    public Task CancelAsync(string documentCode, CancellationToken ct = default) => throw new NotImplementedException();
}
