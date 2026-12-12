using Acuative.InsideEdge.Application.Interfaces.Integrations;
using Acuative.InsideEdge.Application.Invoicing;
using Acuative.InsideEdge.Application.Invoicing.Services;
using Microsoft.Extensions.Options;
using static Acuative.InsideEdge.UnitTests.Application.Invoicing.InvoiceTaxTestData;

namespace Acuative.InsideEdge.UnitTests.Application.Invoicing;

/// <summary>Legacy SaleTaxComponent.ApplyAvaTax: the tax call, part commits, invalid codes and what is saved.</summary>
public sealed class AvalaraInvoiceTaxEngineTests
{
    private readonly FakeInvoiceTaxStore _store = new();
    private readonly FakeTaxCalculator _calculator = new();
    private readonly InvoiceTaxOptions _options = new() { PostToAvalaraSalesTax = true };

    [Fact]
    public async Task One_document_is_taxed_with_auto_commit_and_its_tickets_tax_saved()
    {
        Assert.True(await Engine().ApplyAsync(150148, [Line(501), Line(502, "P")], 77));

        var document = Assert.Single(_calculator.Calculated);
        Assert.True(document.Commit);
        Assert.Empty(_calculator.Committed);
        var saved = Assert.Single(_store.SavedSalesTax);
        Assert.Equal([(501, "L", 1m, 120.50m), (502, "P", 1m, 120.50m)], saved.Select(t => (t.TicketNumber, t.TicketType, t.Tax, t.Taxable)));
        Assert.Equal(["save sales tax by 77"], _store.Calls);
    }

    [Fact]
    public async Task Auto_commit_off_leaves_a_single_document_uncommitted()
    {
        _options.AutoCommitTax = false;
        await Engine().ApplyAsync(150148, [Line()], 77);
        Assert.False(Assert.Single(_calculator.Calculated).Commit);
        Assert.Empty(_calculator.Committed);
    }

    [Fact]
    public async Task Parts_are_committed_together_once_all_succeeded()
    {
        _options.MaxLinesPerDocument = 1;

        await Engine().ApplyAsync(150148, [Line(501), Line(502), Line(503)], 77);

        Assert.Equal(["150148-01", "150148-02", "150148-03"], _calculator.Calculated.Select(d => d.DocumentCode));
        Assert.All(_calculator.Calculated, d => Assert.False(d.Commit));
        Assert.Equal(["150148-01", "150148-02", "150148-03"], _calculator.Committed);
        Assert.All(Assert.Single(_store.SavedSalesTax), t => Assert.Equal("150148", t.DocumentCode));
    }

    [Fact]
    public async Task A_refused_part_commits_nothing_and_saves_nothing()
    {
        _options.MaxLinesPerDocument = 1;
        _calculator.Answer = request => request.DocumentCode == "150148-02"
            ? new TaxResult(request.DocumentCode, false, [], ["Status Code: AddressRangeError"])
            : new TaxResult(request.DocumentCode, true, [Taxed(request.Lines[0].LineNumber, 1, 1)], []);

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => Engine().ApplyAsync(150148, [Line(501), Line(502), Line(503)], 77));

        Assert.Contains("This Error Message is returned by Avalara Service", error.Message);
        Assert.Contains("AddressRangeError", error.Message);
        Assert.Equal(2, _calculator.Calculated.Count);
        Assert.Empty(_calculator.Committed);
        Assert.Empty(_store.SavedSalesTax);
    }

    [Fact]
    public async Task An_invalid_tax_code_fails_the_invoice_before_anything_is_saved()
    {
        _calculator.Answer = request => Result(request.DocumentCode, Taxed(request.Lines[0].LineNumber, 0, 0, code: "U0000000"));

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => Engine().ApplyAsync(150148, [Line()], 77));

        Assert.Equal(AvalaraInvoiceTaxEngine.InvalidTaxCodeMessage, error.Message);
        Assert.Empty(_store.SavedSalesTax);
    }

    [Fact]
    public async Task Canadian_jurisdictions_also_save_gst_and_pst()
    {
        _calculator.Answer = request => Result(request.DocumentCode,
            Taxed(request.Lines[0].LineNumber, 13, 100, details: [new TaxDetail("Country", "CA", 5), new TaxDetail("State", "CA", 8)]));

        await Engine().ApplyAsync(150148, [Line()], 77);

        Assert.Equal(["save sales tax by 77", "save canada tax by 77"], _store.Calls);
        var ticket = Assert.Single(Assert.Single(_store.SavedCanadaTax));
        Assert.Equal((5m, 8m), (ticket.Gst, ticket.Pst));
    }

    [Fact]
    public async Task No_lines_means_nothing_to_tax()
    {
        Assert.False(await Engine().ApplyAsync(150148, [], 77));
        Assert.Empty(_calculator.Calculated);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task A_missing_invoice_or_parent_warehouse_fails(bool invoiceMissing, bool warehouseMissing)
    {
        if (invoiceMissing) _store.Invoice = null;
        if (warehouseMissing) _store.Warehouse = null;

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => Engine().ApplyAsync(150148, [Line()], 77));
        Assert.Equal("Invoice or Warehouse not found", error.Message);
    }

    private AvalaraInvoiceTaxEngine Engine() => new(_store, _calculator, Options.Create(_options));
}
