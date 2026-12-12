using Acuative.InsideEdge.Application.Interfaces.Integrations;
using Acuative.InsideEdge.Application.Interfaces.Notifications;
using Acuative.InsideEdge.Application.Invoicing.Contracts;
using Acuative.InsideEdge.Application.Invoicing.Persistence;
using Acuative.InsideEdge.Application.Invoicing.Services;

namespace Acuative.InsideEdge.UnitTests.Application.Invoicing;

/// <summary>The invoice tax procedures in memory: records every call in order.</summary>
internal sealed class FakeInvoiceTaxStore : IInvoiceTaxStore
{
    public List<string> Calls { get; } = [];
    public Dictionary<int, IReadOnlyList<InvoiceTaxLine>> Lines { get; } = [];
    public HashSet<int> PretaxVariances { get; } = [];
    public InvoiceTaxHeader? Invoice { get; set; } = InvoiceTaxTestData.Invoice;
    public TaxAddress? Warehouse { get; set; } = InvoiceTaxTestData.Warehouse;
    public string? ApproveError { get; set; }
    public List<IReadOnlyList<TicketSalesTax>> SavedSalesTax { get; } = [];
    public List<IReadOnlyList<TicketCanadaTax>> SavedCanadaTax { get; } = [];

    public Task UpdateStatusAsync(int invoiceNumber, string statusCode, int employeeId, CancellationToken ct = default)
    {
        Calls.Add($"status {invoiceNumber} {statusCode} by {employeeId}");
        return statusCode == "A" && ApproveError is not null
            ? Task.FromException(new InvalidOperationException(ApproveError))
            : Task.CompletedTask;
    }

    public Task<bool> ValidatePretaxAsync(int invoiceNumber, CancellationToken ct = default)
    {
        Calls.Add($"pretax {invoiceNumber}");
        return Task.FromResult(!PretaxVariances.Contains(invoiceNumber));
    }

    public Task<IReadOnlyList<InvoiceTaxLine>> GetTaxLinesAsync(int invoiceNumber, CancellationToken ct = default)
    {
        Calls.Add($"lines {invoiceNumber}");
        return Task.FromResult(Lines.TryGetValue(invoiceNumber, out var lines) ? lines : []);
    }

    public Task SetCommunicationsIndicatorAsync(int invoiceNumber, bool isCommunication, int employeeId, CancellationToken ct = default)
    {
        Calls.Add($"communication {invoiceNumber} {isCommunication} by {employeeId}");
        return Task.CompletedTask;
    }

    public Task<InvoiceTaxHeader?> GetInvoiceAsync(int invoiceNumber, CancellationToken ct = default) => Task.FromResult(Invoice);

    public Task<TaxAddress?> GetParentWarehouseAddressAsync(CancellationToken ct = default) => Task.FromResult(Warehouse);

    public Task SaveSalesTaxAsync(IReadOnlyList<TicketSalesTax> tickets, int employeeId, CancellationToken ct = default)
    {
        Calls.Add($"save sales tax by {employeeId}");
        SavedSalesTax.Add(tickets);
        return Task.CompletedTask;
    }

    public Task SaveCanadaTaxAsync(IReadOnlyList<TicketCanadaTax> tickets, int employeeId, CancellationToken ct = default)
    {
        Calls.Add($"save canada tax by {employeeId}");
        SavedCanadaTax.Add(tickets);
        return Task.CompletedTask;
    }
}

/// <summary>A tax engine stand-in: answers each document from <see cref="Answer"/> and records calls.</summary>
internal sealed class FakeTaxCalculator : ITaxCalculator
{
    public Func<TaxRequest, TaxResult> Answer { get; set; } = request => new TaxResult(
        request.DocumentCode, true, request.Lines.Select(l => new TaxLineResult(l.LineNumber, l.TaxCode, 1m, l.Amount, [])).ToList(), []);

    public List<TaxRequest> Calculated { get; } = [];
    public List<string> Committed { get; } = [];

    public string Engine => TaxEngines.Avalara;

    public Task<TaxResult> CalculateAsync(TaxRequest request, CancellationToken ct = default)
    {
        Calculated.Add(request);
        return Task.FromResult(Answer(request));
    }

    public Task CommitAsync(string documentCode, CancellationToken ct = default)
    {
        Committed.Add(documentCode);
        return Task.CompletedTask;
    }

    public Task CancelAsync(string documentCode, CancellationToken ct = default) => throw new NotSupportedException();
}

internal sealed class FakeTaxEngine(string engine) : IInvoiceTaxEngine
{
    public Exception? Failure { get; set; }
    public bool Applied { get; set; } = true;
    public List<int> Invoices { get; } = [];

    public string Engine => engine;

    public Task<bool> ApplyAsync(int invoiceNumber, IReadOnlyList<InvoiceTaxLine> lines, int employeeId, CancellationToken ct = default)
    {
        Invoices.Add(invoiceNumber);
        return Failure is null ? Task.FromResult(Applied) : Task.FromException<bool>(Failure);
    }
}

internal sealed class FakeEmailSender : IEmailSender
{
    public List<EmailMessage> Sent { get; } = [];
    public bool Fail { get; set; }

    public Task SendAsync(EmailMessage message, CancellationToken ct = default)
    {
        if (Fail)
        {
            return Task.FromException(new InvalidOperationException("smtp down"));
        }

        Sent.Add(message);
        return Task.CompletedTask;
    }
}
