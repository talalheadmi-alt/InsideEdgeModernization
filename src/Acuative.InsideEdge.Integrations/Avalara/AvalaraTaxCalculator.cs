using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Acuative.InsideEdge.Application.Interfaces.Integrations;
using Microsoft.Extensions.Options;

namespace Acuative.InsideEdge.Integrations.Avalara;

/// <summary>
/// Sales tax through the AvaTax REST v2 API, in place of the legacy AvaTax SOAP adapter (TaxSvc): GetTax is
/// CreateTransaction (SalesInvoice, tax details), PostTax with Commit is CommitTransaction and CancelTax with DocVoided
/// is VoidTransaction. A refused call is a result with the engine's messages, as the SOAP result code was.
/// </summary>
public sealed class AvalaraTaxCalculator(HttpClient http, IOptions<AvalaraOptions> options) : ITaxCalculator
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly AvalaraOptions _options = options.Value;

    public string Engine => TaxEngines.Avalara;

    public async Task<TaxResult> CalculateAsync(TaxRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        EnsureConfigured();

        using var message = Request(HttpMethod.Post, "api/v2/transactions/create?$include=Lines,Details", CreateModel(request, _options.CompanyCode));
        using var response = await http.SendAsync(message, ct);
        if (!response.IsSuccessStatusCode)
        {
            return new TaxResult(request.DocumentCode, false, [], await ErrorMessagesAsync(response, ct));
        }

        var transaction = await response.Content.ReadFromJsonAsync<TransactionModel>(Json, ct)
            ?? throw new InvalidOperationException("Avalara returned an empty transaction.");

        return new TaxResult(
            transaction.Code ?? request.DocumentCode,
            true,
            (transaction.Lines ?? []).Select(l => new TaxLineResult(
                l.LineNumber ?? string.Empty,
                l.TaxCode ?? string.Empty,
                l.Tax,
                l.TaxableAmount,
                (l.Details ?? []).Select(d => new TaxDetail(d.JurisType ?? string.Empty, d.Country ?? string.Empty, d.Tax)).ToList()))
                .ToList(),
            []);
    }

    public Task CommitAsync(string documentCode, CancellationToken ct = default) =>
        SendDocumentAsync(documentCode, "commit", new { commit = true }, ct);

    public Task CancelAsync(string documentCode, CancellationToken ct = default) =>
        SendDocumentAsync(documentCode, "void", new { code = "DocVoided" }, ct);

    /// <summary>The CreateTransaction model of a legacy GetTaxRequest (DocType SalesInvoice, DetailLevel Tax).</summary>
    public static object CreateModel(TaxRequest request, string companyCode) => new
    {
        type = "SalesInvoice",
        companyCode,
        code = request.DocumentCode,
        date = request.DocumentDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        customerCode = request.CustomerCode,
        purchaseOrderNo = request.PurchaseOrderNumber,
        currencyCode = request.CurrencyCode,
        commit = request.Commit,
        addresses = new { shipFrom = Address(request.Origin) },
        lines = request.Lines.Select(l => new
        {
            number = l.LineNumber,
            quantity = l.Quantity,
            amount = l.Amount,
            taxCode = l.TaxCode,
            itemCode = l.ItemCode,
            ref1 = l.Ref1,
            ref2 = l.Ref2,
            exemptionCode = NullIfEmpty(l.ExemptionNumber),
            customerUsageType = NullIfEmpty(l.CustomerUsageType),
            addresses = new { shipFrom = l.Origin is null ? null : Address(l.Origin), shipTo = Address(l.Destination) },
        }).ToList(),
    };

    private async Task SendDocumentAsync(string documentCode, string action, object body, CancellationToken ct)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(documentCode);
        EnsureConfigured();

        var path = $"api/v2/companies/{Uri.EscapeDataString(_options.CompanyCode)}/transactions/{Uri.EscapeDataString(documentCode)}/{action}";
        using var message = Request(HttpMethod.Post, path, body);
        using var response = await http.SendAsync(message, ct);
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(
                $"Avalara could not {action} document {documentCode}: {string.Join(" ", await ErrorMessagesAsync(response, ct))}");
        }
    }

    private HttpRequestMessage Request(HttpMethod method, string path, object body)
    {
        var message = new HttpRequestMessage(method, path) { Content = JsonContent.Create(body, options: Json) };
        message.Headers.Authorization = new AuthenticationHeaderValue(
            "Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes($"{_options.AccountId}:{_options.LicenseKey}")));
        return message;
    }

    private void EnsureConfigured()
    {
        if (!_options.IsConfigured)
        {
            throw new InvalidOperationException("Avalara sales tax is not configured.");
        }
    }

    private static object Address(TaxAddress address) => new
    {
        line1 = address.Line1.Trim(),
        line2 = NullIfEmpty(address.Line2?.Trim()),
        city = address.City.Trim(),
        region = address.Region.Trim(),
        postalCode = address.PostalCode.Trim(),
        country = address.Country.Trim(),
    };

    private static string? NullIfEmpty(string? value) => string.IsNullOrEmpty(value) ? null : value;

    /// <summary>Each message as legacy RaiseError listed it: code, summary, what it refers to, severity, details.</summary>
    private static async Task<IReadOnlyList<string>> ErrorMessagesAsync(HttpResponseMessage response, CancellationToken ct)
    {
        try
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorReply>(Json, ct);
            var details = error?.Error?.Details;
            if (details is { Count: > 0 })
            {
                return details.Select(d =>
                    $"Status Code: {d.Code}\r\nSummary: {d.Message}\r\nRefersTo: {d.RefersTo}\r\nSeverity: {d.Severity}\r\nDetails: {d.Description}").ToList();
            }

            if (!string.IsNullOrWhiteSpace(error?.Error?.Message))
            {
                return [$"Status Code: {error.Error.Code}\r\nSummary: {error.Error.Message}"];
            }
        }
        catch (JsonException)
        {
        }

        return [$"Avalara answered {(int)response.StatusCode} {response.ReasonPhrase}."];
    }

    private sealed record TransactionModel(string? Code, IReadOnlyList<LineModel>? Lines);

    private sealed record LineModel(string? LineNumber, string? TaxCode, decimal Tax, decimal TaxableAmount, IReadOnlyList<DetailModel>? Details);

    private sealed record DetailModel(string? JurisType, string? Country, decimal Tax);

    private sealed record ErrorReply(ErrorModel? Error);

    private sealed record ErrorModel(string? Code, string? Message, IReadOnlyList<ErrorDetail>? Details);

    private sealed record ErrorDetail(string? Code, string? Message, string? Description, string? RefersTo, string? Severity);
}
