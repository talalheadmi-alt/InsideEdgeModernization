using Acuative.InsideEdge.Application.Interfaces.Integrations;
using Microsoft.Extensions.Options;

namespace Acuative.InsideEdge.Integrations.Avalara;

public sealed class AvalaraTaxCalculator(HttpClient http, IOptions<AvalaraOptions> options) : ITaxCalculator
{
    private readonly HttpClient _http = http;
    private readonly AvalaraOptions _options = options.Value;

    public string Engine => TaxEngines.Avalara;

    public Task<TaxResult> CalculateAsync(TaxRequest request, CancellationToken ct = default) => throw new NotImplementedException();
    public Task CommitAsync(string documentCode, CancellationToken ct = default) => throw new NotImplementedException();
    public Task CancelAsync(string documentCode, CancellationToken ct = default) => throw new NotImplementedException();
}
