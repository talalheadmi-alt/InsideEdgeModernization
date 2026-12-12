using Acuative.InsideEdge.Application.Interfaces.Integrations;
using Acuative.InsideEdge.Application.Invoicing;
using Acuative.InsideEdge.Application.Invoicing.Contracts;
using Acuative.InsideEdge.Application.Invoicing.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using static Acuative.InsideEdge.UnitTests.Application.Invoicing.InvoiceTaxTestData;

namespace Acuative.InsideEdge.UnitTests.Application.Invoicing;

/// <summary>Legacy InvoiceProcess.Process with InvoiceComponent.ApplySalesTax: the order of steps and each outcome.</summary>
public sealed class InvoiceTaxServiceTests
{
    private const int Employee = 77;

    private readonly FakeInvoiceTaxStore _store = new();
    private readonly FakeTaxEngine _avalara = new(TaxEngines.Avalara);
    private readonly FakeTaxEngine _ezTax = new(TaxEngines.EzTax);
    private readonly FakeEmailSender _email = new();
    private readonly InvoiceTaxOptions _options = new() { PostToAvalaraSalesTax = true, PostToEzTax = true, ErrorEmailTo = "billing@example.test" };

    [Fact]
    public async Task An_invoice_is_approved_validated_and_taxed_by_avalara()
    {
        _store.Lines[1] = [Line()];

        var summary = await Service().ApplyAsync(new ApplyInvoiceTaxRequest([1], Employee));

        Assert.Equal(["status 1 A by 77", "pretax 1", "lines 1"], _store.Calls);
        Assert.Equal([1], _avalara.Invoices);
        var result = Assert.Single(summary.Invoices);
        Assert.Equal(InvoiceTaxOutcome.Applied, result.Outcome);
        Assert.Equal("Sales Tax Applied, Invoice#; 1", result.Message);
        Assert.True(summary.Succeeded);
        Assert.Equal(InvoiceTaxService.SuccessMessage, summary.Message);
    }

    [Fact]
    public async Task A_pretax_variance_stops_the_invoice_but_not_the_run()
    {
        _store.PretaxVariances.Add(1);
        _store.Lines[2] = [Line()];

        var summary = await Service().ApplyAsync(new ApplyInvoiceTaxRequest([1, 2], Employee));

        Assert.Equal(InvoiceTaxOutcome.PretaxVariance, summary.Invoices[0].Outcome);
        Assert.Equal(
            "Error - Invoice total does not match the Ticket details. Invoice#: 1 has been put into Error status.",
            summary.Invoices[0].Message);
        Assert.Equal(InvoiceTaxOutcome.Applied, summary.Invoices[1].Outcome);
        Assert.Equal([2], _avalara.Invoices);
        Assert.DoesNotContain("status 1 ES by 77", _store.Calls);
        Assert.False(summary.Succeeded);
        Assert.Equal(InvoiceTaxService.ErrorMessage, summary.Message);
    }

    [Fact]
    public async Task A_failed_tax_call_puts_the_invoice_into_error_sales_tax_and_emails_the_error()
    {
        _store.Lines[1] = [Line()];
        _avalara.Failure = new InvalidOperationException("Avalara is down");

        var summary = await Service().ApplyAsync(new ApplyInvoiceTaxRequest([1], Employee));

        Assert.Equal(["status 1 A by 77", "pretax 1", "lines 1", "status 1 ES by 77"], _store.Calls);
        var result = Assert.Single(summary.Invoices);
        Assert.Equal(InvoiceTaxOutcome.TaxError, result.Outcome);
        Assert.Equal("Error in getting sales tax, Invoice#: 1 has been put into Error (Sales Tax) status.", result.Message);
        var mail = Assert.Single(_email.Sent);
        Assert.Equal("billing@example.test", mail.To);
        Assert.Equal("Error Processing Invoice#: 1", mail.Subject);
        Assert.StartsWith("Error Processing Sales Tax Invoice#: 1\nInvoice By : 77\nError: Avalara is down", mail.Body);
        Assert.False(summary.Succeeded);
    }

    [Fact]
    public async Task An_email_that_cannot_be_sent_does_not_change_the_result()
    {
        _store.Lines[1] = [Line()];
        _avalara.Failure = new InvalidOperationException("boom");
        _email.Fail = true;

        var summary = await Service().ApplyAsync(new ApplyInvoiceTaxRequest([1], Employee));

        Assert.Equal(InvoiceTaxOutcome.TaxError, Assert.Single(summary.Invoices).Outcome);
    }

    [Fact]
    public async Task No_error_address_sends_no_email()
    {
        _options.ErrorEmailTo = "";
        _store.Lines[1] = [Line()];
        _avalara.Failure = new InvalidOperationException("boom");

        await Service().ApplyAsync(new ApplyInvoiceTaxRequest([1], Employee));

        Assert.Empty(_email.Sent);
    }

    [Fact]
    public async Task An_invoice_with_nothing_to_tax_is_not_applied_without_a_warning()
    {
        _avalara.Applied = false;

        var summary = await Service().ApplyAsync(new ApplyInvoiceTaxRequest([1], Employee));

        var result = Assert.Single(summary.Invoices);
        Assert.Equal(InvoiceTaxOutcome.NotApplied, result.Outcome);
        Assert.Equal("Sales Tax NOT Applied, Invoice#; 1", result.Message);
        // Legacy only raised a warning for a pretax variance or a failed tax call.
        Assert.True(summary.Succeeded);
    }

    [Fact]
    public async Task A_communication_line_marks_the_invoice_and_sends_it_to_eztax()
    {
        _store.Lines[1] = [Line(), Line(502) with { IsCommunication = true }];

        await Service().ApplyAsync(new ApplyInvoiceTaxRequest([1], Employee));

        Assert.Contains("communication 1 True by 77", _store.Calls);
        Assert.Equal([1], _ezTax.Invoices);
        Assert.Empty(_avalara.Invoices);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task An_engine_that_is_off_approves_the_invoice_without_tax(bool communication)
    {
        _options.PostToAvalaraSalesTax = false;
        _options.PostToEzTax = false;
        _store.Lines[1] = [Line() with { IsCommunication = communication }];

        var summary = await Service().ApplyAsync(new ApplyInvoiceTaxRequest([1], Employee));

        Assert.Equal(InvoiceTaxOutcome.Applied, Assert.Single(summary.Invoices).Outcome);
        Assert.Empty(_avalara.Invoices);
        Assert.Empty(_ezTax.Invoices);
        Assert.Equal(communication, _store.Calls.Contains("communication 1 True by 77"));
    }

    [Fact]
    public async Task A_missing_engine_puts_the_invoice_into_error_sales_tax()
    {
        _store.Lines[1] = [Line() with { IsCommunication = true }];

        var summary = await new InvoiceTaxService(_store, [_avalara], _email, Options.Create(_options), NullLogger<InvoiceTaxService>.Instance)
            .ApplyAsync(new ApplyInvoiceTaxRequest([1], Employee));

        Assert.Equal(InvoiceTaxOutcome.TaxError, Assert.Single(summary.Invoices).Outcome);
        Assert.Contains("The EzTax tax engine is not available.", Assert.Single(_email.Sent).Body);
    }

    [Fact]
    public async Task A_failed_approval_stops_the_run_as_in_legacy()
    {
        _store.ApproveError = "Invoice is locked";

        await Assert.ThrowsAsync<InvalidOperationException>(() => Service().ApplyAsync(new ApplyInvoiceTaxRequest([1, 2], Employee)));

        Assert.Equal(["status 1 A by 77"], _store.Calls);
    }

    [Fact]
    public async Task Cancellation_is_not_turned_into_an_error_status()
    {
        using var cts = new CancellationTokenSource();
        _store.Lines[1] = [Line()];
        _avalara.Failure = new OperationCanceledException(cts.Token);
        await cts.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Service().ApplyAsync(new ApplyInvoiceTaxRequest([1], Employee), cts.Token));

        Assert.DoesNotContain("status 1 ES by 77", _store.Calls);
    }

    [Theory]
    [InlineData(new int[0], Employee)]
    [InlineData(new[] { 1 }, 0)]
    public async Task Invoices_and_the_employee_are_required(int[] invoices, int employee) =>
        await Assert.ThrowsAsync<ArgumentException>(() => Service().ApplyAsync(new ApplyInvoiceTaxRequest(invoices, employee)));

    private InvoiceTaxService Service() =>
        new(_store, [_avalara, _ezTax], _email, Options.Create(_options), NullLogger<InvoiceTaxService>.Instance);
}
