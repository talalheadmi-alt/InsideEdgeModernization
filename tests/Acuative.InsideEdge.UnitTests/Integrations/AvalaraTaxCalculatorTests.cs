using System.Net;
using System.Text;
using System.Text.Json;
using Acuative.InsideEdge.Application.Interfaces.Integrations;
using Acuative.InsideEdge.Integrations.Avalara;
using Microsoft.Extensions.Options;

namespace Acuative.InsideEdge.UnitTests.Integrations;

/// <summary>The AvaTax REST v2 client that replaces the legacy SOAP TaxSvc: request shape, reply mapping, errors.</summary>
public sealed class AvalaraTaxCalculatorTests
{
    private const string Created = """
        {
          "code": "150148",
          "lines": [{
            "lineNumber": "01-9001-L-501", "taxCode": "SE020100", "tax": 9.94, "taxableAmount": 120.5,
            "details": [
              { "jurisType": "State", "country": "US", "tax": 7.53 },
              { "jurisType": "City", "country": "US", "tax": 2.41 }
            ]
          }]
        }
        """;

    private readonly CarrierHandler _handler = new();

    private static readonly TaxRequest Request = new(
        "150148",
        new DateOnly(2026, 11, 30),
        "19-C1",
        "PO-77",
        "USD",
        true,
        new TaxAddress("30 Two Bridges Rd", null, "Fairfield", "NJ ", "07004", "US "),
        [
            new TaxLine("01-9001-L-501", "SE020100", "LABOR", 2m, 120.50m, "9001", "501",
                new TaxAddress("1 Main St", "", "Honolulu", "HI ", "96813", "US"),
                ExemptionNumber: "CC-9", CustomerUsageType: "A"),
        ]);

    [Fact]
    public async Task A_document_is_created_as_a_sales_invoice_with_basic_auth_and_mapped_back()
    {
        _handler.On(HttpMethod.Post, "/api/v2/transactions/create", HttpStatusCode.Created, Created);

        var result = await Calculator().CalculateAsync(Request);

        Assert.True(result.Succeeded);
        var line = Assert.Single(result.Lines);
        Assert.Equal(("01-9001-L-501", "SE020100", 9.94m, 120.5m), (line.LineNumber, line.TaxCode, line.Tax, line.Taxable));
        Assert.Equal([("State", "US", 7.53m), ("City", "US", 2.41m)], line.Details.Select(d => (d.JurisdictionType, d.Country, d.Tax)));

        var (request, body) = Assert.Single(_handler.Requests);
        Assert.Equal("$include=Lines,Details", Uri.UnescapeDataString(request.RequestUri!.Query.TrimStart('?')));
        Assert.Equal("Basic", request.Headers.Authorization!.Scheme);
        Assert.Equal("acct:key", Encoding.UTF8.GetString(Convert.FromBase64String(request.Headers.Authorization.Parameter!)));

        using var json = JsonDocument.Parse(body);
        var root = json.RootElement;
        Assert.Equal("SalesInvoice", root.GetProperty("type").GetString());
        Assert.Equal("ACU", root.GetProperty("companyCode").GetString());
        Assert.Equal("150148", root.GetProperty("code").GetString());
        Assert.Equal("2026-11-30", root.GetProperty("date").GetString());
        Assert.Equal("19-C1", root.GetProperty("customerCode").GetString());
        Assert.Equal("PO-77", root.GetProperty("purchaseOrderNo").GetString());
        Assert.True(root.GetProperty("commit").GetBoolean());
        Assert.Equal("NJ", root.GetProperty("addresses").GetProperty("shipFrom").GetProperty("region").GetString());
        var sent = root.GetProperty("lines")[0];
        Assert.Equal("01-9001-L-501", sent.GetProperty("number").GetString());
        Assert.Equal(120.50m, sent.GetProperty("amount").GetDecimal());
        Assert.Equal("CC-9", sent.GetProperty("exemptionCode").GetString());
        Assert.Equal("A", sent.GetProperty("customerUsageType").GetString());
        Assert.Equal("HI", sent.GetProperty("addresses").GetProperty("shipTo").GetProperty("region").GetString());
        Assert.Equal(JsonValueKind.Null, sent.GetProperty("addresses").GetProperty("shipFrom").ValueKind);
    }

    [Fact]
    public async Task A_refused_document_is_a_failed_result_with_the_engine_messages()
    {
        _handler.On(HttpMethod.Post, "/api/v2/transactions/create", HttpStatusCode.BadRequest, """
            { "error": { "code": "AddressRangeError", "message": "Address not geocoded.",
              "details": [{ "code": "AddressRangeError", "message": "The address is out of range.", "description": "Check the number.",
                            "refersTo": "Lines[0].Addresses.ShipTo", "severity": "Error" }] } }
            """);

        var result = await Calculator().CalculateAsync(Request);

        Assert.False(result.Succeeded);
        Assert.Empty(result.Lines);
        var message = Assert.Single(result.Messages);
        Assert.Contains("Status Code: AddressRangeError", message);
        Assert.Contains("RefersTo: Lines[0].Addresses.ShipTo", message);
    }

    [Fact]
    public async Task An_outage_without_an_error_body_still_explains_itself()
    {
        _handler.On(HttpMethod.Post, "/api/v2/transactions/create", () => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));

        var result = await Calculator().CalculateAsync(Request);

        Assert.False(result.Succeeded);
        Assert.Contains("503", Assert.Single(result.Messages));
    }

    [Fact]
    public async Task Commit_and_void_address_the_company_document()
    {
        _handler.On(HttpMethod.Post, "/api/v2/companies/ACU/transactions/", HttpStatusCode.OK, "{}");

        await Calculator().CommitAsync("150148-01");
        await Calculator().CancelAsync("150148-01");

        Assert.Equal("/api/v2/companies/ACU/transactions/150148-01/commit", _handler.Requests[0].Request.RequestUri!.AbsolutePath);
        Assert.Contains("\"commit\":true", _handler.Requests[0].Body);
        Assert.Equal("/api/v2/companies/ACU/transactions/150148-01/void", _handler.Requests[1].Request.RequestUri!.AbsolutePath);
        Assert.Contains("\"code\":\"DocVoided\"", _handler.Requests[1].Body);
    }

    [Fact]
    public async Task A_refused_commit_throws()
    {
        _handler.On(HttpMethod.Post, "/api/v2/companies/ACU/transactions/", HttpStatusCode.NotFound, """{ "error": { "code": "EntityNotFoundError", "message": "Document not found." } }""");

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => Calculator().CommitAsync("150148"));
        Assert.Contains("EntityNotFoundError", error.Message);
    }

    [Theory]
    [InlineData(false, "https://sandbox-rest.avatax.com", "acct", "key", "ACU")]
    [InlineData(true, "", "acct", "key", "ACU")]
    [InlineData(true, "https://sandbox-rest.avatax.com", "", "key", "ACU")]
    [InlineData(true, "https://sandbox-rest.avatax.com", "acct", "", "ACU")]
    [InlineData(true, "https://sandbox-rest.avatax.com", "acct", "key", "")]
    public async Task An_unconfigured_calculator_refuses_without_calling_avalara(bool enabled, string url, string account, string key, string company)
    {
        var calculator = Calculator(new AvalaraOptions { Enabled = enabled, BaseUrl = url, AccountId = account, LicenseKey = key, CompanyCode = company });

        await Assert.ThrowsAsync<InvalidOperationException>(() => calculator.CalculateAsync(Request));
        Assert.Empty(_handler.Requests);
    }

    private AvalaraTaxCalculator Calculator(AvalaraOptions? options = null) =>
        new(new HttpClient(_handler, disposeHandler: false) { BaseAddress = new Uri("https://sandbox-rest.avatax.com/") },
            Options.Create(options ?? new AvalaraOptions
            {
                Enabled = true, BaseUrl = "https://sandbox-rest.avatax.com", AccountId = "acct", LicenseKey = "key", CompanyCode = "ACU",
            }));
}
