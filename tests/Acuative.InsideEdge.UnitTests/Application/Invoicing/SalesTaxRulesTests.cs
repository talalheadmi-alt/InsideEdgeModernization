using Acuative.InsideEdge.Application.Interfaces.Integrations;
using Acuative.InsideEdge.Application.Invoicing.Services;
using static Acuative.InsideEdge.UnitTests.Application.Invoicing.InvoiceTaxTestData;

namespace Acuative.InsideEdge.UnitTests.Application.Invoicing;

/// <summary>Legacy SaleTaxComponent: documents, line numbers, exemptions, ticket totals and Canadian GST/PST.</summary>
public sealed class SalesTaxRulesTests
{
    [Fact]
    public void An_invoice_within_the_limit_is_one_document_coded_with_the_invoice_number()
    {
        var documents = SalesTaxRules.BuildDocuments(Invoice, Warehouse, [Line(1), Line(2)], maxLines: 3000, autoCommit: true, "USD");

        var document = Assert.Single(documents);
        Assert.Equal("150148", document.DocumentCode);
        Assert.Equal(new DateOnly(2026, 11, 30), document.DocumentDate);
        Assert.Equal("19-C1", document.CustomerCode);
        Assert.Equal("PO-77", document.PurchaseOrderNumber);
        Assert.Equal("USD", document.CurrencyCode);
        Assert.True(document.Commit);
        Assert.Same(Warehouse, document.Origin);
        Assert.Equal(["01-9001-L-1", "02-9001-L-2"], document.Lines.Select(l => l.LineNumber));
    }

    [Fact]
    public void An_invoice_over_the_limit_is_sent_as_numbered_uncommitted_parts_with_lines_numbered_per_part()
    {
        var lines = Enumerable.Range(1, 23).Select(t => Line(t)).ToList();

        var documents = SalesTaxRules.BuildDocuments(Invoice, Warehouse, lines, maxLines: 2, autoCommit: true, "USD");

        Assert.Equal(12, documents.Count);
        Assert.Equal("150148-01", documents[0].DocumentCode);
        Assert.Equal("150148-10", documents[9].DocumentCode);
        Assert.Equal("150148-12", documents[11].DocumentCode);
        Assert.All(documents, d => Assert.False(d.Commit));
        Assert.Equal(["01-9001-L-3", "02-9001-L-4"], documents[1].Lines.Select(l => l.LineNumber));
        Assert.Equal(["01-9001-L-23"], documents[11].Lines.Select(l => l.LineNumber));
    }

    [Fact]
    public void A_limit_of_zero_means_the_legacy_default_of_3000()
    {
        var lines = Enumerable.Range(1, 5).Select(t => Line(t)).ToList();
        Assert.Single(SalesTaxRules.BuildDocuments(Invoice, Warehouse, lines, maxLines: 0, autoCommit: false, "USD"));
    }

    [Theory]
    [InlineData(1, "01-9001-L-501")]
    [InlineData(9, "09-9001-L-501")]
    [InlineData(10, "10-9001-L-501")]
    [InlineData(123, "123-9001-L-501")]
    public void Line_numbers_are_zero_padded_below_ten(int position, string expected) =>
        Assert.Equal(expected, SalesTaxRules.LineNumber(Line(), position));

    [Fact]
    public void A_line_carries_codes_amounts_references_and_the_site_as_destination()
    {
        var line = SalesTaxRules.BuildLine(Line(), 1);

        Assert.Equal("SE020100", line.TaxCode);
        Assert.Equal("LABOR", line.ItemCode);
        Assert.Equal(2m, line.Quantity);
        Assert.Equal(120.50m, line.Amount);
        Assert.Equal("9001", line.Ref1);
        Assert.Equal("501", line.Ref2);
        Assert.Equal(new TaxAddress("1 Main St", "", "Dallas", "TX ", "75201", "US"), line.Destination);
        Assert.Null(line.Origin);
        Assert.Equal("", line.ExemptionNumber);
        Assert.Equal("", line.CustomerUsageType);
    }

    [Fact]
    public void A_labor_line_ships_from_the_site()
    {
        var line = SalesTaxRules.BuildLine(Line() with { OrderLaborTypeCode = "LAB" }, 1);
        Assert.Equal(line.Destination, line.Origin);
    }

    [Fact]
    public void A_line_without_a_completed_quantity_fails_the_invoice() =>
        Assert.Throws<InvalidOperationException>(() => SalesTaxRules.BuildLine(Line() with { QuantityCompleted = null }, 1));

    [Theory]
    // Override E exempts the whole invoice, whatever the other exemptions.
    [InlineData("E", "R-1", "1", "CC-9", "SINGLE INVOICE EXEMPTION", "")]
    // Override T taxes the line, whatever the other exemptions.
    [InlineData("T", "R-1", "1", "CC-9", "", "")]
    // No override: reseller, then site, then client contract, each replacing the one before.
    [InlineData("", "0", "0", "0", "", "")]
    [InlineData("", " R-1 ", "0", "0", "R-1", "")]
    [InlineData("", "R-1", "1", "0", "19-C1-Site Tax Exemption", "")]
    [InlineData("", "R-1", "1", "CC-9", "CC-9", "A")]
    // A missing reseller exemption is read as empty text, which is not "0": an empty exemption number.
    [InlineData("", "", "0", "0", "", "")]
    public void Exemptions_follow_the_legacy_order(
        string overrideType, string reseller, string site, string clientContract, string exemption, string usageType)
    {
        var source = Line() with
        {
            TaxOverrideType = overrideType,
            ResellerExempt = reseller,
            SiteExempt = site,
            ClientContractExempt = clientContract,
            SiteState = "HI ",
        };

        var line = SalesTaxRules.BuildLine(source, 1);

        Assert.Equal(exemption, line.ExemptionNumber);
        Assert.Equal(usageType, line.CustomerUsageType);
    }

    [Theory]
    [InlineData("CA", "ON", 7, "C")]
    [InlineData("US", "HI", 51, "A")]
    [InlineData("US", "HI", 101, "A")]
    [InlineData("US", "HI", 19, "A")]
    [InlineData("US", "HI", 20, "")]
    [InlineData("US", "TX", 19, "")]
    public void Client_contract_exemptions_set_the_usage_type_for_canada_and_some_hawaii_clients(
        string country, string state, int client, string usageType)
    {
        var line = SalesTaxRules.BuildLine(
            Line() with { ClientContractExempt = "CC-9", SiteCountry = country + " ", SiteState = state + " ", ClientId = client }, 1);

        Assert.Equal("CC-9", line.ExemptionNumber);
        Assert.Equal(usageType, line.CustomerUsageType);
    }

    [Fact]
    public void Ticket_totals_round_each_line_to_cents_then_sum_per_ticket_across_parts()
    {
        var results = new[]
        {
            Result("150148-01", Taxed("01-9001-L-501", 1.005m, 10.004m), Taxed("02-9001-P-502", 2m, 20m)),
            Result("150148-02", Taxed("01-9001-L-501", 1.015m, 10.006m)),
        };

        var totals = SalesTaxRules.TicketTotals(results);

        Assert.Equal(2, totals.Count);
        var labor = totals.Single(t => t.TicketType == "L");
        Assert.Equal(("150148", 9001, 501), (labor.DocumentCode, labor.OrderNumber, labor.TicketNumber));
        // Banker's rounding, as legacy Math.Round: 1.005 -> 1.00 and 1.015 -> 1.02; 10.004 -> 10.00, 10.006 -> 10.01.
        Assert.Equal(2.02m, labor.Tax);
        Assert.Equal(20.01m, labor.Taxable);
        Assert.Equal(2m, totals.Single(t => t.TicketType == "P").Tax);
    }

    [Fact]
    public void A_line_number_the_invoice_did_not_send_is_refused() =>
        Assert.Throws<InvalidOperationException>(() => SalesTaxRules.TicketTotals([Result("150148", Taxed("bogus", 1, 1))]));

    [Fact]
    public void Canada_totals_split_country_gst_and_province_pst_per_canadian_ticket()
    {
        var results = new[]
        {
            Result("150148",
                Taxed("01-9001-L-501", 13m, 100m, details: [new TaxDetail("Country", "CA", 5m), new TaxDetail("State", "CA", 8m)]),
                Taxed("02-9001-L-501", 1.3m, 10m, details: [new TaxDetail("Country", "CA", 0.5m), new TaxDetail("State", "CA", 0.8m)]),
                Taxed("03-9001-P-502", 5m, 100m, details: [new TaxDetail("Country", "CA", 5m)]),
                Taxed("04-9002-L-600", 8m, 100m, details: [new TaxDetail("State", "US", 8m)])),
        };

        var totals = SalesTaxRules.CanadaTotals(results);

        Assert.Equal(2, totals.Count);
        var labor = totals.Single(t => t.TicketNumber == 501);
        Assert.Equal((5.5m, 8.8m), (labor.Gst, labor.Pst));
        var product = totals.Single(t => t.TicketNumber == 502);
        Assert.Equal(5m, product.Gst);
        Assert.Null(product.Pst);
    }

    [Fact]
    public void No_canadian_jurisdiction_means_no_canada_totals() =>
        Assert.Empty(SalesTaxRules.CanadaTotals([Result("150148", Taxed("01-9001-L-501", 1m, 10m, details: [new TaxDetail("State", "US", 1m)]))]));

    [Fact]
    public void Invalid_tax_codes_are_matched_case_insensitively()
    {
        var results = new[] { Result("150148", Taxed("01-9001-L-501", 0m, 0m, code: "u0000000")) };
        Assert.NotNull(SalesTaxRules.FirstInvalidLine(results, ["U0000000"]));
        Assert.Null(SalesTaxRules.FirstInvalidLine(results, ["X1"]));
    }
}
